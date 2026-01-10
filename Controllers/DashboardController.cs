using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace UniversityMVC.Controllers
{
    [Authorize]
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            if (User.IsInRole("Admin"))
                return RedirectToAction("Index", "Courses");

            if (User.IsInRole("Professor"))
                return RedirectToAction("Index", "Professor");

            if (User.IsInRole("Student"))
                return RedirectToAction("Index", "StudentPortal");

            return RedirectToAction("Index", "Home");
        }
    }
}

