using System.Windows.Threading;
using TodoApp.Models;
using TodoApp.Services.Interfaces;
using System.Diagnostics;

namespace TodoApp.Services.Implementations
{
    /// <summary>
    /// TODOの期日通知を管理するサービス
    /// </summary>
    public class TodoNotificationService : ITodoNotificationService
    {
        // TODOサービス
        private readonly ITodoService _todoService;

        // 定期監視用タイマー
        private readonly DispatcherTimer _timer;

        // 監視間隔（分）
        private const int MonitoringIntervalMinutes = 1;

        // 監視処理が実行中かどうか
        private bool _isChecking;

        // 通知済みのTODOを管理する
        private readonly HashSet<(int Id, DateTime CreatedAt, DateTime DueDate)>
            _notifiedTodos = new();

        /// <summary>
        /// 通知対象のTODOが存在する場合に発生するイベント
        /// </summary>
        public event Action<IReadOnlyList<Todo>>? NotificationRequested;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public TodoNotificationService(ITodoService todoService)
        {
            _todoService = todoService;

            // タイマーの初期設定
            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMinutes(MonitoringIntervalMinutes)
            };

            // タイマーイベントの登録
            _timer.Tick += OnTimerTick;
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
            _ = CheckUpcomingTodosAsync();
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
        private async void OnTimerTick(object? sender, EventArgs e)
        {
            await CheckUpcomingTodosAsync();
        }

        /// <summary>
        /// 期日が近い未完了のTODOを確認する
        /// </summary>
        private async Task CheckUpcomingTodosAsync()
        {
            // 監視処理の重複実行を防止
            if (_isChecking)
            {
                return;
            }

            try
            {
                _isChecking = true;

                // 現在日時を取得
                DateTime now = DateTime.Now;

                Debug.WriteLine(
                    $"[TodoNotificationService] 監視開始：{now:yyyy/MM/dd HH:mm:ss}");

                // 通知対象のTODOを取得
                var upcomingTodos =
                    await _todoService.GetUpcomingTodosAsync(now);

                // データ取得中に監視が停止された場合
                if (!_timer.IsEnabled)
                {
                    return;
                }

                Debug.WriteLine(
                    $"[TodoNotificationService] 通知対象：{upcomingTodos.Count}件");

                // 通知対象が存在しない場合
                if (upcomingTodos.Count == 0)
                {
                    return;
                }

                // まだ通知していないTODOを抽出
                var newTodos = upcomingTodos
                    .Where(todo => !_notifiedTodos.Contains(
                        (todo.Id, todo.CreatedAt, todo.DueDate)))
                    .ToList();

                // すべて通知済みの場合
                if (newTodos.Count == 0)
                {
                    return;
                }

                Debug.WriteLine(
                    $"[TodoNotificationService] 新規通知対象：{newTodos.Count}件");

                // 通知対象のTODOをまとめて通知
                if (!RaiseNotificationRequested(upcomingTodos))
                {
                    return;
                }

                // 通知済みとして登録
                foreach (var todo in newTodos)
                {
                    _notifiedTodos.Add(
                        (todo.Id, todo.CreatedAt, todo.DueDate));
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"[TodoNotificationService] 監視エラー：{ex}");
            }
            finally
            {
                _isChecking = false;
            }
        }

        /// <summary>
        /// 通知要求イベントを発行する
        /// </summary>
        /// <returns>イベントを発行できた場合はtrue</returns>
        private bool RaiseNotificationRequested(
            IReadOnlyList<Todo> todos)
        {
            var handler = NotificationRequested;

            // イベントの購読者が存在しない場合
            if (handler is null)
            {
                return false;
            }

            // 通知イベントを発行
            handler.Invoke(todos);

            return true;
        }
    }
}
