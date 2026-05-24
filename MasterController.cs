using BeautyJobSite.Data;
using BeautyJobSite.Models;
using BeautyJobSite.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace BeautyJobSite.Controllers
{
    [Authorize(Roles = "Master")]
    public class MasterController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public MasterController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _userManager = userManager;
            _webHostEnvironment = webHostEnvironment;
        }

        // ============================================
        // 🔹 ГОЛОВНА ПАНЕЛЬ (DASHBOARD)
        // ============================================
        public async Task<IActionResult> Dashboard()
        {
            var userId = _userManager.GetUserId(User);
            var profile = await _context.MasterProfiles
                .Include(p => p.User)
                .Include(p => p.BookingsAsMaster)
                .Include(p => p.MasterWorks)
                .Include(p => p.OfferedServices)
                .Include(p => p.Certificates) // 🔹 Завантажуємо сертифікати
                .FirstOrDefaultAsync(p => p.UserId == userId);

            List<Booking> upcomingBookings = new();
            List<MasterService> offeredServices = new();
            List<MasterWork> masterWorks = new();
            var stats = new
            {
                TotalBookings = 0,
                CompletedBookings = 0,
                AverageRating = 0.0,
                ReviewCount = 0,
                WorkCount = 0,
                BattleParticipations = 0,
                ServiceCount = 0,
                CertificateCount = 0 // 🔹 Додаємо лічильник сертифікатів
            };

            if (profile != null)
            {
                upcomingBookings = await _context.Bookings
                    .Include(b => b.Client)
                    .Include(b => b.MasterService).ThenInclude(ms => ms.Service)
                    .Where(b => b.MasterProfileId == profile.Id
                                && b.AppointmentTime >= DateTime.Now
                                && b.Status != "Cancelled"
                                && b.Status != "Completed")
                    .OrderBy(b => b.AppointmentTime)
                    .Take(5)
                    .ToListAsync();

                offeredServices = await _context.MasterServices
                    .Include(ms => ms.Service)
                    .Where(ms => ms.MasterProfileId == profile.Id)
                    .ToListAsync();

                masterWorks = await _context.MasterWorks
                    .Where(mw => mw.MasterProfileId == profile.Id)
                    .OrderByDescending(mw => mw.CreatedAt)
                    .ToListAsync();

                var completedBookings = profile.BookingsAsMaster.Count(b => b.Status == "Completed");
                var totalBookings = profile.BookingsAsMaster.Count;
                var reviews = await _context.Reviews
                    .Where(r => r.Booking.MasterProfileId == profile.Id)
                    .ToListAsync();
                var avgRating = reviews.Any() ? reviews.Average(r => r.Rating) : 0;
                var battleParticipations = await _context.WeeklyBattleParticipants
                    .CountAsync(p => p.MasterProfileId == profile.Id);
                var certificateCount = profile.Certificates?.Count() ?? 0; // 🔹 Кількість сертифікатів

                stats = new
                {
                    TotalBookings = totalBookings,
                    CompletedBookings = completedBookings,
                    AverageRating = avgRating,
                    ReviewCount = reviews.Count,
                    WorkCount = masterWorks.Count,
                    BattleParticipations = battleParticipations,
                    ServiceCount = offeredServices.Count,
                    CertificateCount = certificateCount
                };
            }

            var viewModel = new MasterDashboardViewModel
            {
                Profile = profile,
                UpcomingBookings = upcomingBookings,
                OfferedServices = offeredServices,
                MasterWorks = masterWorks
            };

            ViewBag.MasterStats = stats;
            return View(viewModel);
        }

        // ============================================
        // 🔹 ПРОФІЛЬ МАЙСТРА (GET/POST)
        // ============================================
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var userId = _userManager.GetUserId(User);
            var masterProfile = await _context.MasterProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (masterProfile == null) masterProfile = new MasterProfile();
            return View(masterProfile);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(MasterProfile model, IFormFile? profileImageFile)
        {
            var userId = _userManager.GetUserId(User);
            var existingProfile = await _context.MasterProfiles.FirstOrDefaultAsync(p => p.UserId == userId);

            string? imagePath = existingProfile?.ProfileImageUrl;

            if (profileImageFile != null && profileImageFile.Length > 0)
            {
                string uniqueFileName = Guid.NewGuid().ToString() + "_" + profileImageFile.FileName;
                string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "profiles");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await profileImageFile.CopyToAsync(fileStream);
                }
                imagePath = "/images/profiles/" + uniqueFileName;
            }

            if (existingProfile == null)
            {
                var newProfile = new MasterProfile
                {
                    UserId = userId,
                    Bio = model.Bio,
                    City = model.City,
                    Address = model.Address,
                    ProfileImageUrl = imagePath
                };
                _context.MasterProfiles.Add(newProfile);
                TempData["SuccessMessage"] = "Профіль створено!";
            }
            else
            {
                existingProfile.Bio = model.Bio;
                existingProfile.City = model.City;
                existingProfile.Address = model.Address;
                if (imagePath != null) existingProfile.ProfileImageUrl = imagePath;
                _context.MasterProfiles.Update(existingProfile);
                TempData["SuccessMessage"] = "Профіль оновлено!";
            }
            await _context.SaveChangesAsync();
            return RedirectToAction("Dashboard");
        }

        // ============================================
        // 🔹 ПОСЛУГИ (GET/POST)
        // ============================================
        [HttpGet]
        public async Task<IActionResult> Services()
        {
            var userId = _userManager.GetUserId(User);
            var profile = await _context.MasterProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null) return RedirectToAction("Dashboard");

            var offeredServices = await _context.MasterServices
                .Include(ms => ms.Service).ThenInclude(s => s.Category)
                .Where(ms => ms.MasterProfileId == profile.Id)
                .OrderBy(ms => ms.Service.Category.Name).ThenBy(ms => ms.Service.Name).ToListAsync();

            var allServices = await _context.Categories.Include(c => c.Services).ToListAsync();
            var selectList = new List<SelectListItem>();
            foreach (var category in allServices.OrderBy(c => c.Name))
            {
                var group = new SelectListGroup { Name = category.Name };
                foreach (var service in category.Services.OrderBy(s => s.Name))
                {
                    selectList.Add(new SelectListItem { Value = service.Id.ToString(), Text = service.Name, Group = group });
                }
            }
            ViewBag.OfferedServices = offeredServices;
            ViewBag.AllServices = selectList;
            return View(new MasterService());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddService(MasterService model)
        {
            var userId = _userManager.GetUserId(User);
            var profile = await _context.MasterProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null) return RedirectToAction("Dashboard");

            model.MasterProfileId = profile.Id;
            bool alreadyExists = await _context.MasterServices.AnyAsync(ms => ms.MasterProfileId == profile.Id && ms.ServiceId == model.ServiceId);

            if (alreadyExists)
                TempData["ErrorMessage"] = "Ця послуга вже є.";
            else if (model.ServiceId == 0 || model.Price <= 0)
                TempData["ErrorMessage"] = "Помилка в даних.";
            else
            {
                _context.MasterServices.Add(model);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Послугу додано!";
            }
            return RedirectToAction("Services");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteService(int masterServiceId)
        {
            var userId = _userManager.GetUserId(User);
            var profile = await _context.MasterProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            var service = await _context.MasterServices.FirstOrDefaultAsync(ms => ms.Id == masterServiceId && ms.MasterProfileId == profile.Id);
            if (service != null)
            {
                _context.MasterServices.Remove(service);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Послугу видалено.";
            }
            return RedirectToAction("Services");
        }

        // ============================================
        // 🔹 КАЛЕНДАР ЗАПИСІВ
        // ============================================
        public async Task<IActionResult> Calendar()
        {
            var userId = _userManager.GetUserId(User);
            var profile = await _context.MasterProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null) return RedirectToAction("Dashboard");

            var allBookings = await _context.Bookings
                .Include(b => b.Client)
                .Include(b => b.MasterService).ThenInclude(ms => ms.Service)
                .Where(b => b.MasterProfileId == profile.Id)
                .OrderByDescending(b => b.AppointmentTime)
                .ToListAsync();
            return View(allBookings);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmBooking(int bookingId)
        {
            var userId = _userManager.GetUserId(User);
            var booking = await _context.Bookings.Include(b => b.MasterProfile).FirstOrDefaultAsync(b => b.Id == bookingId && b.MasterProfile.UserId == userId);
            if (booking != null)
            {
                booking.Status = "Confirmed";
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Запис підтверджено!";
            }
            return RedirectToAction("Calendar");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteBooking(int bookingId)
        {
            var userId = _userManager.GetUserId(User);
            var booking = await _context.Bookings.Include(b => b.MasterProfile).FirstOrDefaultAsync(b => b.Id == bookingId && b.MasterProfile.UserId == userId);
            if (booking != null)
            {
                booking.Status = "Completed";
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Запис завершено!";
            }
            return RedirectToAction("Calendar");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelBooking(int bookingId)
        {
            var userId = _userManager.GetUserId(User);
            var booking = await _context.Bookings.Include(b => b.MasterProfile).FirstOrDefaultAsync(b => b.Id == bookingId && b.MasterProfile.UserId == userId);
            if (booking != null)
            {
                booking.Status = "Cancelled";
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Запис скасовано.";
            }
            return RedirectToAction("Calendar");
        }

        // ============================================
        // 🔹 ВІДГУКИ
        // ============================================
        public async Task<IActionResult> Reviews()
        {
            var userId = _userManager.GetUserId(User);
            var profile = await _context.MasterProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null) return RedirectToAction("Dashboard");

            var reviews = await _context.Reviews
                .Include(r => r.Booking).ThenInclude(b => b.Client)
                .Include(r => r.Booking).ThenInclude(b => b.MasterService).ThenInclude(ms => ms.Service)
                .Where(r => r.Booking.MasterProfileId == profile.Id)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(reviews);
        }

        // ============================================
        // 🔹 ДОСЯГНЕННЯ (Battle Achievements)
        // ============================================
        public async Task<IActionResult> Achievements()
        {
            var userId = _userManager.GetUserId(User);
            var profile = await _context.MasterProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null)
                return RedirectToAction("Dashboard");

            var achievements = await _context.BattleAchievements
                .Where(a => a.MasterProfileId == profile.Id)
                .OrderByDescending(a => a.WeekStart)
                .ToListAsync();

            return View(achievements);
        }

        // ============================================
        // 🔹 ЗАВАНТАЖЕННЯ РОБІТ (Portfolio)
        // ============================================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadWork(IFormFile? workImageFile, string? description, string category)
        {
            var userId = _userManager.GetUserId(User);
            var profile = await _context.MasterProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile == null) return RedirectToAction("Dashboard");

            var validCategories = new[] { "hair", "nails", "face", "makeup", "epilation", "massage" };
            string normalizedCategory = category?.Trim().ToLower() ?? "hair";
            if (!validCategories.Contains(normalizedCategory))
                normalizedCategory = "hair";

            if (workImageFile != null && workImageFile.Length > 0)
            {
                var uniqueFileName = Guid.NewGuid().ToString() + "_" + workImageFile.FileName;
                var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "works");
                if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await workImageFile.CopyToAsync(stream);
                }

                var work = new MasterWork
                {
                    MasterProfileId = profile.Id,
                    ImageUrl = "/images/works/" + uniqueFileName,
                    Description = description?.Trim(),
                    Category = normalizedCategory,
                    CreatedAt = DateTime.UtcNow
                };

                _context.MasterWorks.Add(work);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction("Dashboard");
        }

        // ============================================
        // 🔹🔹🔹 НОВЕ: СЕРТИФІКАТИ 🔹🔹🔹
        // ============================================

        // 🔹 GET: Форма додавання сертифіката
        [HttpGet]
        public async Task<IActionResult> AddCertificate()
        {
            var userId = _userManager.GetUserId(User);
            var masterProfile = await _context.MasterProfiles
                .FirstOrDefaultAsync(m => m.UserId == userId);

            if (masterProfile == null)
                return NotFound("Профіль майстра не знайдено");

            var model = new MasterCertificate { MasterProfileId = masterProfile.Id };
            return View(model);
        }

        // 🔹 POST: Обробка завантаження сертифіката
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddCertificate(MasterCertificate model)
        {
            if (ModelState.IsValid)
            {
                // 🔹 Обробка файлу сертифіката
                if (model.CertificateFile != null && model.CertificateFile.Length > 0)
                {
                    // Перевірка типу файлу
                    var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif", ".pdf" };
                    var fileExtension = Path.GetExtension(model.CertificateFile.FileName).ToLowerInvariant();

                    if (!allowedExtensions.Contains(fileExtension))
                    {
                        ModelState.AddModelError("CertificateFile", "Допустимі формати: JPG, PNG, GIF, PDF");
                        return View(model);
                    }

                    // Унікальне ім'я файлу
                    var fileName = $"{Guid.NewGuid()}{fileExtension}";
                    var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "certificates");

                    // Створити папку, якщо не існує
                    Directory.CreateDirectory(uploadsFolder);

                    var filePath = Path.Combine(uploadsFolder, fileName);

                    // Зберегти файл
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.CertificateFile.CopyToAsync(stream);
                    }

                    // Зберегти шлях у БД (відносно wwwroot)
                    model.ImageUrl = $"/uploads/certificates/{fileName}";
                }
                else
                {
                    ModelState.AddModelError("CertificateFile", "Оберіть файл сертифіката");
                    return View(model);
                }

                // Отримати MasterProfileId, якщо не встановлено
                if (model.MasterProfileId == 0)
                {
                    var userId = _userManager.GetUserId(User);
                    var masterProfile = await _context.MasterProfiles
                        .FirstOrDefaultAsync(m => m.UserId == userId);

                    if (masterProfile != null)
                        model.MasterProfileId = masterProfile.Id;
                }

                model.CreatedAt = DateTime.UtcNow;
                _context.MasterCertificates.Add(model);
                await _context.SaveChangesAsync();

                TempData["Success"] = "✅ Сертифікат успішно додано!";
                return RedirectToAction("Dashboard");
            }

            return View(model);
        }

        // 🔹 POST: Видалення сертифіката
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCertificate(int id)
        {
            var userId = _userManager.GetUserId(User);
            var cert = await _context.MasterCertificates
                .Include(c => c.MasterProfile)
                .FirstOrDefaultAsync(c => c.Id == id && c.MasterProfile.UserId == userId);

            if (cert != null)
            {
                // 🔹 Видалити файл з диска
                if (!string.IsNullOrEmpty(cert.ImageUrl))
                {
                    var filePath = Path.Combine(_webHostEnvironment.WebRootPath, cert.ImageUrl.TrimStart('/'));
                    if (System.IO.File.Exists(filePath))
                    {
                        System.IO.File.Delete(filePath);
                    }
                }

                _context.MasterCertificates.Remove(cert);
                await _context.SaveChangesAsync();
                TempData["Success"] = "🗑️ Сертифікат видалено";
            }

            return RedirectToAction("Dashboard");
        }
    }
}