using System.IO;
using System.Text.Json;
using TodoApp.Models;
using TodoApp.Repositories.Interfaces;

namespace TodoApp.Repositories.Implementations
{
    /// <summary>
    /// JSONファイルを使用してTodoデータを管理する
    /// </summary>
    /// 
   public class JsonTodoRepository : ITodoRepository
    {
        private readonly string _filePath;

        private readonly SemaphoreSlim _semaphore = new(1, 1);

        private readonly JsonSerializerOptions _options = new()
        {
            WriteIndented = true
        };

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public JsonTodoRepository()
        {
            var directoryPath = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "TodoApp");

            Directory.CreateDirectory(directoryPath);

            _filePath = Path.Combine(directoryPath, "todos.json");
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

            return todos.FirstOrDefault(todo => todo.Id == id);
        }

        /// <summary>
        /// Todoを追加する
        /// </summary>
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

        /// <summary>
        /// Todoを更新する
        /// </summary>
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

        /// <summary>
        /// Todoを削除する
        /// </summary>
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

        /// <summary>
        /// JSONファイルからTodo一覧を読み込む
        /// </summary>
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
                ?? throw new JsonException(
                    "Todoデータの形式が正しくありません。");
        }

        /// <summary>
        /// Todo一覧をJSONファイルに保存する
        /// </summary>
        private async Task SaveAsync(List<Todo> todos)
        {
            var json = JsonSerializer.Serialize(todos, _options);

            var tempFilePath = _filePath + ".tmp";

            await File.WriteAllTextAsync(tempFilePath, json);

            File.Move(tempFilePath, _filePath, overwrite: true);
        }
    }
}
