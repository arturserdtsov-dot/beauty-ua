using System.Collections.Generic;
using BeautyJobSite.Models;

namespace BeautyJobSite.Models.ViewModels
{
    public class MasterDashboardViewModel
    {
        public MasterProfile? Profile { get; set; }
        public List<Booking> UpcomingBookings { get; set; } = new();
        public List<MasterService> OfferedServices { get; set; } = new();
        public virtual ICollection<MasterWork> MasterWorks { get; set; } = new HashSet<MasterWork>();
    }
}