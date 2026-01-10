using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace UniversityMVC.Models
{
    public class Teacher
    {
        public int Id { get; set; } 

        [Required]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [StringLength(50)]
        public string LastName { get; set; } = string.Empty;

        [StringLength(50)]
        public string? Degree { get; set; }

        [StringLength(25)]
        public string? AcademicRank { get; set; }

        [StringLength(10)]
        public string? OfficeNumber { get; set; }

        public DateTime? HireDate { get; set; }

        [StringLength(255)]
        public string? PhotoPath { get; set; }

        [StringLength(450)]
        public string? UserId { get; set; }
        public IdentityUser? User { get; set; }

        public ICollection<Course> FirstTeacherCourses { get; set; } = new List<Course>();
        public ICollection<Course> SecondTeacherCourses { get; set; } = new List<Course>();
    }
}
