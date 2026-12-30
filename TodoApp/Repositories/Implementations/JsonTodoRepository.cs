using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using TodoApp.Models;
using TodoApp.Repositories.Interfaces;

namespace TodoApp.Repositories.Implementations
{
    /// <summary>JSONファイルを使用してTodoデータを管理する。</summary>
    public class JsonTodoRepository : ITodoRepository
    {
        private readonly string _filePath;
        private readonly SemaphoreSlim _semaphore = new(1, 1);

        private readonly JsonSerializerOptions _options = new()
        {
            WriteIndented = true
        };

        public JsonTodoRepository()
        {
            var directoryPath = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "TodoApp");

            Directory.CreateDirectory(directoryPath);
            _filePath = Path.Combine(directoryPath, "todos.json");
        }

        /// <summary>すべてのTodoを取得する。</summary>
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

        /// <summary>IDに一致するTodoを取得する。</summary>
        public async Task<Todo?> GetByIdAsync(int id)
        {
            var todos = await GetAllAsync();
            return todos.FirstOrDefault(todo => todo.Id == id);
        }

        /// <summary>Todoを追加する。</summary>
        public async Task AddAsync(Todo todo)
        {
            await _semaphore.WaitAsync();

            try
            {
                var todos = await LoadAsync();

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

        /// <summary>Todoを更新する。</summary>
        public async Task UpdateAsync(Todo todo)
        {
            await _semaphore.WaitAsync();

            try
            {
                var todos = await LoadAsync();
                var index = todos.FindIndex(t => t.Id == todo.Id);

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

        /// <summary>Todoを1件削除する。</summary>
        public async Task DeleteAsync(int id)
        {
            await _semaphore.WaitAsync();

            try
            {
                var todos = await LoadAsync();
                var count = todos.RemoveAll(todo => todo.Id == id);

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

        /// <summary>確認済みの対象だけを一度の保存で削除する。</summary>
        public async Task<int> DeleteRangeAsync(
            IReadOnlyCollection<BulkDeleteTarget> targets)
        {
            ArgumentNullException.ThrowIfNull(targets);

            // 待機中に呼び出し側の一覧が変わっても、対象を増減させない。
            var expected = new Dictionary<int, BulkDeleteTarget>();

            foreach (var target in targets)
            {
                if (target.Id <= 0 || target.CreatedAt == default ||
                    target.DueDate == default || !expected.TryAdd(target.Id, target))
                {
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
                // 同じセマフォを使うGetAllAsyncは呼ばない。
                var todos = await LoadAsync();
                var matchedIds = new HashSet<int>();

                foreach (var todo in todos)
                {
                    if (!expected.TryGetValue(todo.Id, out var target))
                    {
                        continue;
                    }

                    // IDの再利用、期日・状態の変更、保存データの重複を検出する。
                    if (BulkDeleteTarget.FromTodo(todo) != target ||
                        !matchedIds.Add(todo.Id))
                    {
                        throw new InvalidOperationException(
                            "削除対象の内容が変わったか、IDが重複しています。一覧を再読み込みしてください。");
                    }
                }

                if (matchedIds.Count != expected.Count)
                {
                    throw new InvalidOperationException(
                        "削除対象の一部が見つかりません。一覧を再読み込みしてください。");
                }

                // 全件が一致した場合にだけ削除して保存する。
                int count = todos.RemoveAll(todo => matchedIds.Contains(todo.Id));
                await SaveAsync(todos);
                return count;
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>JSONファイルからTodo一覧を読み込む。</summary>
        private async Task<List<Todo>> LoadAsync()
        {
            string json;

            try
            {
                json = await File.ReadAllTextAsync(_filePath);
            }
            catch (FileNotFoundException)
            {
                return new List<Todo>();
            }

            return JsonSerializer.Deserialize<List<Todo>>(json)
                ?? throw new JsonException("Todoデータの形式が正しくありません。");
        }

        /// <summary>Todo一覧を一時ファイルに書き出してから置き換える。</summary>
        private async Task SaveAsync(List<Todo> todos)
        {
            var json = JsonSerializer.Serialize(todos, _options);
            var tempFilePath = _filePath + ".tmp";

            await File.WriteAllTextAsync(tempFilePath, json);
            File.Move(tempFilePath, _filePath, overwrite: true);
        }
    }
}
