using BeautyJobSite.Data;
using BeautyJobSite.Models;
using BeautyJobSite.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;

namespace BeautyJobSite.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;

        public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var viewModel = new StatisticsViewModel();

            try
            {
                if (!_context.MasterServices.Any())
                {
                    return View(viewModel);
                }

                var popularServiceGroup = await _context.Bookings
                    .GroupBy(b => b.MasterServiceId)
                    .Select(g => new { ServiceId = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .FirstOrDefaultAsync();

                if (popularServiceGroup != null)
                {
                    var popularService = await _context.MasterServices
                        .Include(ms => ms.MasterProfile.User)
                        .Include(ms => ms.Service)
                        .FirstOrDefaultAsync(ms => ms.Id == popularServiceGroup.ServiceId);

                    if (popularService != null)
                    {
                        viewModel.CheapestMaster = popularService.MasterProfile;
                        viewModel.LowestPrice = popularService.Price;
                        viewModel.CheapestServiceName = popularService.Service.Name;
                    }
                }
                else
                {
                    var cheapestService = await _context.MasterServices
                        .Include(ms => ms.MasterProfile.User)
                        .Include(ms => ms.Service)
                        .OrderBy(ms => ms.Price)
                        .FirstOrDefaultAsync();

                    if (cheapestService != null)
                    {
                        viewModel.CheapestMaster = cheapestService.MasterProfile;
                        viewModel.LowestPrice = cheapestService.Price;
                        viewModel.CheapestServiceName = cheapestService.Service.Name;
                    }
                }

                var mostBookings = await _context.Bookings
                    .Where(b => b.Status == "Completed")
                    .GroupBy(b => b.MasterProfileId)
                    .Select(g => new { MasterProfileId = g.Key, Count = g.Count() })
                    .OrderByDescending(x => x.Count)
                    .FirstOrDefaultAsync();

                if (mostBookings != null)
                {
                    viewModel.MostPopularMaster = await _context.MasterProfiles
                        .Include(mp => mp.User)
                        .FirstOrDefaultAsync(mp => mp.Id == mostBookings.MasterProfileId);
                    viewModel.ReviewCount = mostBookings.Count;
                }

                var bestRated = await _context.Reviews
                    .GroupBy(r => r.Booking.MasterProfileId)
                    .Select(g => new { MasterProfileId = g.Key, AvgRating = g.Average(r => r.Rating), Count = g.Count() })
                    .Where(x => x.Count >= 1)
                    .OrderByDescending(x => x.AvgRating)
                    .ThenByDescending(x => x.Count)
                    .FirstOrDefaultAsync();

                if (bestRated != null)
                {
                    viewModel.BestRatedMaster = await _context.MasterProfiles
                        .Include(mp => mp.User)
                        .FirstOrDefaultAsync(mp => mp.Id == bestRated.MasterProfileId);
                    viewModel.AverageRating = bestRated.AvgRating;
                }

                viewModel.TotalBookings2025 = await _context.Bookings
                    .CountAsync(b => b.AppointmentTime.Year == DateTime.Now.Year);

                var today = DateTime.UtcNow.Date;
                var startOfCurrentWeek = GetStartOfWeek(today);
                var startOfPreviousWeek = startOfCurrentWeek.AddDays(-7);

                var existingCurrentBattles = await _context.WeeklyBattles
                    .Where(b => b.WeekStart == startOfCurrentWeek)
                    .ToDictionaryAsync(b => b.Category, b => b);

                var requiredCategories = new[] { "hair", "nails", "face", "makeup", "epilation", "massage" };
                bool anyCreated = false;
                foreach (var category in requiredCategories)
                {
                    if (!existingCurrentBattles.ContainsKey(category))
                    {
                        var newBattle = new WeeklyBattle
                        {
                            Category = category,
                            WeekStart = startOfCurrentWeek,
                            WeekEnd = startOfCurrentWeek.AddDays(7)
                        };
                        _context.WeeklyBattles.Add(newBattle);
                        anyCreated = true;
                    }
                }
                if (anyCreated)
                {
                    await _context.SaveChangesAsync();
                }

                bool resultsAlreadyPublished = await _context.BattleAchievements
                    .AnyAsync(a => a.WeekStart == startOfPreviousWeek);

                if (!resultsAlreadyPublished && today.DayOfWeek == DayOfWeek.Monday)
                {
                    foreach (var category in requiredCategories)
                    {
                        var battle = await _context.WeeklyBattles
                            .Include(b => b.Participants)
                            .FirstOrDefaultAsync(b => b.Category == category && b.WeekStart == startOfPreviousWeek);

                        if (battle != null)
                        {
                            var participants = battle.Participants.ToList();
                            var winner = participants.OrderByDescending(p => p.Likes).FirstOrDefault();

                            foreach (var participant in participants)
                            {
                                var achievement = new BattleAchievement
                                {
                                    MasterProfileId = participant.MasterProfileId,
                                    Category = battle.Category,
                                    WeekStart = battle.WeekStart,
                                    WeekEnd = battle.WeekEnd,
                                    IsWinner = participant.Id == winner?.Id,
                                    WeeklyBattleId = battle.Id
                                };
                                _context.BattleAchievements.Add(achievement);
                            }
                        }
                    }
                    await _context.SaveChangesAsync();
                }

                viewModel.ActiveBattles = await _context.WeeklyBattles
                    .Include(b => b.Participants)
                        .ThenInclude(p => p.Work)
                            .ThenInclude(w => w.MasterProfile.User)
                    .Where(b => b.WeekStart == startOfCurrentWeek)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
            }

            return View(viewModel);
        }

        private static DateTime GetStartOfWeek(DateTime utcNow)
        {
            var date = utcNow.Date;
            var diff = (int)date.DayOfWeek - (int)DayOfWeek.Monday;
            if (diff < 0) diff += 7;
            return date.AddDays(-diff).ToUniversalTime();
        }
    }
}