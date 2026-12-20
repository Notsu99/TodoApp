using TodoApp.Models;
using TodoApp.Repositories.Interfaces;
using TodoApp.Services.Interfaces;

namespace TodoApp.Services.Implementations
{
    /// <summary>
    /// Todoに関する業務処理を提供する
    /// </summary>
    public class TodoService : ITodoService
    {
        private readonly ITodoRepository _todoRepository;

        // 通知する期日までの時間
        private const int ReminderHours = 2;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public TodoService(ITodoRepository todoRepository)
        {
            _todoRepository = todoRepository;
        }

        /// <summary>
        /// 指定した日付を期日とするTodo一覧を取得する
        /// </summary>
        public async Task<IReadOnlyList<Todo>> GetTodosByDateAsync(
            DateTime date)
        {
            var todos = await _todoRepository.GetAllAsync();

            return todos
                .Where(todo => todo.DueDate.Date == date.Date)
                .OrderBy(todo => todo.DueDate)
                .ToList();
        }

        /// <summary>
        /// IDに一致するTodoを取得する
        /// </summary>
        public Task<Todo?> GetTodoByIdAsync(int id)
        {
            return _todoRepository.GetByIdAsync(id);
        }

        /// <summary>
        /// Todoを新規登録する
        /// </summary>
        public async Task AddTodoAsync(Todo todo)
        {
            ValidateTodo(todo);

            var now = DateTime.Now;

            todo.Title = todo.Title.Trim();
            todo.CreatedAt = now;
            todo.UpdatedAt = now;
            todo.IsCompleted = false;

            await _todoRepository.AddAsync(todo);
        }

        /// <summary>
        /// Todoを更新する
        /// </summary>
        public async Task UpdateTodoAsync(Todo todo)
        {
            ValidateTodo(todo);

            var existingTodo = await GetRequiredTodoAsync(todo.Id);

            existingTodo.Title = todo.Title.Trim();
            existingTodo.Description = todo.Description;
            existingTodo.DueDate = todo.DueDate;
            existingTodo.UpdatedAt = DateTime.Now;

            await _todoRepository.UpdateAsync(existingTodo);
        }

        /// <summary>
        /// Todoを削除する
        /// </summary>
        public Task DeleteTodoAsync(int id)
        {
            return _todoRepository.DeleteAsync(id);
        }

        /// <summary>
        /// Todoの完了状態を変更する
        /// </summary>
        public async Task SetCompletedAsync(
            int id,
            bool isCompleted)
        {
            var todo = await GetRequiredTodoAsync(id);

            if (todo.IsCompleted == isCompleted)
            {
                return;
            }

            todo.IsCompleted = isCompleted;
            todo.UpdatedAt = DateTime.Now;

            await _todoRepository.UpdateAsync(todo);
        }

        /// <summary>
        /// 期日まで2時間以内の未完了Todoを取得する
        /// </summary>
        public async Task<IReadOnlyList<Todo>> GetUpcomingTodosAsync(
            DateTime now)
        {
            var todos = await _todoRepository.GetAllAsync();

            var limit = now.AddHours(ReminderHours);

            return todos
                .Where(todo =>
                    !todo.IsCompleted &&
                    todo.DueDate > now &&
                    todo.DueDate <= limit)
                .OrderBy(todo => todo.DueDate)
                .ToList();
        }

        /// <summary>
        /// Todoの入力内容を検証する
        /// </summary>
        private static void ValidateTodo(Todo todo)
        {
            ArgumentNullException.ThrowIfNull(todo);

            if (string.IsNullOrWhiteSpace(todo.Title))
            {
                throw new ArgumentException(
                    "タイトルを入力してください。",
                    nameof(todo));
            }

            if (todo.DueDate == default)
            {
                throw new ArgumentException(
                    "期日を設定してください。",
                    nameof(todo));
            }
        }

        /// <summary>
        /// 指定したIDのTodoを取得する。
        /// 存在しない場合は例外を発生させる。
        /// </summary>
        private async Task<Todo> GetRequiredTodoAsync(int id)
        {
            var todo = await _todoRepository.GetByIdAsync(id);

            return todo ?? throw new KeyNotFoundException(
                $"ID：{id} のTodoが見つかりません。");
        }
    }
}
