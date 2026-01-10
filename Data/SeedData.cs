using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using UniversityMVC.Models;

namespace UniversityMVC.Data
{
    public static class SeedData
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var db = serviceProvider.GetRequiredService<UniversityMVCContext>();

            // 1) Roles (idempotent)
            string[] roles = { "Admin", "Professor", "Student" };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // 2) Admin (1)
            _ = await EnsureUserAsync(userManager, "admin@uni.com", "Admin123!", "Admin");

            // 3) Professors (2) -> Identity + Teacher records (idempotent)
            var teachersSeed = new[]
            {
                new {
                    Email = "teacher1@uni.local",
                    FirstName = "Ivan",
                    LastName = "Trajkovski",
                    Degree = "PhD",
                    AcademicRank = "Professor",
                    Office = "B-12"
                },
                new {
                    Email = "teacher2@uni.local",
                    FirstName = "Marija",
                    LastName = "Nikolovska",
                    Degree = "MSc",
                    AcademicRank = "Assistant",
                    Office = "C-08"
                }
            };

            var teachers = new List<Teacher>();

            foreach (var t in teachersSeed)
            {
                var user = await EnsureUserAsync(userManager, t.Email, "Teacher123!", "Professor");

                // safest: by UserId
                var teacher = await db.Teachers.FirstOrDefaultAsync(x => x.UserId == user.Id);

                if (teacher == null)
                {
                    // optional: reuse record without UserId
                    teacher = await db.Teachers.FirstOrDefaultAsync(x =>
                        x.UserId == null && x.FirstName == t.FirstName && x.LastName == t.LastName);

                    if (teacher == null)
                    {
                        teacher = new Teacher();
                        db.Teachers.Add(teacher);
                    }
                }

                teacher.FirstName = t.FirstName;
                teacher.LastName = t.LastName;
                teacher.Degree = t.Degree;
                teacher.AcademicRank = t.AcademicRank;
                teacher.OfficeNumber = t.Office;
                teacher.HireDate = teacher.HireDate == default ? DateTime.Today.AddYears(-3) : teacher.HireDate;
                teacher.UserId = user.Id;

                await db.SaveChangesAsync();
                teachers.Add(teacher);
            }

            // 4) Students (5) -> Identity + Student records (idempotent)
            var studentsSeed = new[]
            {
                new { StudentId = "211101", FirstName = "Ivona",  LastName = "Kolarova" },
                new { StudentId = "211102", FirstName = "Leona",  LastName = "Davceva" },
                new { StudentId = "211103", FirstName = "Tijana", LastName = "Giceva" },
                new { StudentId = "211104", FirstName = "Marko",  LastName = "Petrovski" },
                new { StudentId = "211105", FirstName = "Elena",  LastName = "Stojanova" }
            };

            var students = new List<Student>();

            foreach (var s in studentsSeed)
            {
                var email = $"s{s.StudentId}@uni.local";
                var user = await EnsureUserAsync(userManager, email, "Student123!", "Student");

                // StudentId is UNIQUE -> always search by StudentId
                var student = await db.Students.FirstOrDefaultAsync(x => x.StudentId == s.StudentId);

                if (student == null)
                {
                    student = new Student
                    {
                        StudentId = s.StudentId,
                        EnrollmentDate = DateTime.Today.AddYears(-1),
                        AcquiredCredits = 0,
                        CurrentSemester = 1,
                        EducationLevel = "Undergraduate",
                        PhotoPath = null
                    };

                    db.Students.Add(student);
                }

                student.FirstName = s.FirstName;
                student.LastName = s.LastName;
                student.UserId = user.Id;

                await db.SaveChangesAsync();
                students.Add(student);
            }

            // 5) Courses -> idempotent by Title
            var coursesSeed = new[]
            {
                new { Title="Web Programming", Credits=6, Semester=5, Programme="Software Engineering", EducationLevel="Undergraduate", FirstTeacherIndex=0, SecondTeacherIndex=1 },
            };

            var courses = new List<Course>();

            foreach (var c in coursesSeed)
            {
                var course = await db.Courses.FirstOrDefaultAsync(x => x.Title == c.Title);

                if (course == null)
                {
                    course = new Course { Title = c.Title };
                    db.Courses.Add(course);
                }

                course.Credits = c.Credits;
                course.Semester = c.Semester;
                course.Programme = c.Programme;
                course.EducationLevel = c.EducationLevel;

                if (teachers.Count > 0 && c.FirstTeacherIndex < teachers.Count)
                    course.FirstTeacherId = teachers[c.FirstTeacherIndex].Id;

                if (c.SecondTeacherIndex >= 0 && c.SecondTeacherIndex < teachers.Count)
                    course.SecondTeacherId = teachers[c.SecondTeacherIndex].Id;
                else
                    course.SecondTeacherId = null;

                await db.SaveChangesAsync();
                courses.Add(course);
            }

            // 6) Determine current academic term based on your rule
            var now = DateTime.Now;
            string semNow;
            int academicYear;

            // Winter: 1 Oct -> 15 Feb
            // Summer: 16 Feb -> 30 Sep

            if (now.Month >= 10)                 // Oct-Dec => Winter of current calendar year
            {
                semNow = "Winter";
                academicYear = now.Year;
            }
            else if (now.Month == 1)             // Jan => Winter of previous year
            {
                semNow = "Winter";
                academicYear = now.Year - 1;
            }
            else if (now.Month == 2 && now.Day <= 15) // Feb 1-15 => still Winter of previous year
            {
                semNow = "Winter";
                academicYear = now.Year - 1;
            }
            else
            {
                // Feb 16 -> Sep 30 => Summer of previous year
                semNow = "Summer";
                academicYear = now.Year - 1;
            }

            // 7) Enrollments for current academic term (idempotent)
            foreach (var course in courses)
            {
                foreach (var s in students)
                {
                    var exists = await db.Enrollments.AnyAsync(e =>
                        e.CourseId == course.Id &&
                        e.StudentId == s.Id &&
                        e.Year == academicYear &&
                        e.Semester == semNow);

                    if (!exists)
                    {
                        db.Enrollments.Add(new Enrollment
                        {
                            CourseId = course.Id,
                            StudentId = s.Id,
                            Year = academicYear,
                            Semester = semNow,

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
            }

            await db.SaveChangesAsync();
        }

        private static async Task<IdentityUser> EnsureUserAsync(
            UserManager<IdentityUser> userManager,
            string email,
            string password,
            string role)
        {
            var user = await userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new IdentityUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var res = await userManager.CreateAsync(user, password);
                if (!res.Succeeded)
                    throw new Exception(string.Join("; ", res.Errors.Select(e => e.Description)));
            }

            if (!await userManager.IsInRoleAsync(user, role))
                await userManager.AddToRoleAsync(user, role);

            return user;
        }
    }
}



