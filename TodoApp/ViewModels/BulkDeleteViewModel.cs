using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using TodoApp.Models;
using TodoApp.Services.Interfaces;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// 一括削除画面のViewModel
    /// </summary>
    public partial class BulkDeleteViewModel : ObservableObject
    {
        private readonly ITodoService _todoService;

        private readonly IDialogService _dialogService;

        private readonly ILogger<BulkDeleteViewModel> _logger;

        // ポップアップ表示時点の削除候補
        private BulkDeleteTarget[] _displayedTodos =
            Array.Empty<BulkDeleteTarget>();

        /// <summary>
        /// 画面終了要求
        /// </summary>
        public event Action? CloseRequested;

        /// <summary>
        /// 一覧の再読み込みが必要かどうか
        /// </summary>
        public bool RequiresReload { get; private set; }

        public int DisplayedCount =>
            _displayedTodos.Length;

        /// <summary>
        /// 選択された削除条件
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(TargetCount))]
        [NotifyPropertyChangedFor(nameof(SelectionMessage))]
        [NotifyPropertyChangedFor(nameof(IsAll))]
        [NotifyPropertyChangedFor(nameof(IsCompleted))]
        [NotifyPropertyChangedFor(nameof(IsIncomplete))]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        private BulkDeleteType _selectedType =
            BulkDeleteType.None;

        /// <summary>
        /// 処理中かどうか
        /// </summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanInteract))]
        [NotifyPropertyChangedFor(nameof(DeleteButtonText))]
        [NotifyCanExecuteChangedFor(nameof(DeleteCommand))]
        private bool _isBusy;

        public bool CanInteract => !IsBusy;

        public string DeleteButtonText =>
            IsBusy ? "処理中…" : "削除する";

        /// <summary>
        /// すべて
        /// </summary>
        public bool IsAll
        {
            get => SelectedType == BulkDeleteType.All;

            set
            {
                if (value)
                {
                    SelectedType = BulkDeleteType.All;
                }
            }
        }

        /// <summary>
        /// 完了
        /// </summary>
        public bool IsCompleted
        {
            get => SelectedType == BulkDeleteType.Completed;

            set
            {
                if (value)
                {
                    SelectedType = BulkDeleteType.Completed;
                }
            }
        }

        /// <summary>
        /// 未完了
        /// </summary>
        public bool IsIncomplete
        {
            get => SelectedType == BulkDeleteType.Incomplete;

            set
            {
                if (value)
                {
                    SelectedType = BulkDeleteType.Incomplete;
                }
            }
        }

        /// <summary>
        /// 削除対象件数
        /// </summary>
        public int TargetCount =>
            _displayedTodos.Count(
                todo => todo.Matches(SelectedType));

        /// <summary>
        /// 削除対象の説明
        /// </summary>
        public string SelectionMessage =>
            SelectedType == BulkDeleteType.None
                ? "削除する対象を選択してください。"
                : TargetCount == 0
                    ? "選択した条件に一致するTODOはありません。"
                    : $"削除対象は {TargetCount} 件です。";

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public BulkDeleteViewModel(
            ITodoService todoService,
            IDialogService dialogService,
            ILogger<BulkDeleteViewModel> logger)
        {
            _todoService = todoService;
            _dialogService = dialogService;
            _logger = logger;
        }

        /// <summary>
        /// 一括削除画面を初期化する
        /// </summary>
        public void Initialize(
            IReadOnlyCollection<BulkDeleteTarget> displayedTodos)
        {
            ArgumentNullException.ThrowIfNull(displayedTodos);

            _displayedTodos = displayedTodos.ToArray();

            RequiresReload = false;

            SelectedType = BulkDeleteType.None;

            OnPropertyChanged(nameof(DisplayedCount));
            OnPropertyChanged(nameof(TargetCount));
            OnPropertyChanged(nameof(SelectionMessage));

            DeleteCommand.NotifyCanExecuteChanged();
        }

        /// <summary>
        /// 削除処理の実行可否
        /// </summary>
        private bool CanDelete()
        {
            return !IsBusy && TargetCount > 0;
        }

        /// <summary>
        /// 一括削除を実行する
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanDelete))]
        private async Task DeleteAsync()
        {
            if (!CanDelete())
            {
                return;
            }

            var type = SelectedType;
            var count = TargetCount;

            var label = type switch
            {
                BulkDeleteType.All => "すべて",
                BulkDeleteType.Completed => "完了",
                BulkDeleteType.Incomplete => "未完了",

                _ => throw new InvalidOperationException(
                    "削除対象が未選択です。")
            };

            try
            {
                IsBusy = true;

                // 最終確認
                var confirmed =
                    _dialogService.ShowConfirmation(
                        $"表示中のTODOのうち「{label}」に該当する " +
                        $"{count} 件を削除します。\n" +
                        "この操作は元に戻せません。削除しますか？",
                        "TODO一括削除の確認");

                if (!confirmed)
                {
                    _logger.LogDebug(
                        "一括削除の確認でキャンセルされました。" +
                        " 削除条件：{DeleteType}" +
                        " 対象件数：{TargetCount}",
                        type,
                        count);

                    return;
                }

                // 成否にかかわらず一覧の再読み込みを行う
                RequiresReload = true;

                await _todoService.BulkDeleteTodosAsync(
                    _displayedTodos,
                    type);
            }
            catch (InvalidOperationException ex)
            {
                _logger.LogWarning(
                    "一括削除処理を中止しました。" +
                    " 削除条件：{DeleteType}" +
                    " 対象件数：{TargetCount}" +
                    " 例外種別：{ExceptionType}",
                    type,
                    count,
                    ex.GetType().Name);

                _dialogService.ShowError(
                    "削除対象を照合できなかったため、" +
                    "削除を中止しました。\n" +
                    "一覧を再読み込みしてから対象を確認してください。",
                    "一括削除の中止");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "一括削除に失敗しました。" +
                    " 削除条件：{DeleteType}" +
                    " 対象件数：{TargetCount}" +
                    " 例外種別：{ExceptionType}" +
                    " エラーコード：{ErrorCode}",
                    type,
                    count,
                    ex.GetType().Name,
                    ex.HResult);

                _dialogService.ShowError(
                    "一括削除に失敗しました。" +
                    "TODOの保存状態を確認してください。",
                    "一括削除エラー");
            }
            finally
            {
                IsBusy = false;
            }

            if (RequiresReload)
            {
                CloseRequested?.Invoke();
            }
        }
    }
}