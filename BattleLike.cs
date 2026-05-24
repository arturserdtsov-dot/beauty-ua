using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class BattleLike
    {
        [Key]
        public int Id { get; set; }

        [Required] public string UserId { get; set; } = string.Empty;
        [Required] public int ParticipantId { get; set; }
        public DateTime LikedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("UserId")] public virtual ApplicationUser User { get; set; } = null!;
        [ForeignKey("ParticipantId")] public virtual WeeklyBattleParticipant Participant { get; set; } = null!;
    }
}