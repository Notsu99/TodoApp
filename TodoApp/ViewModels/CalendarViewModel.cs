using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.IO;
using System.Text.Json;
using TodoApp.Services.Interfaces;

namespace TodoApp.ViewModels
{
    /// <summary>
    /// カレンダー画面のViewModel
    /// </summary>
    public partial class CalendarViewModel : ObservableObject
    {
        // 画面遷移サービス
        private readonly INavigationService _navigationService;

        // 現在日時の取得
        private readonly TimeProvider _timeProvider;

        /// <summary>
        /// カレンダーで選択している日付
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(OpenTodoListCommand))]
        private DateTime? _selectedDate;

        /// <summary>
        /// カレンダーに表示している日付
        /// </summary>
        [ObservableProperty]
        private DateTime _displayDate;

        /// <summary>
        /// エラーメッセージ
        /// </summary>
        [ObservableProperty]
        private string _errorMessage = string.Empty;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public CalendarViewModel(
            INavigationService navigationService,
            TimeProvider timeProvider)
        {
            _navigationService = navigationService;
            _timeProvider = timeProvider;

            // カレンダーの初期日付を本日に設定
            SelectToday();
        }

        /// <summary>
        /// 今日の日付に戻る
        /// </summary>
        [RelayCommand]
        private void SelectToday()
        {
            // 本日の日付を取得
            var today = _timeProvider.GetLocalNow().Date;

            SelectedDate = today;
            DisplayDate = today;
        }

        /// <summary>
        /// TODO一覧画面へ遷移できるか判定する
        /// </summary>
        private bool CanOpenTodoList()
        {
            return SelectedDate.HasValue;
        }

        /// <summary>
        /// 日付別TODO一覧画面へ遷移する
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanOpenTodoList))]
        private async Task OpenTodoListAsync()
        {
            if (SelectedDate is not DateTime selectedDate)
            {
                return;
            }

            await ExecuteNavigationAsync(
                () => _navigationService
                    .NavigateToTodoListAsync(selectedDate));
        }

        /// <summary>
        /// TODO全件一覧画面へ遷移する
        /// </summary>
        [RelayCommand]
        private async Task OpenAllTodosAsync()
        {
            await ExecuteNavigationAsync(
                _navigationService.NavigateToAllTodosAsync);
        }

        /// <summary>
        /// 画面遷移処理と例外処理を共通化する
        /// </summary>
        /// <param name="navigationAction">画面遷移処理</param>
        private async Task ExecuteNavigationAsync(
            Func<Task> navigationAction)
        {
            ErrorMessage = string.Empty;

            try
            {
                await navigationAction();
            }
            catch (JsonException)
            {
                ErrorMessage =
                    "TODOデータの形式が正しくありません。";
            }
            catch (IOException)
            {
                ErrorMessage =
                    "TODOデータの読み込みに失敗しました。";
            }
            catch (UnauthorizedAccessException)
            {
                ErrorMessage =
                    "TODOデータへのアクセス権限がありません。";
            }
        }
    }
}