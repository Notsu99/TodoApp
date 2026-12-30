using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.ComponentModel.DataAnnotations;
using TodoApp.Models;
using TodoApp.Services.Interfaces;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// Todo登録・編集画面のViewModel
    /// </summary>
    public partial class TodoEditViewModel : ObservableValidator
    {
        private readonly ITodoService _todoService;
        private readonly INavigationService _navigationService;
        private readonly IDialogService _dialogService;

        // 現在日時の取得
        private readonly TimeProvider _timeProvider;

        // 初期時刻
        private const int DefaultHour = 9;
        private const int DefaultMinute = 0;

        // 一覧画面へ戻る際の日付
        private DateTime _returnDate;

        /// <summary>
        /// 編集対象のTodoのID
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
        [Range(0, 23, ErrorMessage = "時は0～23の範囲で選択してください。")]
        private int _selectedHour = DefaultHour;

        /// <summary>
        /// 選択された分
        /// </summary>
        [ObservableProperty]
        [NotifyDataErrorInfo]
        [Range(0, 59, ErrorMessage = "分は0～59の範囲で選択してください。")]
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

        /// <summary>
        /// 編集モードかどうか
        /// </summary>
        public bool IsEditMode => TodoId.HasValue;

        /// <summary>
        /// 入力可能かどうか
        /// </summary>
        public bool CanEdit => !IsBusy && !IsSaved;

        /// <summary>
        /// 画面タイトル
        /// </summary>
        public string ScreenTitle =>
            IsEditMode ? "TODO編集" : "TODO登録";

        /// <summary>
        /// 保存ボタンの表示文字
        /// </summary>
        public string SaveButtonText =>
            IsEditMode ? "更新" : "登録";

        /// <summary>
        /// キャンセルボタンの表示文字
        /// </summary>
        public string CancelButtonText =>
            IsSaved ? "一覧へ戻る" : "キャンセル";

        /// <summary>
        /// 時の選択肢（0～23）
        /// </summary>
        public IReadOnlyList<int> Hours { get; }
            = Enumerable.Range(0, 24).ToList();

        /// <summary>
        /// 分の選択肢（0～59）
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
            TimeProvider timeProvider)
        {
            _todoService = todoService;
            _navigationService = navigationService;
            _dialogService = dialogService;
            _timeProvider = timeProvider;

            // 入力エラーの変更時に保存ボタンの実行可否を更新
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
            var todo = await _todoService.GetTodoByIdAsync(todoId);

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
        /// 保存処理を実行できるか判定する
        /// </summary>
        private bool CanSave()
        {
            return !HasErrors && !IsBusy && !IsSaved;
        }

        /// <summary>
        /// キャンセル処理を実行できるか判定する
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
            // 現在日時を取得
            var now = _timeProvider.GetLocalNow();

            // 現在の時・分を設定
            SelectedHour = now.Hour;
            SelectedMinute = now.Minute;
        }

        /// <summary>
        /// 画面の入力内容からTodoモデルを生成する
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
        /// Todoを登録・更新する
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanSave))]
        private async Task SaveAsync()
        {
            // 保存前に全項目を再検証
            ValidateAllProperties();

            if (!CanSave())
            {
                return;
            }

            try
            {
                IsBusy = true;

                // 入力内容からTodoモデルを生成
                var todo = CreateTodo();

                if (IsEditMode)
                {
                    // 更新処理
                    await _todoService.UpdateTodoAsync(todo);
                }
                else
                {
                    // 新規登録処理
                    await _todoService.AddTodoAsync(todo);
                }

                // 保存成功後の状態を更新
                IsSaved = true;
                _returnDate = todo.DueDate.Date;

                // 保存した期日の一覧画面へ戻る
                await ReturnToListAsync();
            }
            catch (Exception)
            {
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
        /// 保存せずに一覧画面へ戻る
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanCancel))]
        private async Task CancelAsync()
        {
            try
            {
                IsBusy = true;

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
            catch (Exception)
            {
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
