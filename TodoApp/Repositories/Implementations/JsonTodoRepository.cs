using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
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
        public JsonTodoRepository()
        {
            // ユーザーごとのアプリケーションデータ保存先
            var directoryPath = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "TodoApp");

            // 保存先フォルダを作成
            Directory.CreateDirectory(directoryPath);

            // 各ファイルのパスを設定
            _filePath = Path.Combine(
                directoryPath,
                "todos.json");

            _backupFilePath = _filePath + ".bak";

            _tempFilePath = _filePath + ".tmp";
        }

        /// <summary>
        /// すべてのTodoを取得する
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
        /// IDに一致するTodoを取得する
        /// </summary>
        public async Task<Todo?> GetByIdAsync(int id)
        {
            var todos = await GetAllAsync();

            return todos.FirstOrDefault(
                todo => todo.Id == id);
        }

        /// <summary>
        /// Todoを追加する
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

                // TODOを追加
                todos.Add(todo);

                // ファイルに保存
                await SaveAsync(todos);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// Todoを更新する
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

                // TODOを更新
                todos[index] = todo;

                // ファイルに保存
                await SaveAsync(todos);
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// Todoを1件削除する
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
                    throw new ArgumentException(
                        "削除対象の情報が不正、またはIDが重複しています。",
                        nameof(targets));
                }
            }

            // 削除対象が存在しない場合
            if (expected.Count == 0)
            {
                return 0;
            }

            await _semaphore.WaitAsync();

            try
            {
                // 最新のTODOデータを取得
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
                        throw new InvalidOperationException(
                            "削除対象の内容が変わったか、" +
                            "IDが重複しています。" +
                            "一覧を再読み込みしてください。");
                    }
                }

                // 削除対象がすべて存在するか確認
                if (matchedIds.Count != expected.Count)
                {
                    throw new InvalidOperationException(
                        "削除対象の一部が見つかりません。" +
                        "一覧を再読み込みしてください。");
                }

                // 対象をまとめて削除
                int count = todos.RemoveAll(
                    todo => matchedIds.Contains(todo.Id));

                // JSONファイルへ一括保存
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
                // バックアップも通常データと同様に検証
                var todos = await ReadAndValidateAsync(
                    _backupFilePath);

                return todos.Count;
            }
            catch (FileNotFoundException)
            {
                // バックアップファイルが存在しない
                return null;
            }
            catch (JsonException ex)
            {
                // バックアップファイルも破損している
                Debug.WriteLine(
                    $"[JsonTodoRepository] " +
                    $"バックアップ検証エラー：{ex}");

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

                // 現在のファイルが正常なら復旧を中止
                try
                {
                    await ReadAndValidateAsync(_filePath);

                    throw new InvalidOperationException(
                        "現在のTODOデータは正常です。" +
                        "復旧処理を中止しました。");
                }
                catch (JsonException)
                {
                    // 破損しているため復旧処理を続行
                }
                catch (FileNotFoundException)
                {
                    // ファイルが消失しているため復旧処理を続行
                }

                // 復旧専用の一時ファイル
                var restoreFilePath =
                    _filePath + ".restore." +
                    Guid.NewGuid().ToString("N") + ".tmp";

                try
                {
                    // 検証済みデータを一時ファイルに保存
                    await WriteValidatedFileAsync(
                        restoreFilePath,
                        backupTodos);

                    if (File.Exists(_filePath))
                    {
                        // 破損したファイルの退避先
                        var corruptFilePath =
                            _filePath +
                            ".corrupt." +
                            DateTime.UtcNow.ToString(
                                "yyyyMMddHHmmssfff") +
                            "." +
                            Guid.NewGuid().ToString("N");

                        // 破損データを退避して復旧
                        File.Replace(
                            restoreFilePath,
                            _filePath,
                            corruptFilePath);

                        Debug.WriteLine(
                            $"[JsonTodoRepository] " +
                            $"破損ファイル退避先：{corruptFilePath}");
                    }
                    else
                    {
                        // 元ファイルが存在しない場合
                        File.Move(
                            restoreFilePath,
                            _filePath);
                    }

                    // 復旧後のデータを再検証
                    await ReadAndValidateAsync(_filePath);

                    Debug.WriteLine(
                        "[JsonTodoRepository] " +
                        "バックアップからの復旧が完了しました。");
                }
                finally
                {
                    // 復旧用一時ファイルを削除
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
                return await ReadAndValidateAsync(_filePath);
            }
            catch (FileNotFoundException)
            {
                // バックアップが残っている場合、
                // 元ファイルが消失した可能性がある
                if (File.Exists(_backupFilePath))
                {
                    throw new JsonException(
                        "TODOデータが見つかりません。" +
                        "バックアップファイルが存在します。");
                }

                // 保存途中で強制終了した可能性がある
                if (File.Exists(_tempFilePath))
                {
                    throw new JsonException(
                        "TODOデータが見つかりません。" +
                        "保存途中の一時ファイルが存在します。");
                }

                // 初回起動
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
            // ファイルを読み込む
            var json = await File.ReadAllTextAsync(filePath);

            // 空ファイルを検出
            if (string.IsNullOrWhiteSpace(json))
            {
                throw new JsonException(
                    "TODOデータファイルが空です。");
            }

            // JSONをTodo一覧に変換
            var todos = JsonSerializer.Deserialize<List<Todo>>(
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
            // IDの重複確認用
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

                // IDが正しいか確認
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

            // 現在のファイルが正常であることを再確認
            bool currentFileExists;

            try
            {
                await ReadAndValidateAsync(_filePath);

                currentFileExists = true;
            }
            catch (FileNotFoundException)
            {
                // 初回保存以外でのファイル消失を確認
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

                // 正常な元ファイルがあるため、
                // 古い一時ファイルを別名で退避
                var abandonedFilePath =
                    _tempFilePath +
                    ".abandoned." +
                    Guid.NewGuid().ToString("N");

                File.Move(
                    _tempFilePath,
                    abandonedFilePath);
            }

            try
            {
                // 一時ファイルに書き込み
                await WriteValidatedFileAsync(
                    _tempFilePath,
                    todos);

                if (currentFileExists)
                {
                    // 現在の正常なデータをバックアップし、
                    // 一時ファイルで置き換える
                    File.Replace(
                        _tempFilePath,
                        _filePath,
                        _backupFilePath);
                }
                else
                {
                    // 初回保存
                    File.Move(
                        _tempFilePath,
                        _filePath);
                }
            }
            finally
            {
                // 保存に失敗した場合の一時ファイルを削除
                TryDeleteTemporaryFile(_tempFilePath);
            }
        }

        /// <summary>
        /// データをファイルに書き込み、
        /// 書き込み結果を検証する
        /// </summary>
        private async Task WriteValidatedFileAsync(
            string filePath,
            IReadOnlyList<Todo> todos)
        {
            var json = JsonSerializer.Serialize(
                todos,
                _options);

            // 新しい一時ファイルを作成
            await using (var stream = new FileStream(
                filePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                var bytes = System.Text.Encoding.UTF8
                    .GetBytes(json);

                // データを書き込み
                await stream.WriteAsync(bytes);

                // バッファの内容をファイルに反映
                await stream.FlushAsync();

                // ディスクへの書き込みを要求
                stream.Flush(flushToDisk: true);
            }

            // 書き込んだJSONを再度読み込んで検証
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
        private static void TryDeleteTemporaryFile(
            string filePath)
        {
            try
            {
                File.Delete(filePath);
            }
            catch (IOException ex)
            {
                Debug.WriteLine(
                    $"[JsonTodoRepository] " +
                    $"一時ファイル削除エラー：{ex}");
            }
            catch (UnauthorizedAccessException ex)
            {
                Debug.WriteLine(
                    $"[JsonTodoRepository] " +
                    $"一時ファイル削除権限エラー：{ex}");
            }
        }
    }
}