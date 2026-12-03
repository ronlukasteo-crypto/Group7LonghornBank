using System;
using System.Linq;
using System.Threading.Tasks;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace Group7LonghornBank.Controllers
{
    [Authorize(Roles = "Employee,Admin")]
    public class CustomersController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly AppDbContext _context;

        public CustomersController(UserManager<AppUser> userManager, AppDbContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? search)
        {
            string searchText = search?.Trim() ?? "";
            ViewBag.Search = searchText;

            var customers = await _userManager.GetUsersInRoleAsync("Customer");
            var results = customers
                .Where(customer =>
                    searchText.Length == 0 ||
                    customer.FullName.Contains(searchText, StringComparison.OrdinalIgnoreCase) ||
                    customer.Email?.Contains(searchText, StringComparison.OrdinalIgnoreCase) == true)
                .OrderBy(customer => customer.LastName)
                .ThenBy(customer => customer.FirstName)
                .ToList();

            return View(results);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string? id)
        {
            var customer = await FindCustomerAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            await _context.Entry(customer)
                .Collection(user => user.Accounts)
                .LoadAsync();

            return View(customer);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string? id)
        {
            var customer = await FindCustomerAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            return View(new CustomerEditViewModel
            {
                Id = customer.Id,
                FirstName = customer.FirstName,
                MiddleInitial = customer.MiddleInitial,
                LastName = customer.LastName,
                Street = customer.Street,
                City = customer.City,
                State = customer.State,
                Zip = customer.Zip,
                PhoneNumber = customer.PhoneNumber ?? ""
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(CustomerEditViewModel model)
        {
            var customer = await FindCustomerAsync(model.Id);

            if (customer == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            customer.FirstName = model.FirstName.Trim();
            customer.MiddleInitial = string.IsNullOrWhiteSpace(model.MiddleInitial)
                ? null
                : model.MiddleInitial.Trim();
            customer.LastName = model.LastName.Trim();
            customer.Street = model.Street.Trim();
            customer.City = model.City.Trim();
            customer.State = model.State.Trim();
            customer.Zip = model.Zip.Trim();

            string phone = model.PhoneNumber.Trim();

            if (customer.PhoneNumber != phone)
            {
                customer.PhoneNumber = phone;
                customer.PhoneNumberConfirmed = false;
            }

            var result = await _userManager.UpdateAsync(customer);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            TempData["CustomerMessage"] = "Customer profile updated.";
            return RedirectToAction(nameof(Details), new { id = customer.Id });
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(string? id)
        {
            var customer = await FindCustomerAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            ViewBag.CustomerName = customer.FullName;
            return View(new ResetPasswordViewModel { Id = customer.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            var customer = await FindCustomerAsync(model.Id);

            if (customer == null)
            {
                return NotFound();
            }

            ViewBag.CustomerName = customer.FullName;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            string token = await _userManager.GeneratePasswordResetTokenAsync(customer);
            var result = await _userManager.ResetPasswordAsync(
                customer, token, model.NewPassword);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }

                return View(model);
            }

            TempData["CustomerMessage"] = "Customer password reset.";
            return RedirectToAction(nameof(Details), new { id = customer.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(string? id, bool? isActive)
        {
            var customer = await FindCustomerAsync(id);

            if (customer == null)
            {
                return NotFound();
            }

            if (isActive == null)
            {
                return BadRequest("Choose whether to enable or disable the customer.");
            }

            if (customer.IsActive != isActive.Value)
            {
                customer.IsActive = isActive.Value;

                var result = await _userManager.UpdateAsync(customer);

                if (!result.Succeeded)
                {
                    TempData["CustomerError"] =
                        "The customer status could not be saved. Refresh and try again.";
                    return RedirectToAction(nameof(Details), new { id = customer.Id });
                }
            }

            TempData["CustomerMessage"] = isActive.Value
                ? "Customer enabled."
                : "Customer disabled.";

            return RedirectToAction(nameof(Details), new { id = customer.Id });
        }

        private async Task<AppUser?> FindCustomerAsync(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return null;
            }

            var customer = await _userManager.FindByIdAsync(id);

            if (customer == null || !await _userManager.IsInRoleAsync(customer, "Customer"))
            {
                return null;
            }

            return customer;
        }
    }
}