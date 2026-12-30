using Microsoft.Extensions.Logging;
using TodoApp.Models;
using TodoApp.Repositories.Interfaces;
using TodoApp.Services.Interfaces;
using TodoApp.Settings;

namespace TodoApp.Services.Implementations
{
    /// <summary>
    /// TODOに関する業務処理を提供する
    /// </summary>
    public class TodoService : ITodoService
    {
        // TODO Repository
        private readonly ITodoRepository _todoRepository;

        // 現在日時の取得
        private readonly TimeProvider _timeProvider;

        // 通知設定
        private readonly NotificationSettings _notificationSettings;

        // ロガー
        private readonly ILogger<TodoService> _logger;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public TodoService(
            ITodoRepository todoRepository,
            TimeProvider timeProvider,
            NotificationSettings notificationSettings,
            ILogger<TodoService> logger)
        {
            _todoRepository = todoRepository;
            _timeProvider = timeProvider;
            _notificationSettings = notificationSettings;
            _logger = logger;
        }

        /// <summary>
        /// 指定した日付を期日とするTODO一覧を取得する
        /// </summary>
        public async Task<IReadOnlyList<Todo>> GetTodosByDateAsync(
            DateTime date)
        {
            var todos = await _todoRepository.GetAllAsync();

            var result = todos
                .Where(todo => todo.DueDate.Date == date.Date)
                .OrderBy(todo => todo.DueDate)
                .ToList();

            _logger.LogDebug(
                "日付別TODO一覧を取得しました。" +
                " 件数：{TodoCount}",
                result.Count);

            return result;
        }

        /// <summary>
        /// すべてのTODOを期日の昇順で取得する
        /// </summary>
        public async Task<IReadOnlyList<Todo>> GetAllTodosAsync()
        {
            var todos = await _todoRepository.GetAllAsync();

            var result = todos
                .OrderBy(todo => todo.DueDate)
                .ThenBy(todo => todo.Id)
                .ToList();

            _logger.LogDebug(
                "TODO全件一覧を取得しました。" +
                " 件数：{TodoCount}",
                result.Count);

            return result;
        }

        /// <summary>
        /// IDに一致するTODOを取得する
        /// </summary>
        public Task<Todo?> GetTodoByIdAsync(int id)
        {
            return _todoRepository.GetByIdAsync(id);
        }

        /// <summary>
        /// TODOを新規登録する
        /// </summary>
        public async Task AddTodoAsync(Todo todo)
        {
            ValidateTodo(todo);

            var now = _timeProvider
                .GetLocalNow()
                .LocalDateTime;

            todo.Title = todo.Title.Trim();
            todo.CreatedAt = now;
            todo.UpdatedAt = now;
            todo.IsCompleted = false;

            // TODOを登録
            await _todoRepository.AddAsync(todo);

            // 保存成功後にログを出力
            _logger.LogInformation(
                "TODOを新規登録しました。" +
                " ID：{TodoId}",
                todo.Id);
        }

        /// <summary>
        /// TODOを更新する
        /// </summary>
        public async Task UpdateTodoAsync(Todo todo)
        {
            ValidateTodo(todo);

            var existingTodo =
                await GetRequiredTodoAsync(todo.Id);

            existingTodo.Title = todo.Title.Trim();
            existingTodo.Description = todo.Description;
            existingTodo.DueDate = todo.DueDate;

            existingTodo.UpdatedAt =
                _timeProvider.GetLocalNow().LocalDateTime;

            // TODOを更新
            await _todoRepository.UpdateAsync(existingTodo);

            _logger.LogInformation(
                "TODOを更新しました。" +
                " ID：{TodoId}",
                existingTodo.Id);
        }

        /// <summary>
        /// TODOを1件削除する
        /// </summary>
        public async Task DeleteTodoAsync(int id)
        {
            await _todoRepository.DeleteAsync(id);

            _logger.LogInformation(
                "TODOを削除しました。" +
                " ID：{TodoId}",
                id);
        }

        /// <summary>
        /// 表示中のTODOから指定された状態のTODOを一括削除する
        /// </summary>
        public async Task<int> BulkDeleteTodosAsync(
            IReadOnlyCollection<BulkDeleteTarget> displayedTodos,
            BulkDeleteType type)
        {
            ArgumentNullException.ThrowIfNull(displayedTodos);

            // 削除条件の確認
            if (type is not (
                BulkDeleteType.All or
                BulkDeleteType.Completed or
                BulkDeleteType.Incomplete))
            {
                _logger.LogWarning(
                    "不正な一括削除条件が指定されました。" +
                    " 削除条件：{DeleteType}",
                    type);

                throw new ArgumentOutOfRangeException(
                    nameof(type),
                    type,
                    "削除対象を選択してください。");
            }

            // 表示中のTODOから削除対象を抽出
            var targets = displayedTodos
                .Where(todo => todo.Matches(type))
                .ToArray();

            if (targets.Length == 0)
            {
                _logger.LogDebug(
                    "一括削除対象のTODOが存在しません。");

                return 0;
            }

            // 一括削除を実行
            var deletedCount =
                await _todoRepository.DeleteRangeAsync(targets);

            _logger.LogInformation(
                "TODOを一括削除しました。" +
                " 削除条件：{DeleteType}" +
                " 表示件数：{DisplayedCount}" +
                " 削除件数：{DeletedCount}",
                type,
                displayedTodos.Count,
                deletedCount);

            return deletedCount;
        }

        /// <summary>
        /// TODOの完了状態を変更する
        /// </summary>
        public async Task SetCompletedAsync(
            int id,
            bool isCompleted)
        {
            var todo = await GetRequiredTodoAsync(id);

            // 完了状態が同じ場合は何もしない
            if (todo.IsCompleted == isCompleted)
            {
                return;
            }

            todo.IsCompleted = isCompleted;

            todo.UpdatedAt =
                _timeProvider.GetLocalNow().LocalDateTime;

            await _todoRepository.UpdateAsync(todo);

            _logger.LogInformation(
                "TODOの完了状態を変更しました。" +
                " ID：{TodoId}" +
                " 完了状態：{IsCompleted}",
                id,
                isCompleted);
        }

        /// <summary>
        /// 期限切れおよび通知対象期間内の未完了TODOを取得する
        /// </summary>
        public async Task<IReadOnlyList<Todo>>
            GetNotificationTargetTodosAsync(DateTime now)
        {
            var todos = await _todoRepository.GetAllAsync();

            var limit = now.AddHours(
                _notificationSettings.ReminderHours);

            return todos
                .Where(todo =>
                    !todo.IsCompleted &&
                    todo.DueDate <= limit)
                .OrderBy(todo => todo.DueDate)
                .ToList();
        }

        /// <summary>
        /// TODOの入力内容を検証する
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
        /// IDに一致するTODOを取得する。
        /// 存在しない場合は例外を発生させる。
        /// </summary>
        private async Task<Todo> GetRequiredTodoAsync(int id)
        {
            var todo =
                await _todoRepository.GetByIdAsync(id);

            if (todo is null)
            {
                _logger.LogWarning(
                    "指定されたTODOが見つかりません。" +
                    " ID：{TodoId}",
                    id);

                throw new KeyNotFoundException(
                    $"ID：{id} のTodoが見つかりません。");
            }

            return todo;
        }
    }
}