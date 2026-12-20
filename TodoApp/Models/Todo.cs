namespace TodoApp.Models
{
    public class Todo
    {
        /// <summary>
        /// Todoの識別ID
        /// </summary>
        public int Id { get; set; }

        // <summary>
        /// タイトル
        /// </summary>
        public string Title { get; set; } = string.Empty;

        /// <summary>
        /// 詳細
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// 期日（日時）
        /// </summary>
        public DateTime DueDate { get; set; }

        /// <summary>
        /// 完了状態
        /// </summary>
        public bool IsCompleted { get; set; }

        /// <summary>
        /// 作成日時
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 更新日時
        /// </summary>
        public DateTime UpdatedAt { get; set; }
    }
}
