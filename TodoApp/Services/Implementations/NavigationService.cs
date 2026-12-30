using CommunityToolkit.Mvvm.ComponentModel;
using TodoApp.Services.Interfaces;
using TodoApp.ViewModels;

namespace TodoApp.Services.Implementations
{
    /// <summary>
    /// 画面遷移を管理するサービス
    /// </summary>
    public class NavigationService : ObservableObject, INavigationService
    {
        // カレンダー画面のViewModel生成用ファクトリ
        private readonly Func<CalendarViewModel> _calendarViewModelFactory;

        // TODO一覧画面のViewModel生成用ファクトリ
        private readonly Func<TodoListViewModel> _todoListViewModelFactory;

        // TODO登録・編集画面のViewModel生成用ファクトリ
        private readonly Func<TodoEditViewModel> _todoEditViewModelFactory;

        // TODO全件一覧画面のViewModel生成用ファクトリ
        private readonly Func<AllTodosViewModel> _allTodosViewModelFactory;

        // 現在表示しているViewModel
        private ObservableObject? _currentViewModel;

        // 画面遷移中かどうか
        private bool _isNavigating;

        // 編集画面へ遷移する前のTODO全件一覧ViewModel
        private AllTodosViewModel? _returnAllTodosViewModel;

        /// <summary>
        /// 現在表示している画面のViewModel
        /// </summary>
        public ObservableObject? CurrentViewModel
        {
            get => _currentViewModel;
            private set => SetProperty(ref _currentViewModel, value);
        }

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public NavigationService(
            Func<CalendarViewModel> calendarViewModelFactory,
            Func<TodoListViewModel> todoListViewModelFactory,
            Func<TodoEditViewModel> todoEditViewModelFactory,
            Func<AllTodosViewModel> allTodosViewModelFactory)
        {
            _calendarViewModelFactory = calendarViewModelFactory;
            _todoListViewModelFactory = todoListViewModelFactory;
            _todoEditViewModelFactory = todoEditViewModelFactory;
            _allTodosViewModelFactory = allTodosViewModelFactory;
        }

        /// <summary>
        /// カレンダー画面に遷移する
        /// </summary>
        public void NavigateToCalendar()
        {
            if (_isNavigating)
            {
                return;
            }

            CurrentViewModel = _calendarViewModelFactory();

            // 遷移元の保持情報をクリア
            _returnAllTodosViewModel = null;
        }

        /// <summary>
        /// 指定した日付のTODO一覧画面に遷移する
        /// </summary>
        /// <param name="selectedDate">選択した日付</param>
        public async Task NavigateToTodoListAsync(DateTime selectedDate)
        {
            if (_isNavigating)
            {
                return;
            }

            try
            {
                _isNavigating = true;

                // TODO一覧画面のViewModelを取得
                var viewModel = _todoListViewModelFactory();

                // 選択した日付のTODOを取得
                await viewModel.LoadTodosAsync(selectedDate);

                // 表示画面を変更
                CurrentViewModel = viewModel;

                // 遷移元の保持情報をクリア
                _returnAllTodosViewModel = null;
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
            // 画面遷移中の場合は何もしない
            if (_isNavigating)
            {
                return;
            }

            try
            {
                _isNavigating = true;

                // TODO全件一覧画面のViewModelを生成
                var viewModel = _allTodosViewModelFactory();

                // すべてのTODOを読み込む
                await viewModel.LoadTodosAsync();

                // 表示中のViewModelを切り替える
                CurrentViewModel = viewModel;

                // 遷移元の保持情報をクリア
                _returnAllTodosViewModel = null;
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>
        /// TODO新規登録画面に遷移する
        /// </summary>
        /// <param name="selectedDate">選択した日付</param>
        public void NavigateToTodoCreate(DateTime selectedDate)
        {
            if (_isNavigating)
            {
                return;
            }

            try
            {
                _isNavigating = true;

                // 登録・編集画面のViewModelを取得
                var viewModel = _todoEditViewModelFactory();

                // 新規登録用に初期化
                viewModel.InitializeForCreate(selectedDate);

                // 新規登録は日付別一覧画面からの遷移
                _returnAllTodosViewModel = null;

                // 表示画面を変更
                CurrentViewModel = viewModel;
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>
        /// TODO編集画面に遷移する
        /// </summary>
        /// <param name="todoId">編集対象のTODOのID</param>
        public async Task NavigateToTodoEditAsync(int todoId)
        {
            if (_isNavigating)
            {
                return;
            }

            try
            {
                _isNavigating = true;

                // 遷移元が全件一覧画面の場合はViewModelを取得
                var previousAllTodosViewModel =
                    CurrentViewModel as AllTodosViewModel;

                // 登録・編集画面のViewModelを取得
                var viewModel = _todoEditViewModelFactory();

                // 編集用に初期化
                await viewModel.InitializeForEditAsync(todoId);

                // 初期化成功後に遷移元を保持
                _returnAllTodosViewModel = previousAllTodosViewModel;

                // 表示画面を変更
                CurrentViewModel = viewModel;
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>
        /// TODO登録・編集画面から遷移元の一覧画面へ戻る
        /// </summary>
        /// <param name="returnDate">
        /// 日付別一覧に戻る場合の対象日付
        /// </param>
        public async Task ReturnToTodoListAsync(DateTime returnDate)
        {
            // 画面遷移中の場合は何もしない
            if (_isNavigating)
            {
                return;
            }

            // 全件一覧画面から遷移していない場合
            if (_returnAllTodosViewModel is null)
            {
                // 日付別TODO一覧画面へ戻る
                await NavigateToTodoListAsync(returnDate);
                return;
            }

            try
            {
                _isNavigating = true;

                // 保持していた全件一覧のViewModelを取得
                var viewModel = _returnAllTodosViewModel;

                // 最新のTODO一覧を読み込む
                await viewModel.LoadTodosAsync();

                // 全件一覧画面へ戻る
                CurrentViewModel = viewModel;

                // 遷移元の保持情報をクリア
                _returnAllTodosViewModel = null;
            }
            finally
            {
                _isNavigating = false;
            }
        }
    }
}