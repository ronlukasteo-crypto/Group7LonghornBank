//Name: Sadien Hirzallah
//Date: 12/01/2026
//Description: Welcome page for visitors; signed-in users are sent to their role's home (Longhorn Bank, Team 7)

using Microsoft.AspNetCore.Mvc;

namespace Group7LonghornBank.Controllers
{
    public class HomeController : Controller
    {
        //--SADIEN--
        // GET: Home/Index
        public IActionResult Index()
        {
            //signed-in users go straight to their own home page (CLAUDE.md 5.1)
            if (User.Identity.IsAuthenticated)
            {
                if (User.IsInRole("Admin"))
                {
                    return RedirectToAction("Index", "Admin");
                }

                if (User.IsInRole("Employee"))
                {
                    return RedirectToAction("Home", "Employees");
                }

                //everyone else is a customer
                return RedirectToAction("Index", "BankAccounts");
            }

            //visitors who are not logged in see the welcome page (built in S1)
            return View();
        }
    }
}
