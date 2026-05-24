using BeautyJobSite.Data;
using BeautyJobSite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BeautyJobSite.Controllers
{
    public class BattleController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly string[] _categories = { "hair", "nails", "face", "makeup", "epilation", "massage" };

        public BattleController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var startOfWeek = GetStartOfWeek(DateTime.UtcNow);
            var battles = await _context.WeeklyBattles
                .Include(b => b.Participants)
                    .ThenInclude(p => p.Work.MasterProfile.User)
                .Where(b => b.WeekStart == startOfWeek && b.Participants.Count > 0)
                .ToListAsync();

            return View(battles);
        }

        public async Task<IActionResult> Details(string category)
        {
            if (string.IsNullOrEmpty(category) || !_categories.Contains(category))
                return NotFound();

            var startOfWeek = GetStartOfWeek(DateTime.UtcNow);
            var battle = await _context.WeeklyBattles
                .Include(b => b.Participants)
                    .ThenInclude(p => p.Work)
                        .ThenInclude(w => w.MasterProfile.User)
                .FirstOrDefaultAsync(b => b.Category == category && b.WeekStart == startOfWeek);

            if (battle == null)
            {
                battle = new WeeklyBattle
                {
                    Category = category,
                    WeekStart = startOfWeek,
                    WeekEnd = startOfWeek.AddDays(7)
                };
                _context.WeeklyBattles.Add(battle);
                await _context.SaveChangesAsync();
            }

            var userWorksList = new System.Collections.Generic.List<MasterWork>();

            if (User.Identity.IsAuthenticated && User.IsInRole("Master"))
            {
                var user = await _userManager.GetUserAsync(User);
                if (user != null)
                {
                    userWorksList = await _context.MasterWorks
                        .Where(w => w.MasterProfile != null
                                    && w.MasterProfile.UserId == user.Id
                                    && w.Category == category)
                        .Include(w => w.MasterProfile)
                            .ThenInclude(mp => mp.User) 
                        .ToListAsync();
                }
            }

            ViewBag.UserWorks = userWorksList; 

            return View(battle);
        }

        [Authorize(Roles = "Master")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Join(int workId, string category)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Forbid();

            var work = await _context.MasterWorks
                .Include(w => w.MasterProfile)
                .FirstOrDefaultAsync(w => w.Id == workId && w.MasterProfile != null && w.MasterProfile.UserId == user.Id);

            if (work == null || !_categories.Contains(category))
                return NotFound();

            if (work.Category != category)
                return BadRequest("Ця робота не належить до обраної категорії.");

            var startOfWeek = GetStartOfWeek(DateTime.UtcNow);
            var battle = await _context.WeeklyBattles
                .FirstOrDefaultAsync(b => b.Category == category && b.WeekStart == startOfWeek);

            if (battle == null || battle.IsFinished || battle.Participants.Count >= 10)
                return BadRequest("Батл недоступний.");

            var alreadyJoined = await _context.WeeklyBattleParticipants
                .AnyAsync(p => p.WeeklyBattleId == battle.Id && p.MasterProfileId == work.MasterProfile.Id);

            if (alreadyJoined)
                return BadRequest("Ви вже брали участь у цьому батлі.");

            _context.WeeklyBattleParticipants.Add(new WeeklyBattleParticipant
            {
                WeeklyBattleId = battle.Id,
                MasterWorkId = workId,
                MasterProfileId = work.MasterProfile.Id
            });

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Вашу роботу додано до батлу!";
            return RedirectToAction("Details", new { category = category }); 
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Like(int participantId)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Forbid();

            var participant = await _context.WeeklyBattleParticipants
                .Include(p => p.Work.MasterProfile)
                .FirstOrDefaultAsync(p => p.Id == participantId);

            if (participant == null || participant.Battle.IsFinished)
                return NotFound();

            if (participant.Work?.MasterProfile?.UserId == user.Id)
                return BadRequest("Ви не можете голосувати за себе.");

            if (await _context.BattleLikes.AnyAsync(l => l.UserId == user.Id && l.ParticipantId == participantId))
                return BadRequest("Ви вже голосували.");

            _context.BattleLikes.Add(new BattleLike { UserId = user.Id, ParticipantId = participantId });
            participant.Likes++;
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Ваш голос зараховано!";
            return RedirectToAction("Details", new { category = participant.Battle.Category });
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