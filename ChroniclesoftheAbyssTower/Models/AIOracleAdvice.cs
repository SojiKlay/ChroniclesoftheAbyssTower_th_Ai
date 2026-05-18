using SQLite;

namespace ChroniclesoftheAbyssTower.Models
{
    /// <summary>
    /// Stored AI advice generated from real player state.
    /// </summary>
    [Table("AIOracleAdvices")]
    public class AIOracleAdvice
    {
        [PrimaryKey, AutoIncrement]
        public int AdviceId { get; set; }

        [Indexed, NotNull]
        public int PlayerId { get; set; }

        [MaxLength(1000), NotNull]
        public string RequestSummary { get; set; } = string.Empty;

        [MaxLength(2000), NotNull]
        public string AdviceText { get; set; } = string.Empty;

        [MaxLength(80)]
        public string ModelName { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
