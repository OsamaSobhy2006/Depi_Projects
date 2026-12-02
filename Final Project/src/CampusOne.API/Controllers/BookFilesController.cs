
using CampusOne.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusOne.Api.Controllers
{
    [ApiController]
    [Route("Books")]
    [Authorize]
    public class BookFilesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        private const long MaxFileSize = 25 * 1024 * 1024;

        public BookFilesController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        private string GetUploadsFolder()
        {
            return Path.Combine(
                _environment.ContentRootPath,
                "wwwroot",
                "uploads",
                "books");
        }

        // POST: /Books/{id}/upload-pdf
        [HttpPost("{id:int}/upload-pdf")]
        [Authorize(Roles = "Admin")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadPdf(
            int id,
            IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "Please select a PDF file." });

            if (file.Length > MaxFileSize)
                return BadRequest(new { message = "PDF size must not exceed 25 MB." });

            if (!string.Equals(
                Path.GetExtension(file.FileName),
                ".pdf",
                StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = "Only PDF files are allowed." });
            }

            // Verify the actual PDF file signature.
            await using var inputStream = file.OpenReadStream();

            var signature = new byte[5];
            var bytesRead = await inputStream.ReadAsync(signature, 0, 5);

            if (bytesRead != 5 ||
                System.Text.Encoding.ASCII.GetString(signature) != "%PDF-")
            {
                return BadRequest(new { message = "Invalid PDF file." });
            }

            var book = await _context.Books
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
                return NotFound(new { message = "Book not found." });

            var uploadsFolder = GetUploadsFolder();
            Directory.CreateDirectory(uploadsFolder);

            var finalPath = Path.Combine(uploadsFolder, $"{id}.pdf");
            var tempPath = Path.Combine(
                uploadsFolder,
                $"{Guid.NewGuid():N}.tmp");

            try
            {
                await using (var outputStream = new FileStream(
                    tempPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None))
                {
                    await file.CopyToAsync(outputStream);
                }

                // Replace the previous PDF if it exists.
                System.IO.File.Move(tempPath, finalPath, true);

                book.FileUrl = $"/Books/{id}/pdf";

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "PDF uploaded successfully.",
                    fileUrl = book.FileUrl
                });
            }
            catch
            {
                if (System.IO.File.Exists(tempPath))
                    System.IO.File.Delete(tempPath);

                throw;
            }
        }

        // GET: /Books/{id}/pdf
        [HttpGet("{id:int}/pdf")]
        [AllowAnonymous]
        public async Task<IActionResult> ReadPdf(int id)
        {
            var book = await _context.Books
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == id);

            if (book == null)
                return NotFound("Book not found.");

            if (book.FileUrl != $"/Books/{id}/pdf")
                return NotFound("No uploaded PDF is available.");

            var filePath = Path.Combine(
                GetUploadsFolder(),
                $"{id}.pdf");

            if (!System.IO.File.Exists(filePath))
                return NotFound("PDF file not found.");

            Response.Headers["Content-Disposition"] =
                $"inline; filename=\"{id}.pdf\"";

            return PhysicalFile(
                filePath,
                "application/pdf",
                enableRangeProcessing: true);
        }
    }
}
