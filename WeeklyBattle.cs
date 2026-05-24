using System.ComponentModel.DataAnnotations;

namespace BeautyJobSite.Models
{
    public class WeeklyBattle
    {
        [Key]
        public int Id { get; set; }
        [Required] public string Category { get; set; } = string.Empty; 
        public DateTime WeekStart { get; set; }
        public DateTime WeekEnd { get; set; }

        public bool IsActive => DateTime.UtcNow >= WeekStart && DateTime.UtcNow <= WeekEnd;
        public bool IsFinished => DateTime.UtcNow > WeekEnd;
        public bool IsReady => Participants.Count >= 10;

        public virtual ICollection<WeeklyBattleParticipant> Participants { get; set; } = new HashSet<WeeklyBattleParticipant>();
    }
}