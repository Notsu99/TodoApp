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
        private readonly Func<CalendarViewModel> _calendarViewModelFactory;

        private readonly Func<TodoListViewModel> _todoListViewModelFactory;

        private readonly Func<TodoEditViewModel> _todoEditViewModelFactory;

        private ObservableObject? _currentViewModel;

        private bool _isNavigating;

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
            Func<TodoEditViewModel> todoEditViewModelFactory)
        {
            _calendarViewModelFactory = calendarViewModelFactory;
            _todoListViewModelFactory = todoListViewModelFactory;
            _todoEditViewModelFactory = todoEditViewModelFactory;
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
        }

        /// <summary>
        /// 指定した日付のTodo一覧画面に遷移する
        /// </summary>
        public async Task NavigateToTodoListAsync(DateTime selectedDate)
        {
            if (_isNavigating)
            {
                return;
            }

            try
            {
                _isNavigating = true;

                // Todo一覧画面のViewModelを取得
                var viewModel = _todoListViewModelFactory();

                // 選択した日付のTodoを取得
                await viewModel.LoadTodosAsync(selectedDate);

                // 表示画面を変更
                CurrentViewModel = viewModel;
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>
        /// Todo新規登録画面に遷移する
        /// </summary>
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

                // 表示画面を変更
                CurrentViewModel = viewModel;
            }
            finally
            {
                _isNavigating = false;
            }
        }

        /// <summary>
        /// Todo編集画面に遷移する
        /// </summary>
        public async Task NavigateToTodoEditAsync(int todoId)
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

                // 編集用に初期化
                await viewModel.InitializeForEditAsync(todoId);

                // 表示画面を変更
                CurrentViewModel = viewModel;
            }
            finally
            {
                _isNavigating = false;
            }
        }
    }
}
