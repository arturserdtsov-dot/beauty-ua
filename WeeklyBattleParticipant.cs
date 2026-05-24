using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class WeeklyBattleParticipant
    {
        [Key]
        public int Id { get; set; }

        [Required] public int WeeklyBattleId { get; set; }
        [Required] public int MasterWorkId { get; set; }
        [Required] public int MasterProfileId { get; set; }
        public int Likes { get; set; } = 0;

        [ForeignKey("WeeklyBattleId")] public virtual WeeklyBattle Battle { get; set; } = null!;
        [ForeignKey("MasterWorkId")] public virtual MasterWork Work { get; set; } = null!;
        [ForeignKey("MasterProfileId")] public virtual MasterProfile MasterProfile { get; set; } = null!;
    }
}