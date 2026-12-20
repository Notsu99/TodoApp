using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace TodoApp.Views
{
    /// <summary>
    /// CalendarView.xaml の相互作用ロジック
    /// </summary>
    public partial class CalendarView : UserControl
    {
        public CalendarView()
        {
            InitializeComponent();
        }

        /// <summary>
        /// カレンダー操作後のマウスキャプチャを解除する
        /// </summary>
        private void Calendar_PreviewMouseUp(
            object sender,
            MouseButtonEventArgs e)
        {
            if (Mouse.Captured is CalendarItem calendarItem)
            {
                calendarItem.ReleaseMouseCapture();
            }
        }
    }
}
