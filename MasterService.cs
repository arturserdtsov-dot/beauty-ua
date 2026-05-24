using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class MasterService
    {
        public int Id { get; set; }

        [ForeignKey("MasterProfile")]
        public int MasterProfileId { get; set; }
        public virtual MasterProfile MasterProfile { get; set; }

        [ForeignKey("Service")]
        public int ServiceId { get; set; }
        public virtual Service Service { get; set; }

        public decimal Price { get; set; }
        public int DurationMinutes { get; set; } 
    }
}
