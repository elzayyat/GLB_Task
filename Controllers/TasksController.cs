using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using GlobalTaskApp.Data;
using GlobalTaskApp.Models;
using System.Linq;
using System;
using System.Security.Claims;

namespace GlobalTaskApp.Controllers
{
    [Authorize]
    public class TasksController : Controller
    {
        private readonly AppDbContext _context;

        public TasksController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(int page = 1, int pageSize = 5, string sortBy = "date_desc", string statusFilter = "", string categoryFilter = "", string searchQuery = "")
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var query = _context.Tasks.Where(t => t.UserId == userId);
            var originalSearchQuery = searchQuery;

            // Statistics
            ViewBag.TotalTasks = query.Count();
            ViewBag.ActiveTasks = query.Count(t => !t.IsCompleted);
            ViewBag.CompletedTasks = query.Count(t => t.IsCompleted);

            // Filtering by Status
            if (statusFilter == "active")
            {
                query = query.Where(t => !t.IsCompleted);
            }
            else if (statusFilter == "completed")
            {
                query = query.Where(t => t.IsCompleted);
            }

            // Filtering by Category
            if (!string.IsNullOrWhiteSpace(categoryFilter))
            {
                query = query.Where(t => t.Category == categoryFilter);
            }

            // Search by Title, Description, or Tags
            if (!string.IsNullOrWhiteSpace(searchQuery))
            {
                searchQuery = searchQuery.ToLower();
                query = query.Where(t => t.Title.ToLower().Contains(searchQuery) || 
                                        (t.Description != null && t.Description.ToLower().Contains(searchQuery)) ||
                                        (t.Tags != null && t.Tags.ToLower().Contains(searchQuery)));
            }

            // Sorting
            query = sortBy switch
            {
                "date_asc" => query.OrderBy(t => t.CreatedAt),
                "priority" => query.OrderByDescending(t => t.Priority == "High" ? 3 : t.Priority == "Medium" ? 2 : 1),
                "due_date" => query.OrderBy(t => t.DueDate),
                "progress_desc" => query.OrderByDescending(t => t.Progress),
                "progress_asc" => query.OrderBy(t => t.Progress),
                _ => query.OrderByDescending(t => t.CreatedAt), // date_desc default
            };

            // Pagination
            var totalTasks = query.Count();
            var totalPages = (int)Math.Ceiling(totalTasks / (double)pageSize);
            
            var tasks = query.Skip((page - 1) * pageSize).Take(pageSize).ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.PageSize = pageSize;
            ViewBag.SearchQuery = originalSearchQuery;
            ViewBag.CategoryFilter = categoryFilter;

            return View(tasks);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Create(TaskItem task)
        {
            if (ModelState.IsValid)
            {
                // Manual fix for DueDate to bypass culture-specific binding issues from HTML5 date input
                var dateString = Request.Form["DueDate"].ToString();
                if (!string.IsNullOrWhiteSpace(dateString) && DateTime.TryParse(dateString, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var parsedDate))
                {
                    task.DueDate = DateTime.SpecifyKind(parsedDate, DateTimeKind.Utc);
                }

                task.UserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                task.CreatedAt = DateTime.UtcNow;
                _context.Tasks.Add(task);
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(task);
        }

        [HttpGet]
        public IActionResult Edit(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var task = _context.Tasks.FirstOrDefault(t => t.Id == id && t.UserId == userId);
            
            if (task == null) return NotFound();
            
            return View(task);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(int id, TaskItem updatedTask)
        {
            if (id != updatedTask.Id) return BadRequest();

            if (ModelState.IsValid)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var task = _context.Tasks.FirstOrDefault(t => t.Id == id && t.UserId == userId);
                
                if (task == null) return NotFound();

                task.Title = updatedTask.Title;
                task.Description = updatedTask.Description;
                task.Priority = updatedTask.Priority;
                task.Category = updatedTask.Category;
                task.Progress = updatedTask.Progress;
                task.Tags = updatedTask.Tags;
                
                // Manual fix for DueDate
                var dateString = Request.Form["DueDate"].ToString();
                if (!string.IsNullOrWhiteSpace(dateString) && DateTime.TryParse(dateString, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.RoundtripKind, out var parsedDate))
                {
                    task.DueDate = DateTime.SpecifyKind(parsedDate, DateTimeKind.Utc);
                }
                else if (string.IsNullOrWhiteSpace(dateString))
                {
                    task.DueDate = null;
                }
                
                _context.SaveChanges();
                return RedirectToAction("Index");
            }
            return View(updatedTask);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Toggle(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var task = _context.Tasks.FirstOrDefault(t => t.Id == id && t.UserId == userId);
            
            if (task != null)
            {
                task.IsCompleted = !task.IsCompleted;
                _context.SaveChanges();
            }
            
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Delete(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var task = _context.Tasks.FirstOrDefault(t => t.Id == id && t.UserId == userId);
            
            if (task != null)
            {
                _context.Tasks.Remove(task);
                _context.SaveChanges();
            }
            
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clone(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var task = _context.Tasks.FirstOrDefault(t => t.Id == id && t.UserId == userId);
            
            if (task != null)
            {
                var clonedTask = new TaskItem
                {
                    Title = task.Title + " (Copy)",
                    Description = task.Description,
                    Priority = task.Priority,
                    Category = task.Category,
                    DueDate = task.DueDate,
                    Progress = task.Progress,
                    Tags = task.Tags,
                    UserId = task.UserId,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Tasks.Add(clonedTask);
                _context.SaveChanges();
            }
            
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult ClearCompleted()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var completedTasks = _context.Tasks.Where(t => t.UserId == userId && t.IsCompleted).ToList();
            
            if (completedTasks.Any())
            {
                _context.Tasks.RemoveRange(completedTasks);
                _context.SaveChanges();
            }
            
            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult ExportCSV()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var tasks = _context.Tasks.Where(t => t.UserId == userId).OrderByDescending(t => t.CreatedAt).ToList();

            var builder = new System.Text.StringBuilder();
            builder.AppendLine("Title,Description,Category,Priority,DueDate,Status,CreatedAt");

            foreach (var t in tasks)
            {
                var title = t.Title?.Replace(",", " ") ?? "";
                var desc = t.Description?.Replace(",", " ") ?? "";
                var due = t.DueDate.HasValue ? t.DueDate.Value.ToString("yyyy-MM-dd") : "None";
                var status = t.IsCompleted ? "Completed" : "Active";
                var created = t.CreatedAt.ToString("yyyy-MM-dd HH:mm");
                
                builder.AppendLine($"{title},{desc},{t.Category},{t.Priority},{due},{status},{created}");
            }

            return File(System.Text.Encoding.UTF8.GetBytes(builder.ToString()), "text/csv", "MyTasks.csv");
        }
    }
}
