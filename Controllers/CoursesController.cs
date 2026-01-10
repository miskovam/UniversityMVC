using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using UniversityMVC.Data;
using UniversityMVC.Models;
using UniversityMVC.ViewModels;

[Authorize(Roles = "Admin")]
public class CoursesController : Controller
{
    private readonly UniversityMVCContext _context;

    public CoursesController(UniversityMVCContext context)
    {
        _context = context;
    }

    // GET: Courses
    public async Task<IActionResult> Index(string? title, int? semester, string? programme, int? teacherId)
    {
        var q = _context.Courses
            .Include(c => c.FirstTeacher)
            .Include(c => c.SecondTeacher)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(title))
            q = q.Where(c => c.Title.Contains(title));

        if (semester.HasValue)
            q = q.Where(c => c.Semester == semester.Value);

        if (!string.IsNullOrWhiteSpace(programme))
            q = q.Where(c => (c.Programme ?? "").Contains(programme));

        if (teacherId.HasValue)
            q = q.Where(c => c.FirstTeacherId == teacherId.Value || c.SecondTeacherId == teacherId.Value);

        ViewData["TitleFilter"] = title;
        ViewData["SemesterFilter"] = semester;
        ViewData["ProgrammeFilter"] = programme;

        var teachers = await _context.Teachers
            .AsNoTracking()
            .OrderBy(t => t.LastName).ThenBy(t => t.FirstName)
            .ToListAsync();

        ViewData["TeacherId"] = new Microsoft.AspNetCore.Mvc.Rendering.SelectList(
            teachers, "Id", "LastName", teacherId);

        return View(await q.ToListAsync());
    }
// GET: Courses/Details/5
public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var course = await _context.Courses
            .Include(c => c.FirstTeacher)
            .Include(c => c.SecondTeacher)
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == id);

        if (course == null) return NotFound();

        return View(course);
    }

    // GET: Courses/Create
    public async Task<IActionResult> Create()
    {
        await PopulateTeachersDropDowns();
        return View();
    }

    // POST: Courses/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Id,Title,Credits,Semester,Programme,EducationLevel,FirstTeacherId,SecondTeacherId")] Course course)
    {
        if (course.FirstTeacherId.HasValue && course.SecondTeacherId.HasValue &&
            course.FirstTeacherId.Value == course.SecondTeacherId.Value)
        {
            ModelState.AddModelError("", "First and Second teacher cannot be the same person.");
        }

        if (ModelState.IsValid)
        {
            _context.Add(course);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        await PopulateTeachersDropDowns(course.FirstTeacherId, course.SecondTeacherId);
        return View(course);
    }

    // GET: Courses/Edit/5
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();

        var course = await _context.Courses.FindAsync(id);
        if (course == null) return NotFound();

        await PopulateTeachersDropDowns(course.FirstTeacherId, course.SecondTeacherId);
        return View(course);
    }

    // POST: Courses/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Title,Credits,Semester,Programme,EducationLevel,FirstTeacherId,SecondTeacherId")] Course course)
    {
        if (id != course.Id) return NotFound();

        if (course.FirstTeacherId.HasValue && course.SecondTeacherId.HasValue &&
            course.FirstTeacherId.Value == course.SecondTeacherId.Value)
        {
            ModelState.AddModelError("", "First and Second teacher cannot be the same person.");
        }

        if (ModelState.IsValid)
        {
            try
            {
                _context.Update(course);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!CourseExists(course.Id))
                    return NotFound();
                else
                    throw;
            }
            return RedirectToAction(nameof(Index));
        }

        await PopulateTeachersDropDowns(course.FirstTeacherId, course.SecondTeacherId);
        return View(course);
    }

    // GET: Courses/Delete/5
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();

        var course = await _context.Courses
            .Include(c => c.FirstTeacher)
            .Include(c => c.SecondTeacher)
            .AsNoTracking()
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
        if (course != null)
        {
            _context.Courses.Remove(course);
            await _context.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Index));
    }

    private bool CourseExists(int id)
    {
        return _context.Courses.Any(e => e.Id == id);
    }

    private async Task PopulateTeachersDropDowns(int? firstTeacherId = null, int? secondTeacherId = null)
    {
        var teachers = await _context.Teachers
            .AsNoTracking()
            .OrderBy(t => t.LastName).ThenBy(t => t.FirstName)
            .ToListAsync();

        ViewData["FirstTeacherId"] = new SelectList(teachers, "Id", "LastName", firstTeacherId);
        ViewData["SecondTeacherId"] = new SelectList(teachers, "Id", "LastName", secondTeacherId);
    }


    // GET: Courses/ManageEnrollments/5?year=2025&semester=Winter
    public async Task<IActionResult> ManageEnrollments(int id, int? year, string? semester)
    {
        var course = await _context.Courses
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);

        if (course == null) return NotFound();

        int y = year ?? DateTime.Now.Year;
        string sem = string.IsNullOrWhiteSpace(semester) ? "Winter" : semester;

        // enrollments for the year
        var enrollments = await _context.Enrollments
            .Include(e => e.Student)
            .Where(e => e.CourseId == id && e.Year == y && e.Semester == sem)
            .OrderBy(e => e.Student.LastName).ThenBy(e => e.Student.FirstName)
            .ToListAsync();

        var enrolledIds = enrollments.Select(e => e.StudentId).ToHashSet();

        //add students
        var availableStudents = await _context.Students
            .AsNoTracking()
            .Where(s => !enrolledIds.Contains(s.Id))
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
            .ToListAsync();

        var vm = new ManageEnrollmentsVM
        {
            Course = course,
            Year = y,
            Semester = sem,
            Enrollments = enrollments,
            AvailableStudents = availableStudents
        };

        return View(vm);
    }

    // POST: Courses/AddStudentsToCourse
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddStudentsToCourse(int courseId, int year, string semester, List<long> selectedStudentIds)
    {
        if (year < 2000 || year > 2100) year = DateTime.Now.Year;
        semester = string.IsNullOrWhiteSpace(semester) ? "Winter" : semester;

        if (selectedStudentIds == null || selectedStudentIds.Count == 0)
            return RedirectToAction(nameof(ManageEnrollments), new { id = courseId, year, semester });

        foreach (var studentId in selectedStudentIds.Distinct())
        {
            bool exists = await _context.Enrollments.AnyAsync(e =>
                e.CourseId == courseId &&
                e.StudentId == studentId &&
                e.Year == year &&
                e.Semester == semester);

            if (!exists)
            {
                _context.Enrollments.Add(new Enrollment
                {
                    CourseId = courseId,
                    StudentId = studentId,
                    Year = year,
                    Semester = semester,


                    ExamPoints = null,
                    SeminarPoints = null,
                    ProjectPoints = null,
                    AdditionalPoints = null,
                    Grade = null,
                    SeminarUrl = null,
                    ProjectUrl = null,
                    FinishDate = null,
                    SeminarFilePath = null
                });
            }
        }

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(ManageEnrollments), new { id = courseId, year, semester });
    }

    // POST: Courses/DeactivateEnrollments (bulk)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeactivateEnrollments(
    int courseId, int year, string semester, DateTime bulkFinishDate, string selectedEnrollmentIds)
    {
        var ids = (selectedEnrollmentIds ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(long.Parse)
            .ToList();

        if (ids.Count == 0)
            return RedirectToAction(nameof(ManageEnrollments), new { id = courseId, year, semester });

        var enrollments = await _context.Enrollments
            .Where(e => e.CourseId == courseId
                        && e.Year == year
                        && e.Semester == semester
                        && ids.Contains(e.Id))
            .ToListAsync();

        foreach (var e in enrollments)
            e.FinishDate = bulkFinishDate;

        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(ManageEnrollments), new { id = courseId, year, semester });
    }
}
