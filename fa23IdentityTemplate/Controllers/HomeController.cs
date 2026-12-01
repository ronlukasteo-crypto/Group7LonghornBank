using Microsoft.AspNetCore.Mvc;

namespace Milestone6.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}