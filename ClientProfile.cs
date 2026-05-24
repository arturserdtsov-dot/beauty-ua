using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class ClientProfile
    {
        [Key]
        [ForeignKey("User")]
        public string UserId { get; set; } = string.Empty;
        public virtual ApplicationUser User { get; set; } = null!;
        public string? ProfileImageUrl { get; set; }
    }
}