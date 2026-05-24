using BeautyJobSite.Data;
using BeautyJobSite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace BeautyJobSite.Controllers
{
    [Authorize(Roles = "Client,Master")]
    public class ClientController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ClientController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        public async Task<IActionResult> MyProfile()
        {
            var userId = _userManager.GetUserId(User);

            var user = await _context.Users
                .Where(u => u.Id == userId)
                .Select(u => new
                {
                    u.Id,
                    u.FullName,
                    u.Email,
                    u.PhoneNumber,
                    u.Role
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound("Користувача не знайдено.");
            }

            var totalBookings = await _context.Bookings.CountAsync(b => b.ClientId == userId);
            var completedBookings = await _context.Bookings.CountAsync(b => b.ClientId == userId && b.Status == "Completed");

            ViewBag.TotalBookings = totalBookings;
            ViewBag.CompletedBookings = completedBookings;

            return View(user);
        }

        public async Task<IActionResult> EditProfile()
        {
            var userId = _userManager.GetUserId(User);
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            var model = new EditProfileModel
            {
                FullName = user.FullName,
                Email = user.Email,
                PhoneNumber = user.PhoneNumber
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(EditProfileModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var userId = _userManager.GetUserId(User);
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            user.FullName = model.FullName;
            user.Email = model.Email;
            user.PhoneNumber = model.PhoneNumber;

            if (user.Email != model.Email)
            {
                user.NormalizedEmail = model.Email.ToUpper();
            }

            var result = await _userManager.UpdateAsync(user);
            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Профіль успішно оновлено!";
                return RedirectToAction("MyProfile");
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        public async Task<IActionResult> MyBookings()
        {
            var userId = _userManager.GetUserId(User);

            var myBookings = await _context.Bookings
                .Include(b => b.MasterService.Service) 
                .Include(b => b.MasterProfile.User) 
                .Where(b => b.ClientId == userId)
                .OrderByDescending(b => b.AppointmentTime) 
                .ToListAsync();

            return View(myBookings);
        }


        [HttpGet]
        public async Task<IActionResult> LeaveReview(int bookingId)
        {
            var userId = _userManager.GetUserId(User);

            var booking = await _context.Bookings
                .Include(b => b.MasterService.Service)
                .Include(b => b.MasterProfile.User)
                .FirstOrDefaultAsync(b => b.Id == bookingId && b.ClientId == userId && b.Status == "Completed");

            if (booking == null)
            {
                return NotFound("Запис не знайдено або він ще не завершений.");
            }

            var existingReview = await _context.Reviews.FirstOrDefaultAsync(r => r.BookingId == bookingId);

            if (existingReview != null)
            {

                return View(existingReview);
            }

            var review = new Review
            {
                BookingId = bookingId,
                Booking = booking
            };

            return View(review);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LeaveReview(Review model)
        {
            if (model.Rating < 1 || model.Rating > 5)
            {
                ModelState.AddModelError("Rating", "Оцінка має бути від 1 до 5.");
            }

            if (ModelState.IsValid)
            {
                model.CreatedAt = DateTime.Now;

                _context.Reviews.Add(model);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Дякуємо за ваш відгук!";
                return RedirectToAction("MyBookings");
            }

            var booking = await _context.Bookings
                .Include(b => b.MasterService.Service)
                .Include(b => b.MasterProfile.User)
                .FirstOrDefaultAsync(b => b.Id == model.BookingId);

            model.Booking = booking;

            return View(model);
        }
    }
}