using System.Text.Json.Serialization;

namespace TodoApp.Models
{
    /// <summary>
    /// TODOの情報を管理するモデル
    /// </summary>
    public class Todo
    {
        /// <summary>
        /// Todoの識別ID
        /// </summary>
        [JsonRequired]
        public int Id { get; set; }

        /// <summary>
        /// タイトル
        /// </summary>
        [JsonRequired]
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// 詳細
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 期日（日時）
        /// </summary>
        [JsonRequired]
        public DateTime DueDate { get; set; }

        /// <summary>
        /// 完了状態
        /// </summary>
        [JsonRequired]
        public bool IsCompleted { get; set; }

        /// <summary>
        /// 作成日時
        /// </summary>
        [JsonRequired]
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 更新日時
        /// </summary>
        [JsonRequired]
        public DateTime UpdatedAt { get; set; }
    }
}