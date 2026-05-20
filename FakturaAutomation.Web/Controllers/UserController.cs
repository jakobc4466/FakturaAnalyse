using FakturaAutomation.Application.Features.Users;
using FakturaAutomation.Web.Models;
using Microsoft.AspNetCore.Mvc;

// Umut
namespace FakturaAutomation.Web.Controllers
{
    /// <summary>
    /// Represents UserController.
    /// </summary>
    public class UserController : Controller
    {
        private readonly UserAccountService _userAccountService;
        public UserController(UserAccountService userAccountService)
        {
            _userAccountService = userAccountService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Authenticate(UserLoginModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return View("Login", model);
            }

            var isAuthenticated = await _userAccountService.AuthenticateAsync(model.Username, model.Password, ct);
            if (isAuthenticated)
            {
                return RedirectToAction("Index", "Dashboard");
            }
            else
            {
                ModelState.AddModelError(string.Empty, "Ugyldigt brugernavn eller adgangskode.");
                return View("Login");
            }
        }

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateUsers(UserRegistrationModel model, CancellationToken ct)
        {
            if (!ModelState.IsValid)
            {
                return View("Register", model);
            }

            await _userAccountService.RegisterAsync(model.Username, model.Password, ct);

            return RedirectToAction("Index", "Dashboard");
        }
    }
}
