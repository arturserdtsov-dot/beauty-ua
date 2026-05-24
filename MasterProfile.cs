using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class MasterProfile
    {
        [Key]
        public int Id { get; set; }

        public string UserId { get; set; }

        [ForeignKey("UserId")]
        public virtual ApplicationUser? User { get; set; }

        public string? Bio { get; set; } 
        public string? City { get; set; } 
        public string? Address { get; set; } 
        public string? ProfileImageUrl { get; set; }

        public virtual ICollection<MasterCertificate> Certificates { get; set; } = new HashSet<MasterCertificate>();
        public virtual ICollection<MasterService> OfferedServices { get; set; } = new HashSet<MasterService>();
        public virtual ICollection<Booking> BookingsAsMaster { get; set; } = new HashSet<Booking>();
        public virtual ICollection<MasterWork> MasterWorks { get; set; } = new HashSet<MasterWork>();
    }
}

