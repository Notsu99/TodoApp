using System;
using System.IO;

namespace TodoApp.Settings
{
    /// <summary>
    /// ログ出力に関する設定を管理する
    /// </summary>
    public sealed class LoggingSettings
    {
        /// <summary>
        /// ログファイルの保存先フォルダ
        /// </summary>
        public string LogDirectoryPath { get; init; } =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "TodoApp",
                "Logs");

        /// <summary>
        /// ログファイル名
        /// </summary>
        public string LogFileName { get; init; } =
            "todoapp-.log";

        /// <summary>
        /// ログファイルのフルパス
        /// </summary>
        public string LogFilePath =>
            Path.Combine(
                LogDirectoryPath,
                LogFileName);

        /// <summary>
        /// ログファイルの最大保持数
        /// </summary>
        public int RetainedFileCountLimit { get; init; } = 30;

        /// <summary>
        /// ログファイルのサイズ上限の目安（10MiB）
        /// </summary>
        public long FileSizeLimitBytes { get; init; } =
            10L * 1024 * 1024;

        /// <summary>
        /// ログの出力形式
        /// </summary>
        public string OutputTemplate { get; init; } =
            "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} " +
            "[{Level:u3}] " +
            "[{SourceContext}] " +
            "{Message:lj}" +
            "{NewLine}{Exception}";
    }
}