using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using UniversityMVC.Data;
using UniversityMVC.Models;
using UniversityMVC.ViewModels;

namespace UniversityMVC.Controllers
{
    public class CoursesController : Controller
    {
        private readonly UniversityMVCContext _context;

        public CoursesController(UniversityMVCContext context)
        {
            _context = context;
        }

        private void PopulateTeachersDropDowns(int? firstTeacherId = null, int? secondTeacherId = null)
        {
            var teachers = _context.Teachers
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .Select(t => new
                {
                    t.Id,
                    FullName = t.FirstName + " " + t.LastName
                })
                .ToList();

            ViewData["FirstTeacherId"] = new SelectList(teachers, "Id", "FullName", firstTeacherId);
            ViewData["SecondTeacherId"] = new SelectList(teachers, "Id", "FullName", secondTeacherId);
        }

        // ✅ Helper за зачувување doc/docx/pdf за Enrollment
        private async Task<string?> SaveEnrollmentFileAsync(IFormFile file)
        {
            var uploads = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "uploads",
                "enrollments");

            Directory.CreateDirectory(uploads);

            var ext = Path.GetExtension(file.FileName).ToLower();
            var allowed = new[] { ".pdf", ".doc", ".docx" };
            if (!allowed.Contains(ext))
                return null;

            var fileName = $"{Guid.NewGuid()}{ext}";
            var fullPath = Path.Combine(uploads, fileName);

            using var fs = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(fs);

            return $"/uploads/enrollments/{fileName}";
        }

        // GET: Courses (filters + by teacher)
        public async Task<IActionResult> Index(string? title, int? semester, string? programme, int? teacherId)
        {
            var q = _context.Courses
                .AsNoTracking()
                .Include(c => c.FirstTeacher)
                .Include(c => c.SecondTeacher)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(title))
                q = q.Where(c => c.Title.Contains(title));

            if (semester.HasValue)
                q = q.Where(c => c.Semester == semester.Value);

            if (!string.IsNullOrWhiteSpace(programme))
                q = q.Where(c => c.Programme != null && c.Programme.Contains(programme));

            if (teacherId.HasValue)
                q = q.Where(c => c.FirstTeacherId == teacherId.Value || c.SecondTeacherId == teacherId.Value);

            var teachers = await _context.Teachers
                .AsNoTracking()
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .Select(t => new { t.Id, FullName = t.FirstName + " " + t.LastName })
                .ToListAsync();

            ViewData["TeacherId"] = new SelectList(teachers, "Id", "FullName", teacherId);

            ViewData["TitleFilter"] = title;
            ViewData["SemesterFilter"] = semester;
            ViewData["ProgrammeFilter"] = programme;

            return View(await q.ToListAsync());
        }

        // GET: Courses/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var course = await _context.Courses
                .AsNoTracking()
                .Include(c => c.FirstTeacher)
                .Include(c => c.SecondTeacher)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (course == null) return NotFound();

            return View(course);
        }

        // GET: Courses/Create
        public IActionResult Create()
        {
            PopulateTeachersDropDowns();
            return View();
        }

        // POST: Courses/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Title,Credits,Semester,Programme,EducationLevel,FirstTeacherId,SecondTeacherId")] Course course)
        {
            if (ModelState.IsValid)
            {
                _context.Add(course);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            PopulateTeachersDropDowns(course.FirstTeacherId, course.SecondTeacherId);
            return View(course);
        }

        // GET: Courses/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var course = await _context.Courses.FindAsync(id);
            if (course == null) return NotFound();

            PopulateTeachersDropDowns(course.FirstTeacherId, course.SecondTeacherId);
            return View(course);
        }

        // POST: Courses/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Credits,Semester,Programme,EducationLevel,FirstTeacherId,SecondTeacherId")] Course course)
        {
            if (id != course.Id) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(course);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CourseExists(course.Id)) return NotFound();
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            PopulateTeachersDropDowns(course.FirstTeacherId, course.SecondTeacherId);
            return View(course);
        }

        // GET: Courses/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var course = await _context.Courses
                .AsNoTracking()
                .Include(c => c.FirstTeacher)
                .Include(c => c.SecondTeacher)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (course == null) return NotFound();

            return View(course);
        }

        // POST: Courses/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var course = await _context.Courses.FindAsync(id);
            if (course != null) _context.Courses.Remove(course);

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // ✅ Manage Enrollments
        public async Task<IActionResult> ManageEnrollments(int id)
        {
            var course = await _context.Courses
                .Include(c => c.Enrollments)
                    .ThenInclude(e => e.Student)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null) return NotFound();

            var enrolledStudentIds = course.Enrollments.Select(e => e.StudentId).ToHashSet();

            var availableStudents = await _context.Students
                .Where(s => !enrolledStudentIds.Contains(s.Id))
                .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
                .ToListAsync();

            var vm = new ManageEnrollmentsVM
            {
                Course = course,
                Enrollments = course.Enrollments.ToList(),
                AvailableStudents = availableStudents
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddStudentToCourse(int courseId, long selectedStudentId)
        {
            bool exists = await _context.Enrollments
                .AnyAsync(e => e.CourseId == courseId && e.StudentId == selectedStudentId);

            if (!exists)
            {
                _context.Enrollments.Add(new Enrollment
                {
                    CourseId = courseId,
                    StudentId = selectedStudentId
                });

                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(ManageEnrollments), new { id = courseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateEnrollment(
            long enrollmentId,
            int courseId,
            int? examPoints,
            int? seminarPoints,
            int? projectPoints,
            int? additionalPoints,
            int? grade,
            string? seminarUrl,
            string? projectUrl,
            DateTime? finishDate)
        {
            var enr = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.Id == enrollmentId && e.CourseId == courseId);

            if (enr == null) return NotFound();

            enr.ExamPoints = examPoints;
            enr.SeminarPoints = seminarPoints;
            enr.ProjectPoints = projectPoints;
            enr.AdditionalPoints = additionalPoints;
            enr.Grade = grade;
            enr.SeminarUrl = seminarUrl;
            enr.ProjectUrl = projectUrl;
            enr.FinishDate = finishDate;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(ManageEnrollments), new { id = courseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadSeminar(long enrollmentId, int courseId, IFormFile seminarFile)
        {
            if (seminarFile == null || seminarFile.Length == 0)
                return RedirectToAction(nameof(ManageEnrollments), new { id = courseId });

            var enr = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.Id == enrollmentId && e.CourseId == courseId);

            if (enr == null) return NotFound();

            var path = await SaveEnrollmentFileAsync(seminarFile);
            if (path != null)
            {
                enr.SeminarFilePath = path;
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(ManageEnrollments), new { id = courseId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveEnrollment(long enrollmentId, int courseId)
        {
            var enr = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.Id == enrollmentId && e.CourseId == courseId);

            if (enr != null)
            {
                _context.Enrollments.Remove(enr);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(ManageEnrollments), new { id = courseId });
        }

        // Students by Course
        public async Task<IActionResult> Students(int id)
        {
            var course = await _context.Courses
                .AsNoTracking()
                .Include(c => c.Enrollments)
                    .ThenInclude(e => e.Student)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (course == null) return NotFound();
            return View(course);
        }

        private bool CourseExists(int id)
        {
            return _context.Courses.Any(e => e.Id == id);
        }
    }
}


