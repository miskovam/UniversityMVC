using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.IO;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using UniversityMVC.Data;
using UniversityMVC.Models;

namespace UniversityMVC.Controllers
{
    [Authorize(Roles = "Student")]
    public class StudentPortalController : Controller
    {
        private readonly UniversityMVCContext _context;

        public StudentPortalController(UniversityMVCContext context)
        {
            _context = context;
        }

        private string? GetCurrentUserId()
            => User.FindFirstValue(ClaimTypes.NameIdentifier);

        private async Task<string> SaveSeminarFileAsync(IFormFile file)
        {
            var allowed = new[] { ".doc", ".docx", ".pdf" };
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (!allowed.Contains(ext))
                throw new InvalidOperationException("Only .doc, .docx, .pdf files are allowed.");

            var uploads = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "seminars");
            Directory.CreateDirectory(uploads);

            var fileName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(uploads, fileName);

            using var fs = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(fs);

            return $"/uploads/seminars/{fileName}";
        }

        // GET: StudentPortal
        // list courses/enrollments for current student
        public async Task<IActionResult> Index(int? year, string? semester)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Forbid();

            var student = await _context.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null) return Forbid();

            var q = _context.Enrollments
                .AsNoTracking()
                .Include(e => e.Course)
                .Where(e => e.StudentId == student.Id);

            if (year.HasValue)
                q = q.Where(e => e.Year == year.Value);

            if (!string.IsNullOrWhiteSpace(semester))
                q = q.Where(e => e.Semester == semester);

            ViewData["YearFilter"] = year;
            ViewData["SemesterFilter"] = semester;

            var list = await q
                .OrderByDescending(e => e.Year)
                .ThenBy(e => e.Semester)
                .ThenBy(e => e.Course.Title)
                .ToListAsync();

            return View(list);
        }

        // GET: StudentPortal/Details/5   (5 = EnrollmentId)
        public async Task<IActionResult> Details(long id)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Forbid();

            var student = await _context.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null) return Forbid();

            var enrollment = await _context.Enrollments
                .AsNoTracking()
                .Include(e => e.Course)
                .FirstOrDefaultAsync(e => e.Id == id && e.StudentId == student.Id);

            if (enrollment == null) return NotFound();

            return View(enrollment);
        }

        // GET: StudentPortal/EditLinks/5
        public async Task<IActionResult> EditLinks(long id)
        {
            var userId = GetCurrentUserId();
            if (userId == null) return Forbid();

            var student = await _context.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null) return Forbid();

            var enrollment = await _context.Enrollments
                .Include(e => e.Course)
                .FirstOrDefaultAsync(e => e.Id == id && e.StudentId == student.Id);

            if (enrollment == null) return NotFound();

            return View(enrollment);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditLinks(
    long id,
    string? projectUrl,
    string? seminarUrl,
    IFormFile? seminarFile)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId == null) return Forbid();

            var student = await _context.Students
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (student == null) return Forbid();

            var enrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.Id == id && e.StudentId == student.Id);

            if (enrollment == null) return NotFound();

            enrollment.ProjectUrl = projectUrl;
            enrollment.SeminarUrl = seminarUrl;

            if (seminarFile != null && seminarFile.Length > 0)
            {
                enrollment.SeminarFilePath = await SaveSeminarFileAsync(seminarFile);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
