using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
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

        // ロガー
        private readonly ILogger<CalendarViewModel> _logger;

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
            TimeProvider timeProvider,
            ILogger<CalendarViewModel> logger)
        {
            _navigationService = navigationService;
            _timeProvider = timeProvider;
            _logger = logger;

            // カレンダーの初期日付を本日に設定
            SelectToday();
        }

        /// <summary>
        /// 今日の日付に戻る
        /// </summary>
        [RelayCommand]
        private void SelectToday()
        {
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
                    .NavigateToTodoListAsync(selectedDate),
                "日付別TODO一覧");
        }

        /// <summary>
        /// TODO全件一覧画面へ遷移する
        /// </summary>
        [RelayCommand]
        private async Task OpenAllTodosAsync()
        {
            await ExecuteNavigationAsync(
                _navigationService.NavigateToAllTodosAsync,
                "TODO全件一覧");
        }

        /// <summary>
        /// 画面遷移処理と例外処理を共通化する
        /// </summary>
        private async Task ExecuteNavigationAsync(
            Func<Task> navigationAction,
            string destination)
        {
            ErrorMessage = string.Empty;

            try
            {
                await navigationAction();
            }
            catch (JsonException ex)
            {
                _logger.LogError(
                    "TODOデータの形式が正しくありません。" +
                    " 遷移先：{Destination}" +
                    " 行番号：{LineNumber}",
                    destination,
                    ex.LineNumber);

                ErrorMessage =
                    "TODOデータの形式が正しくありません。";
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(
                    "TODOデータへのアクセス権限がありません。" +
                    " 遷移先：{Destination}" +
                    " エラーコード：{ErrorCode}",
                    destination,
                    ex.HResult);

                ErrorMessage =
                    "TODOデータへのアクセス権限がありません。";
            }
            catch (IOException ex)
            {
                _logger.LogError(
                    "TODOデータの読み込みに失敗しました。" +
                    " 遷移先：{Destination}" +
                    " エラーコード：{ErrorCode}",
                    destination,
                    ex.HResult);

                ErrorMessage =
                    "TODOデータの読み込みに失敗しました。";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    "画面遷移中に予期しないエラーが発生しました。" +
                    " 遷移先：{Destination}" +
                    " 例外種別：{ExceptionType}" +
                    " エラーコード：{ErrorCode}",
                    destination,
                    ex.GetType().Name,
                    ex.HResult);

                ErrorMessage =
                    "画面の表示に失敗しました。";
            }
        }
    }
}