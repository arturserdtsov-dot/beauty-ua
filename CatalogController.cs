using BeautyJobSite.Data;
using BeautyJobSite.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BeautyJobSite.Controllers
{
    public class CatalogController : Controller
    {
        private readonly ApplicationDbContext _context;

        public CatalogController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(int? serviceId, string city, string sortOrder)
        {
            var query = _context.MasterServices
                                .Include(ms => ms.Service.Category)
                                .Include(ms => ms.MasterProfile.User)
                                .Include(ms => ms.MasterProfile.BookingsAsMaster) 
                                .AsQueryable();

            if (serviceId.HasValue && serviceId > 0)
            {
                query = query.Where(ms => ms.ServiceId == serviceId);
                ViewBag.SelectedService = serviceId;
            }

            if (!string.IsNullOrEmpty(city))
            {
                query = query.Where(ms => ms.MasterProfile.City != null && ms.MasterProfile.City.ToLower().Contains(city.ToLower()));
                ViewBag.SelectedCity = city;
            }

            ViewBag.CurrentSort = sortOrder;
            switch (sortOrder)
            {
                case "price_desc":
                    query = query.OrderByDescending(ms => ms.Price);
                    break;
                case "rating":
                    query = query.OrderBy(ms => ms.MasterProfile.User.FullName);
                    break;
                case "price_asc":
                default:
                    query = query.OrderBy(ms => ms.Price);
                    break;
            }

            var results = await query.ToListAsync();

            if (sortOrder == "rating")
            {
                var masterIds = results.Select(r => r.MasterProfileId).Distinct().ToList();
                var ratings = await _context.Reviews
                    .Where(r => masterIds.Contains(r.Booking.MasterProfileId))
                    .GroupBy(r => r.Booking.MasterProfileId)
                    .Select(g => new { MasterId = g.Key, Avg = g.Average(r => r.Rating) })
                    .ToDictionaryAsync(k => k.MasterId, v => v.Avg);

                results = results.OrderByDescending(r => ratings.ContainsKey(r.MasterProfileId) ? ratings[r.MasterProfileId] : 0).ToList();
            }
            else if (sortOrder == "reviews")
            {
                var masterIds = results.Select(r => r.MasterProfileId).Distinct().ToList();
                var counts = await _context.Reviews
                   .Where(r => masterIds.Contains(r.Booking.MasterProfileId))
                   .GroupBy(r => r.Booking.MasterProfileId)
                   .Select(g => new { MasterId = g.Key, Count = g.Count() })
                   .ToDictionaryAsync(k => k.MasterId, v => v.Count);

                results = results.OrderByDescending(r => counts.ContainsKey(r.MasterProfileId) ? counts[r.MasterProfileId] : 0).ToList();
            }

            var allServices = await _context.Categories.Include(c => c.Services).OrderBy(c => c.Name).ToListAsync();
            var selectList = new List<SelectListItem> { new SelectListItem { Value = "0", Text = "Будь-яка послуга...", Selected = !serviceId.HasValue || serviceId == 0 } };

            foreach (var category in allServices)
            {
                var group = new SelectListGroup { Name = category.Name };
                foreach (var service in category.Services.OrderBy(s => s.Name))
                {
                    selectList.Add(new SelectListItem { Value = service.Id.ToString(), Text = service.Name, Group = group, Selected = serviceId.HasValue && serviceId == service.Id });
                }
            }
            ViewBag.ServiceList = selectList;

            return View(results);
        }

        public async Task<IActionResult> Details(int id, bool isProfile = false)
        {
            int masterProfileId = 0;

            if (isProfile)
            {
                masterProfileId = id;
            }
            else
            {
                var service = await _context.MasterServices.FindAsync(id);
                if (service != null)
                {
                    masterProfileId = service.MasterProfileId;
                }
                else
                {
                    var profileCheck = await _context.MasterProfiles.FindAsync(id);
                    if (profileCheck != null)
                    {
                        masterProfileId = profileCheck.Id;
                    }
                    else
                    {
                        return NotFound();
                    }
                }
            }

            var masterProfile = await _context.MasterProfiles
                .Include(p => p.User)
                .Include(p => p.OfferedServices)
                    .ThenInclude(os => os.Service)
                        .ThenInclude(s => s.Category)
                .Include(p => p.MasterWorks)
                .Include(p => p.BookingsAsMaster)
                .Include(p => p.Certificates)
                .FirstOrDefaultAsync(p => p.Id == masterProfileId);

            if (masterProfile == null)
            {
                return NotFound();
            }

            var completedBookings = masterProfile.BookingsAsMaster.Count(b => b.Status == "Completed");
            var totalBookings = masterProfile.BookingsAsMaster.Count;
            var reviews = await _context.Reviews
                .Where(r => r.Booking.MasterProfileId == masterProfile.Id)
                .ToListAsync();
            var avgRating = reviews.Any() ? reviews.Average(r => r.Rating) : 0;
            var workCount = masterProfile.MasterWorks.Count;
            var battleParticipations = await _context.WeeklyBattleParticipants
                .CountAsync(p => p.MasterProfileId == masterProfile.Id);
            var serviceCount = masterProfile.OfferedServices.Count;
            var certificateCount = masterProfile.Certificates?.Count() ?? 0;

            ViewBag.MasterStats = new
            {
                TotalBookings = totalBookings,
                CompletedBookings = completedBookings,
                AverageRating = avgRating,
                ReviewCount = reviews.Count,
                WorkCount = workCount,
                BattleParticipations = battleParticipations,
                ServiceCount = serviceCount,
                CertificateCount = certificateCount
            };

            var reviewsList = await _context.Reviews
                .Include(r => r.Booking.Client)
                .Include(r => r.Booking.MasterService.Service)
                .Where(r => r.Booking.MasterProfileId == masterProfile.Id)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
            ViewBag.Reviews = reviewsList;

            var achievements = await _context.BattleAchievements
                .Where(a => a.MasterProfileId == masterProfile.Id)
                .OrderByDescending(a => a.WeekStart)
                .ToListAsync();
            ViewBag.Achievements = achievements;

            return View(masterProfile);
        }
    }
}