using BeautyJobSite.Data;
using BeautyJobSite.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace BeautyJobSite.Controllers
{
    [Authorize] // Доступ тільки для авторизованих
    public class ChatController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ChatController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // 1. Список усіх діалогів (контактів)
        public async Task<IActionResult> Index()
        {
            var currentUserId = _userManager.GetUserId(User);

            // Шукаємо всі повідомлення, де користувач є відправником або отримувачем
            var messages = await _context.ChatMessages
                .Include(m => m.Sender)
                .Include(m => m.Receiver)
                .Where(m => m.SenderId == currentUserId || m.ReceiverId == currentUserId)
                .OrderByDescending(m => m.Timestamp)
                .ToListAsync();

            // Вибираємо унікальних співрозмовників
            var contacts = messages
                .Select(m => m.SenderId == currentUserId ? m.Receiver : m.Sender)
                .GroupBy(u => u.Id)
                .Select(g => g.First())
                .ToList();

            return View(contacts);
        }

        // 2. Кімната чату з конкретним користувачем
        public async Task<IActionResult> Dialog(string id)
        {
            var currentUserId = _userManager.GetUserId(User);
            var otherUser = await _userManager.FindByIdAsync(id);

            // Якщо користувача не знайдено, або намагаємось відкрити чат із самим собою
            if (otherUser == null || currentUserId == id) return NotFound();

            // Отримуємо історію повідомлень між цими двома користувачами
            var messages = await _context.ChatMessages
                .Where(m => (m.SenderId == currentUserId && m.ReceiverId == id) ||
                            (m.SenderId == id && m.ReceiverId == currentUserId))
                .OrderBy(m => m.Timestamp) // Сортуємо від найстаріших до найновіших
                .ToListAsync();

            // Передаємо необхідні дані у View
            ViewBag.OtherUser = otherUser;
            ViewBag.CurrentUserId = currentUserId;

            return View(messages);
        }
    }
}