using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.Logging;
using TodoApp.Services.Interfaces;
using TodoApp.ViewModels;

namespace TodoApp.Services.Implementations
{
    /// <summary>
    /// 画面遷移を管理するサービス
    /// </summary>
    public class NavigationService
        : ObservableObject, INavigationService
    {
        // カレンダー画面ViewModel生成用ファクトリ
        private readonly Func<CalendarViewModel>
            _calendarViewModelFactory;

        // TODO一覧画面ViewModel生成用ファクトリ
        private readonly Func<TodoListViewModel>
            _todoListViewModelFactory;

        // TODO登録・編集画面ViewModel生成用ファクトリ
        private readonly Func<TodoEditViewModel>
            _todoEditViewModelFactory;

        // TODO全件一覧画面ViewModel生成用ファクトリ
        private readonly Func<AllTodosViewModel>
            _allTodosViewModelFactory;

        // ロガー
        private readonly ILogger<NavigationService> _logger;

        // 現在表示しているViewModel
        private ObservableObject? _currentViewModel;

        // 画面遷移中かどうか
        private bool _isNavigating;

        // 編集画面へ遷移する前の全件一覧ViewModel
        private AllTodosViewModel?
            _returnAllTodosViewModel;

        /// <summary>
        /// 現在表示している画面のViewModel
        /// </summary>
        public ObservableObject? CurrentViewModel
        {
            get => _currentViewModel;

            private set =>
                SetProperty(ref _currentViewModel, value);
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public NavigationService(
            Func<CalendarViewModel> calendarViewModelFactory,
            Func<TodoListViewModel> todoListViewModelFactory,
            Func<TodoEditViewModel> todoEditViewModelFactory,
            Func<AllTodosViewModel> allTodosViewModelFactory,
            ILogger<NavigationService> logger)
        {
            _calendarViewModelFactory =
                calendarViewModelFactory;

            _todoListViewModelFactory =
                todoListViewModelFactory;

            _todoEditViewModelFactory =
                todoEditViewModelFactory;

            _allTodosViewModelFactory =
                allTodosViewModelFactory;

            _logger = logger;
        }

        /// <summary>
        /// カレンダー画面に遷移する
        /// </summary>
        public void NavigateToCalendar()
        {
            if (_isNavigating)
            {
                _logger.LogDebug(
                    "画面遷移中のため、カレンダー画面への" +
                    "遷移をスキップしました。");

                return;
            }

            try
            {
                _isNavigating = true;

                CurrentViewModel =
                    _calendarViewModelFactory();

                // 遷移元の保持情報をクリア
                _returnAllTodosViewModel = null;

                _logger.LogDebug(
                    "カレンダー画面に遷移しました。");
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>
        /// 指定した日付のTODO一覧画面に遷移する
        /// </summary>
        public async Task NavigateToTodoListAsync(
            DateTime selectedDate)
        {
            if (_isNavigating)
            {
                _logger.LogDebug(
                    "画面遷移中のため、TODO一覧画面への" +
                    "遷移をスキップしました。");

                return;
            }

            try
            {
                _isNavigating = true;

                // TODO一覧画面のViewModelを取得
                var viewModel =
                    _todoListViewModelFactory();

                // 選択した日付のTODOを取得
                await viewModel.LoadTodosAsync(
                    selectedDate);

                // 表示画面を変更
                CurrentViewModel = viewModel;

                // 遷移元の保持情報をクリア
                _returnAllTodosViewModel = null;

                _logger.LogDebug(
                    "日付別TODO一覧画面に遷移しました。");
            }
            catch (Exception ex)
            {
                _logger.LogDebug(
                    "日付別TODO一覧画面への遷移に失敗しました。" +
                    " 例外種別：{ExceptionType}",
                    ex.GetType().Name);

                throw;
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>
        /// TODO全件一覧画面へ遷移する
        /// </summary>
        public async Task NavigateToAllTodosAsync()
        {
            if (_isNavigating)
            {
                _logger.LogDebug(
                    "画面遷移中のため、TODO全件一覧画面への" +
                    "遷移をスキップしました。");

                return;
            }

            try
            {
                _isNavigating = true;

                // 全件一覧画面のViewModelを生成
                var viewModel =
                    _allTodosViewModelFactory();

                // すべてのTODOを読み込む
                await viewModel.LoadTodosAsync();

                // 表示画面を変更
                CurrentViewModel = viewModel;

                // 遷移元の保持情報をクリア
                _returnAllTodosViewModel = null;

                _logger.LogDebug(
                    "TODO全件一覧画面に遷移しました。");
            }
            catch (Exception ex)
            {
                _logger.LogDebug(
                    "TODO全件一覧画面への遷移に失敗しました。" +
                    " 例外種別：{ExceptionType}",
                    ex.GetType().Name);

                throw;
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>
        /// TODO新規登録画面に遷移する
        /// </summary>
        public void NavigateToTodoCreate(
            DateTime selectedDate)
        {
            if (_isNavigating)
            {
                _logger.LogDebug(
                    "画面遷移中のため、TODO登録画面への" +
                    "遷移をスキップしました。");

                return;
            }

            try
            {
                _isNavigating = true;

                // 登録・編集画面のViewModelを取得
                var viewModel =
                    _todoEditViewModelFactory();

                // 新規登録用に初期化
                viewModel.InitializeForCreate(
                    selectedDate);

                // 新規登録は日付別一覧からの遷移
                _returnAllTodosViewModel = null;

                // 表示画面を変更
                CurrentViewModel = viewModel;

                _logger.LogDebug(
                    "TODO新規登録画面に遷移しました。");
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>
        /// TODO編集画面に遷移する
        /// </summary>
        public async Task NavigateToTodoEditAsync(
            int todoId)
        {
            if (_isNavigating)
            {
                _logger.LogDebug(
                    "画面遷移中のため、TODO編集画面への" +
                    "遷移をスキップしました。");

                return;
            }

            try
            {
                _isNavigating = true;

                // 遷移元が全件一覧の場合はViewModelを保持
                var previousAllTodosViewModel =
                    CurrentViewModel as AllTodosViewModel;

                // 登録・編集画面のViewModelを取得
                var viewModel =
                    _todoEditViewModelFactory();

                // 編集用に初期化
                await viewModel.InitializeForEditAsync(
                    todoId);

                // 初期化成功後に遷移元を保持
                _returnAllTodosViewModel =
                    previousAllTodosViewModel;

                // 表示画面を変更
                CurrentViewModel = viewModel;

                _logger.LogDebug(
                    "TODO編集画面に遷移しました。" +
                    " ID：{TodoId}" +
                    " 全件一覧からの遷移：{FromAllTodos}",
                    todoId,
                    previousAllTodosViewModel is not null);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(
                    "TODO編集画面への遷移に失敗しました。" +
                    " ID：{TodoId}" +
                    " 例外種別：{ExceptionType}",
                    todoId,
                    ex.GetType().Name);

                throw;
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>
        /// TODO登録・編集画面から遷移元の一覧画面へ戻る
        /// </summary>
        public async Task ReturnToTodoListAsync(
            DateTime returnDate)
        {
            if (_isNavigating)
            {
                _logger.LogDebug(
                    "画面遷移中のため、一覧画面への" +
                    "復帰をスキップしました。");

                return;
            }

            // 日付別一覧画面へ戻る場合
            if (_returnAllTodosViewModel is null)
            {
                await NavigateToTodoListAsync(
                    returnDate);

                return;
            }

            try
            {
                _isNavigating = true;

                // 保持していた全件一覧のViewModelを取得
                var viewModel =
                    _returnAllTodosViewModel;

                // 最新のTODO一覧を読み込む
                await viewModel.LoadTodosAsync();

                // 全件一覧画面へ戻る
                CurrentViewModel = viewModel;

                // 遷移元の保持情報をクリア
                _returnAllTodosViewModel = null;

                _logger.LogDebug(
                    "検索条件を維持したまま" +
                    "TODO全件一覧画面に戻りました。");
            }
            catch (Exception ex)
            {
                _logger.LogDebug(
                    "TODO全件一覧画面への復帰に失敗しました。" +
                    " 例外種別：{ExceptionType}",
                    ex.GetType().Name);

                throw;
            }
            finally
            {
                _isNavigating = false;
            }
        }
    }
}