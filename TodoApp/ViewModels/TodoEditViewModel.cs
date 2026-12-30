using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using TodoApp.Models;
using TodoApp.Services.Interfaces;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// TODO登録・編集画面のViewModel
    /// </summary>
    public partial class TodoEditViewModel : ObservableValidator
    {
        private readonly ITodoService _todoService;
        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;

        // 現在日時の取得
        private readonly TimeProvider _timeProvider;

        // ロガー
        private readonly ILogger<TodoEditViewModel> _logger;

        // 初期時刻
        private const int DefaultHour = 9;
        private const int DefaultMinute = 0;

        // 一覧画面へ戻る際の日付
        private DateTime _returnDate;

        /// <summary>
        /// 編集対象のTODOのID
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsEditMode))]
        [NotifyPropertyChangedFor(nameof(ScreenTitle))]
        [NotifyPropertyChangedFor(nameof(SaveButtonText))]
        private int? _todoId;

        /// <summary>
        /// タイトル
        /// </summary>
        [ObservableProperty]
        [NotifyDataErrorInfo]
        [Required(ErrorMessage = "タイトルを入力してください。")]
        private string _title = string.Empty;

        /// <summary>
        /// 詳細
        /// </summary>
        [ObservableProperty]
        private string? _description;

        /// <summary>
        /// 期日
        /// </summary>
        [ObservableProperty]
        [NotifyDataErrorInfo]
        [Required(ErrorMessage = "期日を選択してください。")]
        private DateTime? _dueDate;

        /// <summary>
        /// 選択された時
        /// </summary>
        [ObservableProperty]
        [NotifyDataErrorInfo]
        [Range(0, 23,
            ErrorMessage = "時は0～23の範囲で選択してください。")]
        private int _selectedHour = DefaultHour;

        /// <summary>
        /// 選択された分
        /// </summary>
        [ObservableProperty]
        [NotifyDataErrorInfo]
        [Range(0, 59,
            ErrorMessage = "分は0～59の範囲で選択してください。")]
        private int _selectedMinute = DefaultMinute;

        /// <summary>
        /// 処理中かどうか
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        [NotifyCanExecuteChangedFor(nameof(CancelCommand))]
        [NotifyCanExecuteChangedFor(nameof(SetCurrentTimeCommand))]
        [NotifyPropertyChangedFor(nameof(CanEdit))]
        private bool _isBusy;

        /// <summary>
        /// 保存が完了しているかどうか
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        [NotifyCanExecuteChangedFor(nameof(SetCurrentTimeCommand))]
        [NotifyPropertyChangedFor(nameof(CanEdit))]
        [NotifyPropertyChangedFor(nameof(CancelButtonText))]
        private bool _isSaved;

        public bool IsEditMode => TodoId.HasValue;

        public bool CanEdit => !IsBusy && !IsSaved;

        public string ScreenTitle =>
            IsEditMode ? "TODO編集" : "TODO登録";

        public string SaveButtonText =>
            IsEditMode ? "更新" : "登録";

        public string CancelButtonText =>
            IsSaved ? "一覧へ戻る" : "キャンセル";

        /// <summary>
        /// 時の選択肢
        /// </summary>
        public IReadOnlyList<int> Hours { get; }
            = Enumerable.Range(0, 24).ToList();

        /// <summary>
        /// 分の選択肢
        /// </summary>
        public IReadOnlyList<int> Minutes { get; }
            = Enumerable.Range(0, 60).ToList();

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public TodoEditViewModel(
            ITodoService todoService,
            INavigationService navigationService,
            IDialogService dialogService,
            TimeProvider timeProvider,
            ILogger<TodoEditViewModel> logger)
        {
            _todoService = todoService;
            _navigationService = navigationService;
            _dialogService = dialogService;
            _timeProvider = timeProvider;
            _logger = logger;

            ErrorsChanged += (_, _) =>
                SaveCommand.NotifyCanExecuteChanged();
        }

        /// <summary>
        /// 新規登録画面の初期化
        /// </summary>
        public void InitializeForCreate(DateTime selectedDate)
        {
            TodoId = null;
            IsSaved = false;

            Title = string.Empty;
            Description = null;

            DueDate = selectedDate.Date;
            SelectedHour = DefaultHour;
            SelectedMinute = DefaultMinute;

            _returnDate = selectedDate.Date;

            ValidateAllProperties();
        }

        /// <summary>
        /// 編集画面の初期化
        /// </summary>
        public async Task InitializeForEditAsync(int todoId)
        {
            var todo =
                await _todoService.GetTodoByIdAsync(todoId);

            if (todo is null)
            {
                throw new KeyNotFoundException(
                    $"ID：{todoId} のTodoが見つかりません。");
            }

            TodoId = todo.Id;
            IsSaved = false;

            Title = todo.Title;
            Description = todo.Description;

            DueDate = todo.DueDate.Date;
            SelectedHour = todo.DueDate.Hour;
            SelectedMinute = todo.DueDate.Minute;

            _returnDate = todo.DueDate.Date;

            ValidateAllProperties();
        }

        /// <summary>
        /// 保存処理の実行可否
        /// </summary>
        private bool CanSave()
        {
            return !HasErrors && !IsBusy && !IsSaved;
        }

        /// <summary>
        /// キャンセル処理の実行可否
        /// </summary>
        private bool CanCancel()
        {
            return !IsBusy;
        }

        /// <summary>
        /// 時刻の入力欄に現在時刻を設定する
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanEdit))]
        private void SetCurrentTime()
        {
            var now = _timeProvider.GetLocalNow();

            SelectedHour = now.Hour;
            SelectedMinute = now.Minute;

            _logger.LogDebug(
                "現在時刻を入力欄に設定しました。");
        }

        /// <summary>
        /// 画面の入力内容からTODOモデルを生成する
        /// </summary>
        private Todo CreateTodo()
        {
            if (DueDate is not DateTime date)
            {
                throw new InvalidOperationException(
                    "期日が設定されていません。");
            }

            return new Todo
            {
                Id = TodoId ?? 0,
                Title = Title.Trim(),
                Description = Description?.Trim(),

                DueDate = date.Date
                    .AddHours(SelectedHour)
                    .AddMinutes(SelectedMinute)
            };
        }

        /// <summary>
        /// TODOを登録・更新する
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanSave))]
        private async Task SaveAsync()
        {
            ValidateAllProperties();

            if (!CanSave())
            {
                return;
            }

            try
            {
                IsBusy = true;

                var todo = CreateTodo();

                if (IsEditMode)
                {
                    await _todoService.UpdateTodoAsync(todo);
                }
                else
                {
                    await _todoService.AddTodoAsync(todo);
                }

                // 保存成功後の状態を更新
                IsSaved = true;

                _returnDate = todo.DueDate.Date;

                await ReturnToListAsync();
            }
            catch (KeyNotFoundException)
            {
                _logger.LogWarning(
                    "更新対象のTODOが見つかりません。" +
                    " ID：{TodoId}",
                    TodoId);

                _dialogService.ShowError(
                    "更新対象のTODOが見つかりません。",
                    "更新エラー");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(
                    "TODOの保存権限がありません。" +
                    " 編集モード：{IsEditMode}" +
                    " エラーコード：{ErrorCode}",
                    IsEditMode,
                    ex.HResult);

                _dialogService.ShowError(
                    "保存先へのアクセス権限がありません。",
                    "保存エラー");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "TODOの保存に失敗しました。" +
                    " 編集モード：{IsEditMode}" +
                    " ID：{TodoId}" +
                    " 例外種別：{ExceptionType}" +
                    " エラーコード：{ErrorCode}",
                    IsEditMode,
                    TodoId,
                    ex.GetType().Name,
                    ex.HResult);

                _dialogService.ShowError(
                    "TODOの保存に失敗しました。",
                    "保存エラー");
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 一覧画面へ戻る
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanCancel))]
        private async Task CancelAsync()
        {
            try
            {
                IsBusy = true;

                if (!IsSaved)
                {
                    _logger.LogDebug(
                        "TODOの登録・編集をキャンセルしました。" +
                        " 編集モード：{IsEditMode}",
                        IsEditMode);
                }

                await ReturnToListAsync();
            }
            finally
            {
                IsBusy = false;
            }
        }

        /// <summary>
        /// 遷移元のTODO一覧画面へ戻る
        /// </summary>
        private async Task ReturnToListAsync()
        {
            try
            {
                await _navigationService
                    .ReturnToTodoListAsync(_returnDate);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "TODO一覧画面への復帰に失敗しました。" +
                    " 保存済み：{IsSaved}" +
                    " 例外種別：{ExceptionType}" +
                    " エラーコード：{ErrorCode}",
                    IsSaved,
                    ex.GetType().Name,
                    ex.HResult);

                var message = IsSaved
                    ? "TODOは保存されましたが、一覧の読み込みに失敗しました。"
                    : "TODO一覧の読み込みに失敗しました。";

                _dialogService.ShowError(
                    message,
                    "画面遷移エラー");
            }
        }
    }
}