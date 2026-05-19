using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Claims;
using GlobalTaskApp.Data;
using GlobalTaskApp.Models;

namespace GlobalTaskApp.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Requires valid JWT
    public class TasksApiController : ControllerBase
    {
        private readonly AppDbContext _context;

        public TasksApiController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/TasksApi
        [HttpGet]
        public async Task<IActionResult> GetTasks(
            [FromQuery] string? search,
            [FromQuery] string? sortBy,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            // Security: Extract user ID from JWT claims to restrict data per user
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            var query = _context.Tasks.AsQueryable();
            
            // Limit tasks to current user
            if (!string.IsNullOrEmpty(userId))
            {
                query = query.Where(t => t.UserId == userId);
            }

            // Filtering
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(t => t.Title.Contains(search));
            }

            // Sorting
            query = sortBy?.ToLower() switch
            {
                "title_desc" => query.OrderByDescending(t => t.Title),
                "title" => query.OrderBy(t => t.Title),
                "date_asc" => query.OrderBy(t => t.CreatedAt),
                _ => query.OrderByDescending(t => t.CreatedAt), // Default: Newest first
            };

            // Database Optimizations: Pagination
            var totalItems = await query.CountAsync();
            var tasks = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return Ok(new
            {
                TotalItems = totalItems,
                Page = page,
                PageSize = pageSize,
                TotalPages = (int)System.Math.Ceiling((double)totalItems / pageSize),
                Tasks = tasks
            });
        }

        // POST: api/TasksApi
        [HttpPost]
        public async Task<IActionResult> CreateTask([FromBody] TaskItem task)
        {
            // Input Validation handles XSS/SQLi at model layer (ModelState)
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Assign current User Id from token
            task.UserId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            task.CreatedAt = System.DateTime.UtcNow;
            
            _context.Tasks.Add(task);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetTasks), new { id = task.Id }, task);
        }
    }
}
