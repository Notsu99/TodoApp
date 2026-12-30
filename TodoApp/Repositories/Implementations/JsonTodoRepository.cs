using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TodoApp.Models;
using TodoApp.Repositories.Interfaces;

namespace TodoApp.Repositories.Implementations
{
    /// <summary>
    /// JSONファイルを使用してTODOデータを管理する
    /// </summary>
    public class JsonTodoRepository : ITodoRepository
    {
        // ロガー
        private readonly ILogger<JsonTodoRepository> _logger;

        // TODOデータファイルのパス
        private readonly string _filePath;

        // バックアップファイルのパス
        private readonly string _backupFilePath;

        // 一時ファイルのパス
        private readonly string _tempFilePath;

        // ファイル操作の排他制御
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        // JSONの設定
        private readonly JsonSerializerOptions _options = new()
        {
            WriteIndented = true,
            AllowDuplicateProperties = false
        };

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public JsonTodoRepository(
            ILogger<JsonTodoRepository> logger)
        {
            _logger = logger;

            // ユーザーごとの保存先フォルダ
            var directoryPath = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "TodoApp");

            Directory.CreateDirectory(directoryPath);

            // 各ファイルのパスを設定
            _filePath = Path.Combine(
                directoryPath,
                "todos.json");

            _backupFilePath = _filePath + ".bak";

            _tempFilePath = _filePath + ".tmp";

            _logger.LogDebug(
                "JsonTodoRepositoryを初期化しました。");
        }

        /// <summary>
        /// すべてのTODOを取得する
        /// </summary>
        public async Task<IReadOnlyList<Todo>> GetAllAsync()
        {
            await _semaphore.WaitAsync();

            try
            {
                return await LoadAsync();
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// IDに一致するTODOを取得する
        /// </summary>
        public async Task<Todo?> GetByIdAsync(int id)
        {
            var todos = await GetAllAsync();

            return todos.FirstOrDefault(
                todo => todo.Id == id);
        }

        /// <summary>
        /// TODOを追加する
        /// </summary>
        public async Task AddAsync(Todo todo)
        {
            ArgumentNullException.ThrowIfNull(todo);

            await _semaphore.WaitAsync();

            try
            {
                var todos = await LoadAsync();

                // IDを採番
                todo.Id = todos.Count == 0
                    ? 1
                    : checked(todos.Max(t => t.Id) + 1);

                todos.Add(todo);

                await SaveAsync(todos);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// TODOを更新する
        /// </summary>
        public async Task UpdateAsync(Todo todo)
        {
            ArgumentNullException.ThrowIfNull(todo);

            await _semaphore.WaitAsync();

            try
            {
                var todos = await LoadAsync();

                var index = todos.FindIndex(
                    t => t.Id == todo.Id);

                if (index == -1)
                {
                    throw new KeyNotFoundException(
                        $"ID：{todo.Id} のTodoが見つかりません。");
                }

                todos[index] = todo;

                await SaveAsync(todos);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// TODOを1件削除する
        /// </summary>
        public async Task DeleteAsync(int id)
        {
            await _semaphore.WaitAsync();

            try
            {
                var todos = await LoadAsync();

                var count = todos.RemoveAll(
                    todo => todo.Id == id);

                if (count == 0)
                {
                    throw new KeyNotFoundException(
                        $"ID：{id} のTodoが見つかりません。");
                }

                await SaveAsync(todos);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// 確認済みのTODOを一括削除する
        /// </summary>
        public async Task<int> DeleteRangeAsync(
            IReadOnlyCollection<BulkDeleteTarget> targets)
        {
            ArgumentNullException.ThrowIfNull(targets);

            // 削除対象の情報を保持
            var expected =
                new Dictionary<int, BulkDeleteTarget>();

            foreach (var target in targets)
            {
                if (target.Id <= 0 ||
                    target.CreatedAt == default ||
                    target.DueDate == default ||
                    !expected.TryAdd(target.Id, target))
                {
                    _logger.LogWarning(
                        "一括削除対象の情報が不正です。" +
                        " ID：{TodoId}",
                        target.Id);

                    throw new ArgumentException(
                        "削除対象の情報が不正、またはIDが重複しています。",
                        nameof(targets));
                }
            }

            if (expected.Count == 0)
            {
                return 0;
            }

            await _semaphore.WaitAsync();

            try
            {
                var todos = await LoadAsync();

                var matchedIds = new HashSet<int>();

                foreach (var todo in todos)
                {
                    if (!expected.TryGetValue(
                        todo.Id,
                        out var target))
                    {
                        continue;
                    }

                    // 削除対象の情報を照合
                    if (BulkDeleteTarget.FromTodo(todo) != target ||
                        !matchedIds.Add(todo.Id))
                    {
                        _logger.LogWarning(
                            "一括削除対象の情報が一致しません。" +
                            " ID：{TodoId}",
                            todo.Id);

                        throw new InvalidOperationException(
                            "削除対象の内容が変わったか、" +
                            "IDが重複しています。" +
                            "一覧を再読み込みしてください。");
                    }
                }

                if (matchedIds.Count != expected.Count)
                {
                    _logger.LogWarning(
                        "一括削除対象の件数が一致しません。" +
                        " 予定件数：{ExpectedCount}" +
                        " 一致件数：{MatchedCount}",
                        expected.Count,
                        matchedIds.Count);

                    throw new InvalidOperationException(
                        "削除対象の一部が見つかりません。" +
                        "一覧を再読み込みしてください。");
                }

                // 対象をまとめて削除
                int count = todos.RemoveAll(
                    todo => matchedIds.Contains(todo.Id));

                await SaveAsync(todos);

                return count;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// バックアップファイルのTODO件数を取得する
        /// </summary>
        public async Task<int?> GetBackupTodoCountAsync()
        {
            await _semaphore.WaitAsync();

            try
            {
                var todos = await ReadAndValidateAsync(
                    _backupFilePath);

                _logger.LogDebug(
                    "バックアップファイルの検証に成功しました。" +
                    " TODO件数：{TodoCount}",
                    todos.Count);

                return todos.Count;
            }
            catch (FileNotFoundException)
            {
                _logger.LogWarning(
                    "バックアップファイルが存在しません。");

                return null;
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(
                    "バックアップファイルが破損しています。" +
                    " 例外種別：{ExceptionType}" +
                    " 行番号：{LineNumber}",
                    ex.GetType().Name,
                    ex.LineNumber);

                return null;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// バックアップファイルからTODOデータを復旧する
        /// </summary>
        public async Task RestoreFromBackupAsync()
        {
            await _semaphore.WaitAsync();

            try
            {
                // バックアップの内容を再検証
                var backupTodos = await ReadAndValidateAsync(
                    _backupFilePath);

                // 現在のファイルが正常なら復旧を中止する
                try
                {
                    await ReadAndValidateAsync(_filePath);

                    throw new InvalidOperationException(
                        "現在のTODOデータは正常です。" +
                        "復旧処理を中止しました。");
                }
                catch (JsonException)
                {
                    _logger.LogDebug(
                        "復旧対象ファイルの破損を確認しました。");
                }
                catch (FileNotFoundException)
                {
                    _logger.LogWarning(
                        "復旧対象ファイルが消失しています。");
                }

                // 復旧専用の一時ファイル
                var restoreFilePath =
                    _filePath +
                    ".restore." +
                    Guid.NewGuid().ToString("N") +
                    ".tmp";

                try
                {
                    await WriteValidatedFileAsync(
                        restoreFilePath,
                        backupTodos);

                    if (File.Exists(_filePath))
                    {
                        // 破損ファイルの退避先
                        var corruptFilePath =
                            _filePath +
                            ".corrupt." +
                            DateTime.UtcNow.ToString(
                                "yyyyMMddHHmmssfff") +
                            "." +
                            Guid.NewGuid().ToString("N");

                        // 破損ファイルを退避して復旧
                        File.Replace(
                            restoreFilePath,
                            _filePath,
                            corruptFilePath);

                        _logger.LogWarning(
                            "破損したTODOデータを退避しました。" +
                            " ファイル名：{FileName}",
                            Path.GetFileName(corruptFilePath));
                    }
                    else
                    {
                        File.Move(
                            restoreFilePath,
                            _filePath);
                    }

                    // 復旧したデータを検証
                    await ReadAndValidateAsync(_filePath);

                    _logger.LogDebug(
                        "復旧後のJSONファイルの検証が完了しました。");
                }
                finally
                {
                    TryDeleteTemporaryFile(restoreFilePath);
                }
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// JSONファイルからTODO一覧を読み込む
        /// </summary>
        private async Task<List<Todo>> LoadAsync()
        {
            try
            {
                var todos =
                    await ReadAndValidateAsync(_filePath);

                _logger.LogDebug(
                    "TODOデータを読み込みました。" +
                    " TODO件数：{TodoCount}",
                    todos.Count);

                return todos;
            }
            catch (FileNotFoundException)
            {
                // 元ファイルが消失している場合
                if (File.Exists(_backupFilePath))
                {
                    _logger.LogWarning(
                        "TODOデータが存在せず、" +
                        "バックアップファイルのみ存在します。");

                    throw new JsonException(
                        "TODOデータが見つかりません。" +
                        "バックアップファイルが存在します。");
                }

                // 保存途中で強制終了した可能性
                if (File.Exists(_tempFilePath))
                {
                    _logger.LogWarning(
                        "TODOデータが存在せず、" +
                        "一時ファイルが残っています。");

                    throw new JsonException(
                        "TODOデータが見つかりません。" +
                        "保存途中の一時ファイルが存在します。");
                }

                // 初回起動
                _logger.LogDebug(
                    "TODOデータが存在しないため、" +
                    "空の一覧を返します。");

                return new List<Todo>();
            }
        }

        /// <summary>
        /// 指定したJSONファイルを読み込み、
        /// データの整合性を検証する
        /// </summary>
        private async Task<List<Todo>> ReadAndValidateAsync(
            string filePath)
        {
            var json =
                await File.ReadAllTextAsync(filePath);

            // 空ファイルを検出
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new JsonException(
                    "TODOデータファイルが空です。");
            }

            // JSONをTODO一覧に変換
            var todos =
                JsonSerializer.Deserialize<List<Todo>>(
                    json,
                    _options);

            if (todos is null)
            {
                throw new JsonException(
                    "TODOデータの形式が正しくありません。");
            }

            // データ内容を検証
            ValidateTodos(todos);

            return todos;
        }

        /// <summary>
        /// TODO一覧の整合性を検証する
        /// </summary>
        private static void ValidateTodos(
            IReadOnlyList<Todo> todos)
        {
            var ids = new HashSet<int>();

            for (int index = 0; index < todos.Count; index++)
            {
                var todo = todos[index];

                // nullデータの確認
                if (todo is null)
                {
                    throw new JsonException(
                        $"{index + 1}件目のTODOがnullです。");
                }

                // IDの確認
                if (todo.Id <= 0)
                {
                    throw new JsonException(
                        $"不正なTODO IDが存在します。" +
                        $" ID：{todo.Id}");
                }

                // IDの重複確認
                if (!ids.Add(todo.Id))
                {
                    throw new JsonException(
                        $"TODOのIDが重複しています。" +
                        $" ID：{todo.Id}");
                }

                // タイトルの確認
                if (string.IsNullOrWhiteSpace(todo.Title))
                {
                    throw new JsonException(
                        $"ID：{todo.Id} のタイトルが未設定です。");
                }

                // 期日の確認
                if (todo.DueDate == default)
                {
                    throw new JsonException(
                        $"ID：{todo.Id} の期日が未設定です。");
                }

                // 作成日時の確認
                if (todo.CreatedAt == default)
                {
                    throw new JsonException(
                        $"ID：{todo.Id} の作成日時が未設定です。");
                }

                // 更新日時の確認
                if (todo.UpdatedAt == default)
                {
                    throw new JsonException(
                        $"ID：{todo.Id} の更新日時が未設定です。");
                }
            }
        }

        /// <summary>
        /// TODO一覧をJSONファイルに保存する
        /// </summary>
        private async Task SaveAsync(List<Todo> todos)
        {
            // 保存前にデータを検証
            ValidateTodos(todos);

            _logger.LogDebug(
                "TODOデータの保存を開始します。" +
                " TODO件数：{TodoCount}",
                todos.Count);

            bool currentFileExists;

            try
            {
                // 現在のファイルの整合性を確認
                await ReadAndValidateAsync(_filePath);

                currentFileExists = true;
            }
            catch (FileNotFoundException)
            {
                if (File.Exists(_backupFilePath))
                {
                    throw new JsonException(
                        "保存対象のTODOデータが消失しています。");
                }

                currentFileExists = false;
            }

            // 前回の一時ファイルが残っている場合
            if (File.Exists(_tempFilePath))
            {
                if (!currentFileExists)
                {
                    throw new JsonException(
                        "保存途中の一時ファイルが残っています。");
                }

                var abandonedFilePath =
                    _tempFilePath +
                    ".abandoned." +
                    Guid.NewGuid().ToString("N");

                // 古い一時ファイルを退避
                File.Move(
                    _tempFilePath,
                    abandonedFilePath);

                _logger.LogWarning(
                    "前回の一時ファイルを退避しました。" +
                    " ファイル名：{FileName}",
                    Path.GetFileName(abandonedFilePath));
            }

            try
            {
                // 一時ファイルへ書き込み
                await WriteValidatedFileAsync(
                    _tempFilePath,
                    todos);

                if (currentFileExists)
                {
                    // バックアップを作成して置き換え
                    File.Replace(
                        _tempFilePath,
                        _filePath,
                        _backupFilePath);

                    _logger.LogDebug(
                        "バックアップファイルを更新しました。");
                }
                else
                {
                    // 初回保存
                    File.Move(
                        _tempFilePath,
                        _filePath);

                    _logger.LogInformation(
                        "TODOデータファイルを新規作成しました。");
                }

                _logger.LogDebug(
                    "TODOデータの保存が完了しました。" +
                    " TODO件数：{TodoCount}",
                    todos.Count);
            }
            finally
            {
                TryDeleteTemporaryFile(_tempFilePath);
            }
        }

        /// <summary>
        /// データを書き込み、書き込み結果を検証する
        /// </summary>
        private async Task WriteValidatedFileAsync(
            string filePath,
            IReadOnlyList<Todo> todos)
        {
            var json = JsonSerializer.Serialize(
                todos,
                _options);

            await using (var stream = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                var bytes = Encoding.UTF8.GetBytes(json);

                // データを書き込み
                await stream.WriteAsync(bytes);

                // バッファの内容を反映
                await stream.FlushAsync();

                // ディスクへの書き込みを要求
                stream.Flush(flushToDisk: true);
            }

            // 書き込んだJSONを検証
            var savedTodos =
                await ReadAndValidateAsync(filePath);

            if (savedTodos.Count != todos.Count)
            {
                throw new IOException(
                    "保存したTODOの件数が一致しません。");
            }
        }

        /// <summary>
        /// 一時ファイルを削除する
        /// </summary>
        private void TryDeleteTemporaryFile(
            string filePath)
        {
            try
            {
                File.Delete(filePath);
            }
            catch (IOException ex)
            {
                _logger.LogWarning(
                    ex,
                    "一時ファイルの削除に失敗しました。" +
                    " ファイル名：{FileName}",
                    Path.GetFileName(filePath));
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogWarning(
                    ex,
                    "一時ファイルの削除権限がありません。" +
                    " ファイル名：{FileName}",
                    Path.GetFileName(filePath));
            }
        }
    }
}