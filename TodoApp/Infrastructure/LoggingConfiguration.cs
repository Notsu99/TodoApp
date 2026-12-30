using Serilog;
using Serilog.Events;
using System;
using System.IO;
using System.Text;
using TodoApp.Settings;

namespace TodoApp.Infrastructure
{
    /// <summary>
    /// アプリケーションのログ出力を設定する
    /// </summary>
    public static class LoggingConfiguration
    {
        /// <summary>
        /// Serilogのロガーを生成する
        /// </summary>
        /// <param name="settings">ログ設定</param>
        /// <returns>設定済みのロガー</returns>
        public static Serilog.ILogger CreateLogger(
            LoggingSettings settings)
        {
            ArgumentNullException.ThrowIfNull(settings);

            // ログ保存先フォルダを作成
            Directory.CreateDirectory(
                settings.LogDirectoryPath);

            // ログ出力レベルを設定
#if DEBUG
            var minimumLevel = LogEventLevel.Debug;
#else
            var minimumLevel = LogEventLevel.Information;
#endif

            // Serilogの設定
            return new LoggerConfiguration()

                // 最低出力レベル
                .MinimumLevel.Is(minimumLevel)

                // Microsoft関連のログはWarning以上
                .MinimumLevel.Override(
                    "Microsoft",
                    LogEventLevel.Warning)

                // System関連のログはWarning以上
                .MinimumLevel.Override(
                    "System",
                    LogEventLevel.Warning)

                // ログのコンテキスト情報を使用
                .Enrich.FromLogContext()

                // ファイルへのログ出力
                .WriteTo.File(
                    path: settings.LogFilePath,

                    // 出力形式
                    outputTemplate: settings.OutputTemplate,

                    // 日付ごとにファイルを分割
                    rollingInterval: RollingInterval.Day,

                    // ログファイルの最大保持数
                    retainedFileCountLimit:
                        settings.RetainedFileCountLimit,

                    // ファイルサイズの上限
                    fileSizeLimitBytes:
                        settings.FileSizeLimitBytes,

                    // サイズ上限に達したら分割
                    rollOnFileSizeLimit: true,

                    // 書き込みをバッファリングしない
                    buffered: false,

                    // 複数プロセスからのログ出力を許可
                    shared: true,

                    // UTF-8で出力
                    encoding: new UTF8Encoding(false))

                // ロガーを生成
                .CreateLogger();
        }
    }
}