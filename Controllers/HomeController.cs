using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using GlobalTaskApp.Data;
using System.Linq;
using System.Security.Claims;

namespace GlobalTaskApp.Controllers
{
    public class HomeController : Controller
    {
        private readonly AppDbContext _context;

        public HomeController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index()
        {
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var userTasks = _context.Tasks.Where(t => t.UserId == userId).ToList();

                ViewBag.TotalTasks = userTasks.Count;
                ViewBag.ActiveTasks = userTasks.Count(t => !t.IsCompleted);
                ViewBag.CompletedTasks = userTasks.Count(t => t.IsCompleted);
                ViewBag.HighPriorityTasks = userTasks.Count(t => t.Priority == "High" && !t.IsCompleted);
                
                return View();
            }

            return View();
        }
    }
}