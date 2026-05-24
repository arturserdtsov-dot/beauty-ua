using System.ComponentModel.DataAnnotations;

namespace BeautyJobSite.Models
{
    public class EditProfileModel
    {
        [Required(ErrorMessage = "Повне ім'я обов'язкове")]
        [Display(Name = "Повне ім'я")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email обов'язковий")]
        [EmailAddress(ErrorMessage = "Невірний формат email")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Невірний формат телефону")]
        [Display(Name = "Телефон")]
        public string? PhoneNumber { get; set; }
    }
}