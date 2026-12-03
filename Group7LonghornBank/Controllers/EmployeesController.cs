using System;
using System.Linq;
using System.Threading.Tasks;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Group7LonghornBank.Controllers
{
    [Authorize(Roles = "Employee,Admin")]
    public class EmployeesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;

        public EmployeesController(AppDbContext context, UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public IActionResult Home()
        {
            return View();
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            var employees = await _context.Users
                .AsNoTracking()
                .Where(user => user.UserType != UserType.Customer)
                .OrderBy(user => user.LastName)
                .ThenBy(user => user.FirstName)
                .ToListAsync();

            return View(employees);
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public IActionResult Create()
        {
            return View(new EmployeeCreateViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create(EmployeeCreateViewModel model)
        {
            if (model.Role != "Employee" && model.Role != "Admin")
            {
                ModelState.AddModelError(nameof(model.Role), "Choose Employee or Admin.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (!Enum.TryParse<UserType>(model.Role, out var userType))
            {
                ModelState.AddModelError(nameof(model.Role),
                    "This role does not have a matching staff type in the project.");
                return View(model);
            }

            string email = model.Email.Trim();
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync<IActionResult>(async () =>
            {
                // Save the user and Identity role together.
                _context.ChangeTracker.Clear();
                await using var transaction = await _context.Database.BeginTransactionAsync();

                if (await _userManager.FindByEmailAsync(email) != null)
                {
                    ModelState.AddModelError(nameof(model.Email),
                        "That email address is already in use.");
                    return View(model);
                }

                var employee = new AppUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = model.FirstName.Trim(),
                    MiddleInitial = string.IsNullOrWhiteSpace(model.MiddleInitial)
                        ? null
                        : model.MiddleInitial.Trim(),
                    LastName = model.LastName.Trim(),
                    Street = model.Street.Trim(),
                    City = model.City.Trim(),
                    State = model.State.Trim(),
                    Zip = model.Zip.Trim(),
                    PhoneNumber = model.PhoneNumber.Trim(),
                    UserType = userType,
                    IsActive = true
                };

                var createResult = await _userManager.CreateAsync(employee, model.Password);

                if (!createResult.Succeeded)
                {
                    ShowIdentityErrors(createResult);
                    return View(model);
                }

                var roleResult = await _userManager.AddToRoleAsync(employee, model.Role);

                if (!roleResult.Succeeded)
                {
                    ShowIdentityErrors(roleResult);
                    return View(model);
                }

                await transaction.CommitAsync();
                TempData["EmployeeMessage"] = "Employee created.";
                return RedirectToAction(nameof(Index));
            });
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(string? id)
        {
            var employee = await FindStaffAsync(id);

            if (employee == null)
            {
                return NotFound();
            }

            ViewBag.EmployeeEmail = employee.Email;

            return View(new EmployeeEditViewModel
            {
                Id = employee.Id,
                FirstName = employee.FirstName,
                MiddleInitial = employee.MiddleInitial,
                LastName = employee.LastName,
                Street = employee.Street,
                City = employee.City,
                State = employee.State,
                Zip = employee.Zip,
                PhoneNumber = employee.PhoneNumber ?? ""
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(EmployeeEditViewModel model)
        {
            var employee = await FindStaffAsync(model.Id);

            if (employee == null)
            {
                return NotFound();
            }

            ViewBag.EmployeeEmail = employee.Email;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            employee.FirstName = model.FirstName.Trim();
            employee.MiddleInitial = string.IsNullOrWhiteSpace(model.MiddleInitial)
                ? null
                : model.MiddleInitial.Trim();
            employee.LastName = model.LastName.Trim();
            employee.Street = model.Street.Trim();
            employee.City = model.City.Trim();
            employee.State = model.State.Trim();
            employee.Zip = model.Zip.Trim();

            string phone = model.PhoneNumber.Trim();

            if (employee.PhoneNumber != phone)
            {
                employee.PhoneNumber = phone;
                employee.PhoneNumberConfirmed = false;
            }

            var result = await _userManager.UpdateAsync(employee);

            if (!result.Succeeded)
            {
                ShowIdentityErrors(result);
                return View(model);
            }

            TempData["EmployeeMessage"] = "Employee profile updated.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ResetPassword(string? id)
        {
            var employee = await FindStaffAsync(id);

            if (employee == null)
            {
                return NotFound();
            }

            ViewBag.EmployeeName = employee.FullName;
            return View(new ResetPasswordViewModel { Id = employee.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            var employee = await FindStaffAsync(model.Id);

            if (employee == null)
            {
                return NotFound();
            }

            ViewBag.EmployeeName = employee.FullName;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string token = await _userManager.GeneratePasswordResetTokenAsync(employee);
            var result = await _userManager.ResetPasswordAsync(
                employee, token, model.NewPassword);

            if (!result.Succeeded)
            {
                ShowIdentityErrors(result);
                return View(model);
            }

            TempData["EmployeeMessage"] = "Staff password reset.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleActive(string? id, bool? isActive)
        {
            var employee = await FindStaffAsync(id);

            if (employee == null)
            {
                return NotFound();
            }

            if (isActive == null)
            {
                return BadRequest("Choose whether to terminate or rehire this staff member.");
            }

            if (!isActive.Value && employee.Id == _userManager.GetUserId(User))
            {
                TempData["EmployeeError"] = "You cannot terminate your own account.";
                return RedirectToAction(nameof(Index));
            }

            if (employee.IsActive != isActive.Value)
            {
                employee.IsActive = isActive.Value;

                // Updating the security stamp also saves the new status.
                var result = await _userManager.UpdateSecurityStampAsync(employee);

                if (!result.Succeeded)
                {
                    TempData["EmployeeError"] =
                        "The staff status could not be saved. Refresh and try again.";
                    return RedirectToAction(nameof(Index));
                }
            }

            TempData["EmployeeMessage"] = isActive.Value
                ? "Staff member rehired."
                : "Staff member terminated.";

            return RedirectToAction(nameof(Index));
        }

        private async Task<AppUser?> FindStaffAsync(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            var user = await _userManager.FindByIdAsync(id);

            if (user == null || await _userManager.IsInRoleAsync(user, "Customer"))
            {
                return null;
            }

            bool isStaff = await _userManager.IsInRoleAsync(user, "Employee")
                || await _userManager.IsInRoleAsync(user, "Admin");

            return isStaff ? user : null;
        }

        private void ShowIdentityErrors(IdentityResult result)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }
        }
    }
}