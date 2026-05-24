using System;
using System.ComponentModel.DataAnnotations.Schema;

namespace BeautyJobSite.Models
{
    public class Booking
    {
        public int Id { get; set; }

        [ForeignKey("Client")]
        public string? ClientId { get; set; } 
        public virtual ApplicationUser? Client { get; set; } 

        [ForeignKey("MasterProfile")]
        public int MasterProfileId { get; set; }
        public virtual MasterProfile? MasterProfile { get; set; } 

        [ForeignKey("MasterService")]
        public int MasterServiceId { get; set; }
        public virtual MasterService? MasterService { get; set; } 
        public DateTime AppointmentTime { get; set; }

        public string? Status { get; set; } 
    }
}


