
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.ComponentModel.DataAnnotations;
using CampusOne.Domain.Entities;
using CampusOne.Infrastructure.Persistence;

namespace CampusOne.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    [Authorize]
    public class BooksController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public BooksController(ApplicationDbContext context)
        {
            _context = context;
        }

        private static string Normalize(string value)
        {
            return (value ?? "").Trim().ToLower();
        }

        // GET: /Books/featured
        [HttpGet("featured")]
        public async Task<IActionResult> GetFeaturedBooks()
        {
            var books = await _context.Books
                .AsNoTracking()
                .Where(b => !b.IsDeleted)
                .ToListAsync();

            var uniqueBooks = books
                .GroupBy(b => new
                {
                    Title = Normalize(b.Title),
                    Author = Normalize(b.Author)
                })
                .Select(g =>
                {
                    var book = g.First();

                    return new
                    {
                        book.Id,
                        book.Title,
                        book.Author,
                        book.Cover,
                        IsAvailable = g.Any(b => b.IsAvailable)
                    };
                })
                .ToList();

            return Ok(uniqueBooks);
        }

        // GET: /Books/search?q=clean
        [HttpGet("search")]
        public async Task<IActionResult> SearchBooks([FromQuery] string q)
        {
            if (string.IsNullOrWhiteSpace(q))
                return BadRequest("Search query cannot be empty.");

            q = q.Trim();

            var books = await _context.Books
                .AsNoTracking()
                .Where(b =>
                    !b.IsDeleted &&
                    (b.Title.Contains(q) || b.Author.Contains(q)))
                .ToListAsync();

            var uniqueBooks = books
                .GroupBy(b => new
                {
                    Title = Normalize(b.Title),
                    Author = Normalize(b.Author)
                })
                .Select(g =>
                {
                    var book = g.First();

                    return new
                    {
                        book.Id,
                        book.Title,
                        book.Author,
                        book.Cover,
                        IsAvailable = g.Any(b => b.IsAvailable)
                    };
                })
                .ToList();

            return Ok(uniqueBooks);
        }

        // GET: /Books/5
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetBookById(int id)
        {
            var book = await _context.Books
                .AsNoTracking()
                .FirstOrDefaultAsync(b =>
                    b.Id == id && !b.IsDeleted);

            if (book == null)
                return NotFound("Book not found.");

            var isAvailable = await _context.Books
                .AsNoTracking()
                .AnyAsync(b =>
                    !b.IsDeleted &&
                    b.Title == book.Title &&
                    b.Author == book.Author &&
                    b.IsAvailable);

            return Ok(new
            {
                book.Id,
                book.Title,
                book.Author,
                book.Cover,
                book.Description,
                book.FileUrl,
                IsAvailable = isAvailable
            });
        }

        // POST: /Books
        // Admin only
        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> CreateBook(
            [FromBody] BookRequest request)
        {
            var book = new Book
            {
                Title = request.Title.Trim(),
                Author = request.Author.Trim(),
                Cover = request.Cover?.Trim() ?? string.Empty,
                Description = request.Description?.Trim(),
                FileUrl = request.FileUrl?.Trim(),
                IsAvailable = request.IsAvailable,
                IsDeleted = false
            };

            _context.Books.Add(book);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetBookById),
                new { id = book.Id },
                book
            );
        }

        // PUT: /Books/5
        // Admin only
        [HttpPut("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UpdateBook(
            int id,
            [FromBody] BookRequest request)
        {
            var book = await _context.Books
                .FirstOrDefaultAsync(b =>
                    b.Id == id && !b.IsDeleted);

            if (book == null)
                return NotFound("Book not found.");

            book.Title = request.Title.Trim();
            book.Author = request.Author.Trim();
            book.Cover = request.Cover?.Trim() ?? string.Empty;
            book.Description = request.Description?.Trim();
            book.IsAvailable = request.IsAvailable;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Book updated successfully.",
                book
            });
        }

        // DELETE: /Books/5
        // Admin only - Soft Delete
        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteBook(int id)
        {
            var book = await _context.Books
                .FirstOrDefaultAsync(b =>
                    b.Id == id && !b.IsDeleted);

            if (book == null)
                return NotFound("Book not found.");

            book.IsDeleted = true;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Book deleted successfully."
            });
        }
    }

    public class BookRequest
    {
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [MaxLength(150)]
        public string Author { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Cover { get; set; }

        [MaxLength(1000)]
        public string? Description { get; set; }

        [MaxLength(2048)]
        public string? FileUrl { get; set; }

        public bool IsAvailable { get; set; } = true;
    }
}
