using UniversityMVC.Models;

namespace UniversityMVC.ViewModels
{
    public class ManageEnrollmentsVM
    {
        public Course Course { get; set; } = null!;

        public int Year { get; set; }
        public string Semester { get; set; } = "Winter";

        public List<Enrollment> Enrollments { get; set; } = new();

        // students that are not enrolled in this course for the selected year/semester
        public List<Student> AvailableStudents { get; set; } = new();

        // add multiple students
        public List<long> SelectedStudentIds { get; set; } = new();

        // bulk deactivate
        public List<long> SelectedEnrollmentIds { get; set; } = new();
        public DateTime? BulkFinishDate { get; set; }
    }
}
