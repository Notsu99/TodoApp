using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TodoApp.Models;
using TodoApp.Repositories.Interfaces;
using TodoApp.Services.Interfaces;
using TodoApp.Settings;

namespace TodoApp.Services.Implementations
{
    /// <summary>Todoに関する業務処理を提供する。</summary>
    public class TodoService : ITodoService
    {
        private readonly ITodoRepository _todoRepository;
        private readonly TimeProvider _timeProvider;
        private readonly NotificationSettings _notificationSettings;

        public TodoService(
            ITodoRepository todoRepository,
            TimeProvider timeProvider,
            NotificationSettings notificationSettings)
        {
            _todoRepository = todoRepository;
            _timeProvider = timeProvider;
            _notificationSettings = notificationSettings;
        }

        /// <summary>指定した日付を期日とするTodo一覧を取得する。</summary>
        public async Task<IReadOnlyList<Todo>> GetTodosByDateAsync(DateTime date)
        {
            var todos = await _todoRepository.GetAllAsync();

            return todos
                .Where(todo => todo.DueDate.Date == date.Date)
                .OrderBy(todo => todo.DueDate)
                .ToList();
        }

        /// <summary>すべてのTODOを期日の昇順で取得する。</summary>
        public async Task<IReadOnlyList<Todo>> GetAllTodosAsync()
        {
            var todos = await _todoRepository.GetAllAsync();

            return todos
                .OrderBy(todo => todo.DueDate)
                .ThenBy(todo => todo.Id)
                .ToList();
        }

        /// <summary>IDに一致するTodoを取得する。</summary>
        public Task<Todo?> GetTodoByIdAsync(int id)
        {
            return _todoRepository.GetByIdAsync(id);
        }

        /// <summary>Todoを新規登録する。</summary>
        public async Task AddTodoAsync(Todo todo)
        {
            ValidateTodo(todo);

            var now = _timeProvider.GetLocalNow().LocalDateTime;
            todo.Title = todo.Title.Trim();
            todo.CreatedAt = now;
            todo.UpdatedAt = now;
            todo.IsCompleted = false;

            await _todoRepository.AddAsync(todo);
        }

        /// <summary>Todoを更新する。</summary>
        public async Task UpdateTodoAsync(Todo todo)
        {
            ValidateTodo(todo);

            var existingTodo = await GetRequiredTodoAsync(todo.Id);
            existingTodo.Title = todo.Title.Trim();
            existingTodo.Description = todo.Description;
            existingTodo.DueDate = todo.DueDate;
            existingTodo.UpdatedAt = _timeProvider.GetLocalNow().LocalDateTime;

            await _todoRepository.UpdateAsync(existingTodo);
        }

        /// <summary>Todoを1件削除する。</summary>
        public Task DeleteTodoAsync(int id)
        {
            return _todoRepository.DeleteAsync(id);
        }

        /// <summary>削除管理を開いたときの表示行から、選択した状態のTODOを削除する。</summary>
        public async Task<int> BulkDeleteTodosAsync(
            IReadOnlyCollection<BulkDeleteTarget> displayedTodos,
            BulkDeleteType type)
        {
            ArgumentNullException.ThrowIfNull(displayedTodos);

            if (type is not (BulkDeleteType.All or BulkDeleteType.Completed
                or BulkDeleteType.Incomplete))
            {
                throw new ArgumentOutOfRangeException(
                    nameof(type), type, "削除対象を選択してください。");
            }

            // 「すべて」の場合も渡された表示行の範囲内で選ぶ。
            var targets = displayedTodos
                .Where(todo => todo.Matches(type))
                .ToArray();

            if (targets.Length == 0)
            {
                return 0;
            }

            return await _todoRepository.DeleteRangeAsync(targets);
        }

        /// <summary>Todoの完了状態を変更する。</summary>
        public async Task SetCompletedAsync(int id, bool isCompleted)
        {
            var todo = await GetRequiredTodoAsync(id);

            if (todo.IsCompleted == isCompleted)
            {
                return;
            }

            todo.IsCompleted = isCompleted;
            todo.UpdatedAt = _timeProvider.GetLocalNow().LocalDateTime;

            await _todoRepository.UpdateAsync(todo);
        }

        /// <summary>期限切れおよび通知対象期間内の未完了Todoを取得する。</summary>
        public async Task<IReadOnlyList<Todo>> GetNotificationTargetTodosAsync(
            DateTime now)
        {
            var todos = await _todoRepository.GetAllAsync();
            var limit = now.AddHours(_notificationSettings.ReminderHours);

            return todos
                .Where(todo => !todo.IsCompleted && todo.DueDate <= limit)
                .OrderBy(todo => todo.DueDate)
                .ToList();
        }

        /// <summary>Todoの入力内容を検証する。</summary>
        private static void ValidateTodo(Todo todo)
        {
            ArgumentNullException.ThrowIfNull(todo);

            if (string.IsNullOrWhiteSpace(todo.Title))
            {
                throw new ArgumentException(
                    "タイトルを入力してください。", nameof(todo));
            }

            if (todo.DueDate == default)
            {
                throw new ArgumentException(
                    "期日を設定してください。", nameof(todo));
            }
        }

        /// <summary>IDに一致するTodoを取得する。存在しない場合は例外を発生させる。</summary>
        private async Task<Todo> GetRequiredTodoAsync(int id)
        {
            var todo = await _todoRepository.GetByIdAsync(id);

            return todo ?? throw new KeyNotFoundException(
                $"ID：{id} のTodoが見つかりません。");
        }
    }
}
