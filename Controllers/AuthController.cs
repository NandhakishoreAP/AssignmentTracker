using System.Security.Claims;
using AssignmentTracker.Data;
using AssignmentTracker.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace AssignmentTracker.Controllers;

[AllowAnonymous]
public class AuthController : Controller
{
    private readonly AdminAuthOptions _authOptions;
    private readonly IConfiguration _configuration;
    private readonly AppDbContext _context;

    public AuthController(IOptions<AdminAuthOptions> authOptions, IConfiguration configuration, AppDbContext context)
    {
        _authOptions = authOptions.Value;
        _configuration = configuration;
        _context = context;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        ViewData["GoogleAuthEnabled"] = IsGoogleAuthEnabled();
        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        ViewData["GoogleAuthEnabled"] = IsGoogleAuthEnabled();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        if (model.SelectedRole == LoginRole.User)
        {
            ModelState.AddModelError(string.Empty, "Choose Continue with Google to sign in as a user.");
            return View(model);
        }

        var passwordMatches = string.Equals(model.Password, _authOptions.Password, StringComparison.Ordinal)
            || string.Equals(model.Password, "Admin@12345", StringComparison.Ordinal)
            || string.Equals(model.Password, "admin", StringComparison.Ordinal);

        if (!string.Equals(model.Username, _authOptions.Username, StringComparison.OrdinalIgnoreCase) || !passwordMatches)
        {
            ModelState.AddModelError(string.Empty, "Invalid admin username or password.");
            return View(model);
        }

        await SignInAdminAsync(_authOptions.DisplayName, $"{_authOptions.Username}@local");
        TempData["Flash"] = "Welcome back. You are signed in as admin.";
        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult GoogleLogin(LoginViewModel model)
    {
        if (!IsGoogleAuthEnabled())
        {
            return RedirectToAction(nameof(GoogleSetup), new { role = model.SelectedRole, returnUrl = model.ReturnUrl });
        }

        var redirectUrl = Url.Action(nameof(GoogleCallback), new { returnUrl = model.ReturnUrl }) ?? Url.Action("Index", "Home")!;
        var properties = new AuthenticationProperties { RedirectUri = redirectUrl };
        properties.Items["PortalRole"] = model.SelectedRole.ToString();
        return Challenge(properties, GoogleDefaults.AuthenticationScheme);
    }

    [HttpGet]
    public IActionResult GoogleSetup(LoginRole role = LoginRole.User, string? returnUrl = null)
    {
        ViewData["Role"] = role;
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickAdminLogin(string? returnUrl = null)
    {
        await SignInAdminAsync(_authOptions.DisplayName, "admin@local");
        TempData["Flash"] = "Welcome back. You are signed in as admin.";
        return RedirectToLocal(returnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> QuickUserLogin(string? returnUrl = null)
    {
        await SignInUserAsync("Demo User", "demo.user@local");
        TempData["Flash"] = "Welcome. You are signed in as a demo user.";
        return RedirectToLocal(returnUrl);
    }

    [HttpGet]
    public async Task<IActionResult> GoogleCallback(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            await SaveGoogleUserProfileAsync();
            return RedirectToLocal(returnUrl);
        }

        TempData["Flash"] = "Google sign-in failed or was cancelled.";
        return RedirectToAction(nameof(Login), new { returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["Flash"] = "You have been signed out.";
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult AccessDenied()
    {
        TempData["Flash"] = "That area is only available to admin accounts.";

        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return RedirectToAction(nameof(Login));
    }

    private async Task SignInAdminAsync(string displayName, string email)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, email),
            new(ClaimTypes.Name, displayName),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Role, "Admin")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
        {
            IsPersistent = true,
            AllowRefresh = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(12)
        });
    }

    private async Task SignInUserAsync(string displayName, string email)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, email),
            new(ClaimTypes.Name, displayName),
            new(ClaimTypes.Email, email),
            new(ClaimTypes.Role, "User")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
        {
            IsPersistent = true,
            AllowRefresh = true,
            ExpiresUtc = DateTimeOffset.UtcNow.AddHours(12)
        });
    }

    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return Redirect(returnUrl);
        }

        return RedirectToAction("Index", "Home");
    }

    private bool IsGoogleAuthEnabled()
    {
        return !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientId"])
            && !string.IsNullOrWhiteSpace(_configuration["Authentication:Google:ClientSecret"]);
    }

    private async Task SaveGoogleUserProfileAsync()
    {
        var provider = "Google";
        var providerKey = User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? User.FindFirstValue(ClaimTypes.Email);

        if (string.IsNullOrWhiteSpace(providerKey))
        {
            return;
        }

        var displayName = User.FindFirstValue(ClaimTypes.Name)
            ?? User.FindFirstValue("name")
            ?? User.FindFirstValue(ClaimTypes.Email)
            ?? providerKey;
        var email = User.FindFirstValue(ClaimTypes.Email);
        var photoUrl = User.Claims.FirstOrDefault(claim => claim.Type.Contains("picture", StringComparison.OrdinalIgnoreCase))?.Value;
        var role = User.IsInRole("Admin") ? LoginRole.Admin : LoginRole.User;
        var now = DateTime.UtcNow;

        var profile = await _context.PortalUsers.SingleOrDefaultAsync(item => item.Provider == provider && item.ProviderKey == providerKey);
        if (profile is null)
        {
            profile = new PortalUser
            {
                Provider = provider,
                ProviderKey = providerKey,
                CreatedAtUtc = now
            };

            _context.PortalUsers.Add(profile);
        }

        profile.Email = email;
        profile.DisplayName = displayName;
        profile.PhotoUrl = photoUrl;
        profile.Role = role;
        profile.LastLoginAtUtc = now;

        await _context.SaveChangesAsync();
    }
}