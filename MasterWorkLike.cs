using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class MasterWorkLike
    {
        public int Id { get; set; }

        public string UserId { get; set; } 
        public int MasterWorkId { get; set; } 

        public DateTime LikedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; }

        [ForeignKey("MasterWorkId")]
        public virtual MasterWork MasterWork { get; set; }
    }
}