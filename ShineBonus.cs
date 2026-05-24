using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class ShineBonus
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        [Required]
        public string Category { get; set; } 

        public int Points { get; set; } 

        public DateTime? LastSpin { get; set; }

        public bool JackpotUsed { get; set; }
    }
}