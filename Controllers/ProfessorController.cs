using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityMVC.Data;

[Authorize(Roles = "Professor")]
public class ProfessorController : Controller
{
    private readonly UniversityMVCContext _context;
    private readonly UserManager<IdentityUser> _userManager;

    public ProfessorController(
        UniversityMVCContext context,
        UserManager<IdentityUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User);

        var teacher = await _context.Teachers
            .FirstOrDefaultAsync(t => t.UserId == userId);

        if (teacher == null)
            return Unauthorized();

        var courses = await _context.Courses
            .Where(c =>
                c.FirstTeacherId == teacher.Id ||
                c.SecondTeacherId == teacher.Id)
            .ToListAsync();

        return View(courses);
    }

    // GET: Professor/Course/5?year=2025&semester=Winter
    public async Task<IActionResult> Course(
        int id,
        int? year,
        string? semester)
    {
        var y = year ?? DateTime.Now.Year;
        var sem = string.IsNullOrWhiteSpace(semester) ? "Winter" : semester;

        var enrollments = await _context.Enrollments
            .Include(e => e.Student)
            .Where(e =>
                e.CourseId == id &&
                e.Year == y &&
                e.Semester == sem)
            .OrderBy(e => e.Student.LastName)
            .ThenBy(e => e.Student.FirstName)
            .ToListAsync();

        ViewBag.CourseId = id;
        ViewBag.Year = y;
        ViewBag.Semester = sem;

        return View(enrollments);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateEnrollment(
        long id,
        int? examPoints,
        int? seminarPoints,
        int? projectPoints,
        int? additionalPoints,
        int? grade,
        DateTime? finishDate)
    {
        var enrollment = await _context.Enrollments.FindAsync(id);
        if (enrollment == null)
            return NotFound();

        if (enrollment.FinishDate == null)
        {
            enrollment.ExamPoints = examPoints;
            enrollment.SeminarPoints = seminarPoints;
            enrollment.ProjectPoints = projectPoints;
            enrollment.AdditionalPoints = additionalPoints;
            enrollment.Grade = grade;
            enrollment.FinishDate = finishDate;
        }

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Course), new
        {
            id = enrollment.CourseId,
            year = enrollment.Year,
            semester = enrollment.Semester
        });
    }
}
