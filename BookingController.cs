using BeautyJobSite.Data;
using BeautyJobSite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;

namespace BeautyJobSite.Controllers
{
    [Authorize(Roles = "Client,Master")]
    public class BookingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public BookingController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int masterServiceId)
        {
            var serviceToBook = await _context.MasterServices
                .Include(ms => ms.Service)
                .Include(ms => ms.MasterProfile.User)
                .FirstOrDefaultAsync(ms => ms.Id == masterServiceId);

            if (serviceToBook == null)
            {
                return NotFound();
            }

            var booking = new Booking
            {
                MasterServiceId = serviceToBook.Id,
                MasterProfileId = serviceToBook.MasterProfileId,
                MasterService = serviceToBook
            };

            return View(booking);
        }

        [HttpGet]
        public async Task<IActionResult> GetTimeSlots(int masterId, int serviceId, DateTime date)
        {
            var service = await _context.MasterServices.FindAsync(serviceId);
            if (service == null) return BadRequest("Послугу не знайдено");

            int duration = service.DurationMinutes;

            TimeSpan workStart = new TimeSpan(9, 0, 0);
            TimeSpan workEnd = new TimeSpan(19, 0, 0);

            var existingBookings = await _context.Bookings
                .Include(b => b.MasterService)
                .Where(b => b.MasterProfileId == masterId &&
                            b.AppointmentTime.Date == date.Date &&
                            b.Status != "Cancelled")
                .ToListAsync();

            var availableSlots = new List<string>();
            TimeSpan currentSlot = workStart;

            while (currentSlot.Add(TimeSpan.FromMinutes(duration)) <= workEnd)
            {
                DateTime slotStart = date.Date.Add(currentSlot);
                DateTime slotEnd = slotStart.AddMinutes(duration);

                bool isOccupied = existingBookings.Any(b =>
                {
                    DateTime bookingStart = b.AppointmentTime;
                    int bookingDuration = b.MasterService?.DurationMinutes ?? 60;
                    DateTime bookingEnd = bookingStart.AddMinutes(bookingDuration);

                    return slotStart < bookingEnd && slotEnd > bookingStart;
                });

                bool isPast = (date.Date == DateTime.Today && currentSlot < DateTime.Now.TimeOfDay);

                if (!isOccupied && !isPast)
                {
                    availableSlots.Add(currentSlot.ToString(@"hh\:mm"));
                }

                currentSlot = currentSlot.Add(TimeSpan.FromMinutes(30));
            }

            return Json(availableSlots);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Booking model)
        {
            var userId = _userManager.GetUserId(User);
            model.ClientId = userId;
            model.Status = "Pending";

            var myMasterProfile = await _context.MasterProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (myMasterProfile != null && myMasterProfile.Id == model.MasterProfileId)
            {
                ModelState.AddModelError("", "Ви не можете записатися самі до себе.");
            }

            if (model.AppointmentTime < DateTime.Now)
            {
                ModelState.AddModelError("AppointmentTime", "Цей час вже минув.");
            }

            if (ModelState.IsValid)
            {
                var service = await _context.MasterServices.FindAsync(model.MasterServiceId);
                var endTime = model.AppointmentTime.AddMinutes(service.DurationMinutes);

                bool isConflict = await _context.Bookings.AnyAsync(b =>
                    b.MasterProfileId == model.MasterProfileId &&
                    b.Status != "Cancelled" &&
                    model.AppointmentTime < b.AppointmentTime.AddMinutes(b.MasterService.DurationMinutes) &&
                    endTime > b.AppointmentTime
                );

                if (isConflict)
                {
                    ModelState.AddModelError("", "На жаль, цей час щойно зайняли. Оберіть інший.");
                }
                else
                {
                    try
                    {
                        var newBooking = new Booking
                        {
                            ClientId = model.ClientId,
                            MasterServiceId = model.MasterServiceId,
                            MasterProfileId = model.MasterProfileId,
                            AppointmentTime = model.AppointmentTime,
                            Status = model.Status
                        };

                        _context.Bookings.Add(newBooking);
                        await _context.SaveChangesAsync();

                        return RedirectToAction("Success");
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", "Помилка: " + ex.Message);
                    }
                }
            }

            var serviceToBook = await _context.MasterServices
                .Include(ms => ms.Service)
                .Include(ms => ms.MasterProfile.User)
                .FirstOrDefaultAsync(ms => ms.Id == model.MasterServiceId);

            model.MasterService = serviceToBook;

            return View(model);
        }

        public IActionResult Success()
        {
            return View();
        }
    }
}