using Microsoft.AspNetCore.Identity;

namespace BeautyJobSite.Models
{
    public enum UserRole
    {
        Client,   
        Master    
    }

    public class ApplicationUser : IdentityUser
    {
        public string FullName { get; set; }
        public UserRole Role { get; set; }
        public virtual MasterProfile MasterProfile { get; set; }
        public virtual ICollection<Booking> BookingsAsClient { get; set; }
    }
}
