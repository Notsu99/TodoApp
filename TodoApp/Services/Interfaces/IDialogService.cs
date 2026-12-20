using System;
using System.Collections.Generic;
using System.Text;

namespace TodoApp.Services.Interfaces
{
    /// <summary>
    /// ダイアログの表示に関する処理を定義する
    /// </summary>
    public interface IDialogService
    {
        /// <summary>
        /// 確認ダイアログを表示する
        /// </summary>
        /// <param name="message">表示するメッセージ</param>
        /// <param name="title">ダイアログのタイトル</param>
        /// <returns>はいの場合はtrue、それ以外はfalse</returns>
        bool ShowConfirmation(string message, string title);

        /// <summary>
        /// エラーダイアログを表示する
        /// </summary>
        void ShowError(string message, string title);

        /// <summary>
        /// 情報ダイアログを表示する
        /// </summary>
        void ShowInformation(string message, string title);
    }
}
