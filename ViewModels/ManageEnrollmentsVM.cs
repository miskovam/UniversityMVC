using UniversityMVC.Models;

namespace UniversityMVC.ViewModels
{
    public class ManageEnrollmentsVM
    {
        public Course Course { get; set; } = null!;
        public List<Enrollment> Enrollments { get; set; } = new();
        public long? SelectedStudentId { get; set; }
        public List<Student> AvailableStudents { get; set; } = new();
    }
}
