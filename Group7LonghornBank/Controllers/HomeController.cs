using Microsoft.AspNetCore.Mvc;

namespace Group7LonghornBank.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}