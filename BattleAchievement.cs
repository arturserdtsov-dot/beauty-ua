using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class BattleAchievement
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int MasterProfileId { get; set; }

        [ForeignKey("MasterProfileId")]
        public virtual MasterProfile MasterProfile { get; set; } = null!;

        [Required]
        public string Category { get; set; } = string.Empty; 

        [Required]
        public DateTime WeekStart { get; set; }

        [Required]
        public DateTime WeekEnd { get; set; }

        [Required]
        public bool IsWinner { get; set; } 

        public DateTime AwardedAt { get; set; } = DateTime.UtcNow;

 
        public int? WeeklyBattleId { get; set; }
    }
}