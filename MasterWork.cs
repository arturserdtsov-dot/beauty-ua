using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class MasterWork
    {
        public int Id { get; set; }

        [ForeignKey("MasterProfile")]
        public int MasterProfileId { get; set; }
        public virtual MasterProfile MasterProfile { get; set; }

        public string ImageUrl { get; set; } = string.Empty;
        public string? Description { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public string Category { get; set; } = "hair";

        public virtual ICollection<MasterWorkLike> Likes { get; set; } = new HashSet<MasterWorkLike>();
    }
}