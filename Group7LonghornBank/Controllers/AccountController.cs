using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

//TODO: Change these using statements to match your project
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Utilities;
using System;

//TODO: Change this namespace to match your project
namespace Group7LonghornBank.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly UserManager<AppUser> _userManager;
        private readonly PasswordValidator<AppUser> _passwordValidator;
        private readonly AppDbContext _context;

        public AccountController(AppDbContext appDbContext, UserManager<AppUser> userManager, SignInManager<AppUser> signIn)
        {
            _context = appDbContext;
            _userManager = userManager;
            _signInManager = signIn;
            //user manager only has one password validator
            _passwordValidator = (PasswordValidator<AppUser>)userManager.PasswordValidators.FirstOrDefault();
        }

        // GET: /Account/Register
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        //--SADIEN--
        // POST: /Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Register(RegisterViewModel rvm)
        {
            //S2: birthday must be in the past (a rule [Required] can't check by itself)
            if (rvm.Birthday != null && rvm.Birthday.Value.Date >= DateTime.Today)
            {
                ModelState.AddModelError("Birthday", "Birthday must be in the past.");
            }

            //S2: the template's AddUser skips creating a user whose email already exists and would put
            //that existing user (even an employee) in the Customer role, so stop duplicates here first
            if (rvm.Email != null && await _userManager.FindByEmailAsync(rvm.Email) != null)
            {
                ModelState.AddModelError("Email", "An account with this email already exists. Please log in instead.");
            }

            //if registration data is valid, create a new user on the database
            if (ModelState.IsValid == false)
            {
                //this is the sad path - something went wrong,
                //return the user to the register page to try again
                return View(rvm);
            }

            //D19: phone may be typed with formatting; store only the 10 digits, like the seeded users
            String strPhone = rvm.PhoneNumber.Replace("(", "").Replace(")", "").Replace("-", "").Replace(".", "").Replace(" ", "");

            //this code maps the RegisterViewModel to the AppUser domain model
            AppUser newUser = new AppUser
            {
                UserName = rvm.Email,
                Email = rvm.Email,
                PhoneNumber = strPhone,

                //S2: the rest of the customer profile
                FirstName = rvm.FirstName,
                LastName = rvm.LastName,
                Street = rvm.Street,
                City = rvm.City,
                State = rvm.State.ToUpper(),
                Zip = rvm.Zip,
                Birthday = rvm.Birthday,

                //every self-registered user is an active customer
                UserType = UserType.Customer,
                IsActive = true
            };

            //middle initial is optional, so only set it when the user typed one
            if (rvm.MiddleInitial != null)
            {
                newUser.MiddleInitial = rvm.MiddleInitial.ToUpper();
            }

            //create AddUserModel
            AddUserModel aum = new AddUserModel()
            {
                User = newUser,
                Password = rvm.Password,

                //TODO: You will need to change this value if you want to 
                //add the user to a different role - just specify the role name.
                RoleName = "Customer"
            };

            //This code uses the AddUser utility to create a new user with the specified password
            IdentityResult result = await Utilities.AddUser.AddUserWithRoleAsync(aum, _userManager, _context);

            if (result.Succeeded) //everything is okay
            {
                //NOTE: This code logs the user into the account that they just created
                //You may or may not want to log a user in directly after they register - check
                //the business rules!
                Microsoft.AspNetCore.Identity.SignInResult result2 = await _signInManager.PasswordSignInAsync(rvm.Email, rvm.Password, false, lockoutOnFailure: false);

                //Spec: a new customer must apply for an account before doing anything else (S4 page)
                return RedirectToAction("Apply", "BankAccounts");
            }
            else  //the add user operation didn't work, and we need to show an error message
            {
                foreach (IdentityError error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                //send user back to page with errors
                return View(rvm);
            }
        }

        //--SADIEN--
        // GET: /Account/Login
        [AllowAnonymous]
        public async Task<IActionResult> Login(string returnUrl)
        {
            if (User.Identity.IsAuthenticated) //user has been redirected here from a page they're not authorized to see
            {
                return View("Error", new string[] { "Access Denied" });
            }
            //S2: await so the old cookie is really cleared before the page is shown
            await _signInManager.SignOutAsync(); //this removes any old cookies hanging around
            ViewBag.ReturnUrl = returnUrl; //pass along the page the user should go back to
            return View();
        }

        //--SADIEN--
        // POST: /Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Login(LoginViewModel lvm, string returnUrl)
        {
            //S2: keep returnUrl in the form if the page is shown again after an error
            ViewBag.ReturnUrl = returnUrl;

            //if user forgot to include user name or password,
            //send them back to the login page to try again
            if (ModelState.IsValid == false)
            {
                return View(lvm);
            }

            //attempt to sign the user in using the SignInManager
            Microsoft.AspNetCore.Identity.SignInResult result = await _signInManager.PasswordSignInAsync(lvm.Email, lvm.Password, lvm.RememberMe, lockoutOnFailure: false);

            //--SADIEN--
            //if the login worked, check whether this person may use the site, then send them
            //to the page they asked for OR their role's home page
            if (result.Succeeded)
            {
                //find the user who just logged in (User.Identity isn't filled in until the next request)
                AppUser user = await _userManager.FindByEmailAsync(lvm.Email);

                //D13: terminated employees and admins can't log in. D12: disabled customers still can.
                Boolean bolIsCustomer = await _userManager.IsInRoleAsync(user, "Customer");
                if (user.IsActive == false && bolIsCustomer == false)
                {
                    //undo the sign-in that just happened
                    await _signInManager.SignOutAsync();
                    ModelState.AddModelError("", "Your employee account is no longer active. Please contact an administrator.");
                    return View(lvm);
                }

                //go back to the page the user was trying to reach before logging in
                // NOT FROM CLASS: Url.IsLocalUrl makes sure returnUrl points to our own site, so a link can't send the user to another website after login.
                if (returnUrl != null && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                //CLAUDE.md 5.1 role homes: Admin -> Admin/Index, Employee -> Employees/Home, Customer -> My Accounts
                if (await _userManager.IsInRoleAsync(user, "Admin"))
                {
                    return RedirectToAction("Index", "Admin");
                }

                if (await _userManager.IsInRoleAsync(user, "Employee"))
                {
                    return RedirectToAction("Home", "Employees");
                }

                return RedirectToAction("Index", "BankAccounts");
            }
            else //log in was not successful
            {
                //add an error to the model to show invalid attempt
                ModelState.AddModelError("", "Invalid login attempt.");
                //send user back to login page to try again
                return View(lvm);
            }
        }

        public IActionResult AccessDenied()
        {
            return View("Error", new string[] { "You are not authorized for this resource" });
        }

        //GET: Account/Index
        public IActionResult Index()
        {
            IndexViewModel ivm = new IndexViewModel();

            //get user info
            String id = User.Identity.Name;
            AppUser user = _context.Users.FirstOrDefault(u => u.UserName == id);

            //populate the view model
            //(i.e. map the domain model to the view model)
            ivm.Email = user.Email;
            ivm.HasPassword = true;
            ivm.UserID = user.Id;
            ivm.UserName = user.UserName;

            //send data to the view
            return View(ivm);
        }



        //Logic for change password
        // GET: /Account/ChangePassword
        public ActionResult ChangePassword()
        {
            return View();
        }



        // POST: /Account/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ChangePassword(ChangePasswordViewModel cpvm)
        {
            //if user forgot a field, send them back to 
            //change password page to try again
            if (ModelState.IsValid == false)
            {
                return View(cpvm);
            }

            //Find the logged in user using the UserManager
            AppUser userLoggedIn = await _userManager.FindByNameAsync(User.Identity.Name);

            //Attempt to change the password using the UserManager
            var result = await _userManager.ChangePasswordAsync(userLoggedIn, cpvm.OldPassword, cpvm.NewPassword);

            //if the attempt to change the password worked
            if (result.Succeeded)
            {
                //sign in the user with the new password
                await _signInManager.SignInAsync(userLoggedIn, isPersistent: false);

                //send the user back to the home page
                return RedirectToAction("Index", "Home");
            }
            else //attempt to change the password didn't work
            {
                //Add all the errors from the result to the model state
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }

                //send the user back to the change password page to try again
                return View(cpvm);
            }
        }

        //--SADIEN--
        // POST: /Account/LogOff
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> LogOff()
        {
            //sign the user out of the application
            //S2: await so the sign-in cookie is removed before we redirect
            await _signInManager.SignOutAsync();

            //send the user back to the home page
            return RedirectToAction("Index", "Home");
        }
    }
}