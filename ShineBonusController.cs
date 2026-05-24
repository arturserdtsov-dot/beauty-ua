using BeautyJobSite.Data;
using BeautyJobSite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BeautyJobSite.Controllers
{
    [Authorize(Roles = "Client")]
    public class ShineBonusController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser>
    _userManager;

        private static readonly string[] Categories = { "hair", "nails", "face", "makeup", "epilation", "massage" };
        private static readonly Dictionary<string, string>
            CategoryNames = new()
            {
                ["hair"] = "БлискБонуси 💇‍♀️",
                ["nails"] = "ЛакБонуси 💅",
                ["face"] = "СяйвоБонуси ✨",
                ["makeup"] = "ГламБонуси 💄",
                ["epilation"] = "ГладкоБонуси 🌿",
                ["massage"] = "РелаксБонуси 🧘‍♀️"
            };

        public ShineBonusController(ApplicationDbContext context, UserManager<ApplicationUser>
            userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult>
            Index()
        {
            var userId = _userManager.GetUserId(User);
            var bonuses = await _context.ShineBonuses
            .Where(b => b.UserId == userId)
            .ToDictionaryAsync(b => b.Category, b => b);

            var all = Categories.ToDictionary(cat => cat, cat =>
            bonuses.TryGetValue(cat, out var b) ? b : new ShineBonus { Category = cat, Points = 0 });

            ViewBag.CategoryNames = CategoryNames;
            ViewBag.CanSpin = !bonuses.Values.Any(b => b.LastSpin.HasValue && b.LastSpin.Value.Date == DateTime.Today);
            ViewBag.JackpotUsed = bonuses.Values.Any(b => b.JackpotUsed);

            return View(all);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult>
            Spin()
        {
            var userId = _userManager.GetUserId(User);
            if (await _context.ShineBonuses.AnyAsync(b => b.UserId == userId && b.LastSpin.HasValue && b.LastSpin.Value.Date == DateTime.Today))
            {
                TempData["ErrorMessage"] = "Ви вже крутили сьогодні!";
                return RedirectToAction("Index");
            }

            var rand = new Random();
            var roll = rand.Next(1, 101); 

            string message;
            string? category = null;
            int points = 0;
            bool jackpot = false;

            if (roll == 100) 
            {
                jackpot = true;
                message = "🎉 ДЖЕКПОТ! Безкоштовна процедура!";
            }
            else if (roll >= 80) 
            {
                message = "Нічого не випало... Завтра пощастить!";
            }
            else 
            {
                category = Categories[rand.Next(Categories.Length)];
                points = rand.Next(1, 11); // 1–10
                message = $"+{points} {CategoryNames[category]}!";
            }

            if (jackpot)
            {
                var any = await _context.ShineBonuses.FirstOrDefaultAsync(b => b.UserId == userId);
                if (any == null)
                {
                    any = new ShineBonus { UserId = userId, Category = "hair", Points = 0 };
                    _context.ShineBonuses.Add(any);
                }
                any.JackpotUsed = true;
                any.LastSpin = DateTime.Today;
            }
            else if (points > 0 && category != null)
            {
                var bonus = await _context.ShineBonuses.FirstOrDefaultAsync(b => b.UserId == userId && b.Category == category);
                if (bonus == null)
                {
                    _context.ShineBonuses.Add(new ShineBonus { UserId = userId, Category = category, Points = points, LastSpin = DateTime.Today });
                }
                else
                {
                    bonus.Points += points;
                    bonus.LastSpin = DateTime.Today;
                }
            }
            else
            {
                var any = await _context.ShineBonuses.FirstOrDefaultAsync(b => b.UserId == userId);
                if (any == null)
                {
                    _context.ShineBonuses.Add(new ShineBonus { UserId = userId, Category = "hair", Points = 0, LastSpin = DateTime.Today });
                }
                else
                {
                    any.LastSpin = DateTime.Today;
                }
            }

            await _context.SaveChangesAsync();
            TempData["SpinResult"] = message;
            return RedirectToAction("Index");
        }
    }
}
