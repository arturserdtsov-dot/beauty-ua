using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Http;

namespace BeautyJobSite.Models
{
    public class MasterCertificate
    {
        [Key]
        public int Id { get; set; }

        public int MasterProfileId { get; set; }
        [ForeignKey("MasterProfileId")]
        public virtual MasterProfile? MasterProfile { get; set; }

        [Required(ErrorMessage = "Введіть назву сертифіката")]
        [Display(Name = "Назва сертифіката")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Опис")]
        public string? Description { get; set; }

        [Display(Name = "Видавник / Організація")]
        public string? Issuer { get; set; }

        [Display(Name = "Дата отримання")]
        public DateTime? IssueDate { get; set; }

        [Display(Name = "Зображення сертифіката")]
        public string? ImageUrl { get; set; }

        // 🔹 Поле для завантаження файлу (НЕ зберігається в БД)
        [NotMapped]
        [Display(Name = "Завантажити файл")]
        public IFormFile? CertificateFile { get; set; }

        [Display(Name = "Порядок відображення")]
        public int DisplayOrder { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}