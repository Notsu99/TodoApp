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
        private readonly INavigationService _navigationService;

        /// <summary>
        /// カレンダーで選択している日付
        /// </summary>
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(OpenTodoListCommand))]
        private DateTime? _selectedDate = DateTime.Today;

        /// <summary>
        /// カレンダーに表示している日付
        /// </summary>
        [ObservableProperty]
        private DateTime _displayDate = DateTime.Today;

        /// <summary>
        /// エラーメッセージ
        /// </summary>
        [ObservableProperty]
        private string _errorMessage = string.Empty;

        /// <summary>
        /// コンストラクタ
        /// </summary>
        public CalendarViewModel(INavigationService navigationService)
        {
            _navigationService = navigationService;
        }

        /// <summary>
        /// 今日の日付に戻る
        /// </summary>
        [RelayCommand]
        private void SelectToday()
        {
            var today = DateTime.Today;

            SelectedDate = today;
            DisplayDate = today;
        }

        /// <summary>
        /// Todo一覧画面へ遷移できるか判定する
        /// </summary>
        private bool CanOpenTodoList()
        {
            return SelectedDate.HasValue;
        }

        /// <summary>
        /// Todo一覧画面へ遷移する
        /// </summary>
        [RelayCommand(CanExecute = nameof(CanOpenTodoList))]
        private async Task OpenTodoListAsync()
        {
            if (SelectedDate is not DateTime selectedDate)
            {
                return;
            }

            ErrorMessage = string.Empty;

            try
            {
                await _navigationService
                    .NavigateToTodoListAsync(selectedDate);
            }
            catch (JsonException)
            {
                ErrorMessage = "TODOデータの形式が正しくありません。";
            }
            catch (IOException)
            {
                ErrorMessage = "TODOデータの読み込みに失敗しました。";
            }
            catch (UnauthorizedAccessException)
            {
                ErrorMessage = "TODOデータへのアクセス権限がありません。";
            }
        }
    }
}
