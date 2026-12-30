using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Windows.Threading;
using TodoApp.Models;
using TodoApp.Services.Interfaces;
using TodoApp.Settings;

namespace TodoApp.Services.Implementations
{
    /// <summary>
    /// TODOの期日通知を管理するサービス
    /// </summary>
    public class TodoNotificationService
        : ITodoNotificationService
    {
        // TODOサービス
        private readonly ITodoService _todoService;

        // 現在日時の取得
        private readonly TimeProvider _timeProvider;

        // ロガー
        private readonly ILogger<TodoNotificationService> _logger;

        // 定期監視用タイマー
        private readonly DispatcherTimer _timer;

        // 監視処理が実行中かどうか
        private bool _isChecking;

        // 通知済みのTODOと通知種別を管理する
        private readonly HashSet<NotificationKey>
            _notifiedTodos = new();

        /// <summary>
        /// 通知対象のTODOが存在する場合に発生するイベント
        /// </summary>
        public event Action<IReadOnlyList<Todo>>?
            NotificationRequested;

        /// <summary>
        /// 通知対象一覧の更新イベント
        /// </summary>
        public event Action<IReadOnlyList<Todo>>?
            NotificationListUpdated;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public TodoNotificationService(
            ITodoService todoService,
            TimeProvider timeProvider,
            NotificationSettings notificationSettings,
            ILogger<TodoNotificationService> logger)
        {
            _todoService = todoService;
            _timeProvider = timeProvider;
            _logger = logger;

            // タイマーの初期設定
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(
                    notificationSettings.MonitoringIntervalMinutes)
            };

            // タイマーイベントの登録
            _timer.Tick += OnTimerTick;

            _logger.LogDebug(
                "TODO通知監視サービスを初期化しました。" +
                " 監視間隔：{IntervalMinutes}分",
                notificationSettings.MonitoringIntervalMinutes);
        }

        /// <summary>
        /// 期日の監視を開始する
        /// </summary>
        public void Start()
        {
            // すでに監視中の場合は何もしない
            if (_timer.IsEnabled)
            {
                return;
            }

            _timer.Start();

            // 監視開始時にも通知対象を確認
            _ = CheckNotificationTargetsAsync();
        }

        /// <summary>
        /// 期日の監視を停止する
        /// </summary>
        public void Stop()
        {
            _timer.Stop();
        }

        /// <summary>
        /// タイマーの定期実行処理
        /// </summary>
        private async void OnTimerTick(
            object? sender,
            EventArgs e)
        {
            await CheckNotificationTargetsAsync();
        }

        /// <summary>
        /// 期日前および期限切れの未完了TODOを確認する
        /// </summary>
        private async Task CheckNotificationTargetsAsync()
        {
            // 監視処理の重複実行を防止
            if (_isChecking)
            {
                _logger.LogDebug(
                    "前回の通知監視処理が実行中のため、" +
                    "今回の監視をスキップしました。");

                return;
            }

            try
            {
                _isChecking = true;

                // 現在日時を取得
                DateTime now =
                    _timeProvider.GetLocalNow().LocalDateTime;

                _logger.LogDebug(
                    "TODO通知対象の確認を開始しました。");

                // 通知対象のTODOを取得
                var notificationTargetTodos =
                    await _todoService
                        .GetNotificationTargetTodosAsync(now);

                // データ取得中に監視が停止された場合
                if (!_timer.IsEnabled)
                {
                    return;
                }

                _logger.LogDebug(
                    "通知対象のTODOを取得しました。" +
                    " 件数：{TodoCount}",
                    notificationTargetTodos.Count);

                // 未通知のキーを取得
                var newNotificationKeys =
                    GetNewNotificationKeys(
                        notificationTargetTodos,
                        now);

                // 新しい通知対象が存在しない場合
                if (newNotificationKeys.Count == 0)
                {
                    // 表示中の通知画面を更新
                    NotificationListUpdated?.Invoke(
                        notificationTargetTodos);

                    return;
                }

                _logger.LogDebug(
                    "新しい通知対象を検出しました。" +
                    " 件数：{NotificationCount}",
                    newNotificationKeys.Count);

                // 通知要求イベントを発行
                if (!RaiseNotificationRequested(
                    notificationTargetTodos))
                {
                    return;
                }

                // 通知履歴を登録
                RegisterNotificationKeys(
                    newNotificationKeys);
            }
            catch (JsonException ex)
            {
                // JSONの内容をログに出力しない
                _logger.LogError(
                    "通知監視中にTODOデータの" +
                    "読み込みエラーが発生しました。" +
                    " 例外種別：{ExceptionType}" +
                    " 行番号：{LineNumber}",
                    ex.GetType().Name,
                    ex.LineNumber);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "TODOの通知監視処理に失敗しました。");
            }
            finally
            {
                _isChecking = false;
            }
        }

        /// <summary>
        /// まだ通知していないTODOの通知キーを取得する
        /// </summary>
        private IReadOnlyList<NotificationKey>
            GetNewNotificationKeys(
                IReadOnlyList<Todo> todos,
                DateTime now)
        {
            return todos
                .Select(todo => new NotificationKey(
                    Id: todo.Id,
                    CreatedAt: todo.CreatedAt,
                    DueDate: todo.DueDate,
                    Type: GetNotificationType(
                        todo.DueDate,
                        now)))
                .Where(key => !_notifiedTodos.Contains(key))
                .ToList();
        }

        /// <summary>
        /// 期日から通知種別を判定する
        /// </summary>
        private static NotificationType GetNotificationType(
            DateTime dueDate,
            DateTime now)
        {
            return dueDate <= now
                ? NotificationType.Overdue
                : NotificationType.Upcoming;
        }

        /// <summary>
        /// 通知済みのキーを通知履歴に登録する
        /// </summary>
        private void RegisterNotificationKeys(
            IReadOnlyList<NotificationKey> notificationKeys)
        {
            foreach (var key in notificationKeys)
            {
                _notifiedTodos.Add(key);

                _logger.LogDebug(
                    "通知履歴を登録しました。" +
                    " ID：{TodoId}" +
                    " 通知種別：{NotificationType}",
                    key.Id,
                    key.Type);
            }
        }

        /// <summary>
        /// 通知要求イベントを発行する
        /// </summary>
        private bool RaiseNotificationRequested(
            IReadOnlyList<Todo> todos)
        {
            var handler = NotificationRequested;

            // イベントの購読者が存在しない場合
            if (handler is null)
            {
                _logger.LogWarning(
                    "通知要求イベントの購読者が" +
                    "存在しません。");

                return false;
            }

            // 通知イベントを発行
            handler.Invoke(todos);

            return true;
        }
    }
}