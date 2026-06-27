#nullable enable

using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Projet.Models;
using System.ComponentModel.DataAnnotations;
using Projet.Services.PanierService; 

namespace Projet.Areas.Identity.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<LoginModel> _logger;
        private readonly IEmailSender _emailSender;

        private const string ErrInvalid = "Compte invalide. Vérifiez votre identifiant ou mot de passe.";

        public LoginModel(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ILogger<LoginModel> logger,
            IEmailSender emailSender)
        {
            _signInManager = signInManager;
            _userManager = userManager;
            _logger = logger;
            _emailSender = emailSender;
        }

        public const string RoleClient = "Client";
        public const string RoleEmploye = "Employe";
        public const string RoleGerant = "Gerant";
        public static readonly string[] RolesDisponibles = new[] { RoleClient, RoleEmploye, RoleGerant };

        public class InputModel
        {
            [Required(ErrorMessage = "Le courriel est requis.")]
            [EmailAddress(ErrorMessage = "Format de courriel invalide.")]
            [Display(Name = "Courriel")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Le mot de passe est requis.")]
            [DataType(DataType.Password)]
            [Display(Name = "Mot de passe")]
            public string Password { get; set; } = string.Empty;

            [Display(Name = "Se souvenir de moi")]
            public bool RememberMe { get; set; }

            [Display(Name = "Rôle")]
            public string Role { get; set; } = string.Empty; 
        }

        [BindProperty] public InputModel Input { get; set; } = new();
        public IList<AuthenticationScheme> ExternalLogins { get; set; } = new List<AuthenticationScheme>();
        public string ReturnUrl { get; set; } = "/";

        public async Task OnGetAsync(string? returnUrl = null)
        {
            ReturnUrl = SanitizeReturnUrl(returnUrl);
            await HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);

            ExternalLogins =
                (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            if (!string.IsNullOrEmpty(Request.Query["returnToCheckout"]))
                returnUrl = "/Checkout/Index";

            ReturnUrl = SanitizeReturnUrl(returnUrl);

            ExternalLogins =
                (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();

            Input.Email = (Input.Email ?? string.Empty).Trim();
            Input.Role = (Input.Role ?? string.Empty).Trim();

            if (!ModelState.IsValid)
                return Page();

            try
            {
                var user = await _userManager.FindByEmailAsync(Input.Email);
                if (user is null)
                    return Fail(ErrInvalid);

                var claims = await _userManager.GetClaimsAsync(user);
                var isSeeded = claims.Any(c => c.Type == "seeded" && c.Value == "true");
                var isRegistered = claims.Any(c => c.Type == "registered" && c.Value == "true");
                var isEmploye = await _userManager.IsInRoleAsync(user, RoleEmploye);

                if (!(isSeeded || isRegistered || isEmploye))
                    return Fail(ErrInvalid);

                if (_userManager.Options.SignIn.RequireConfirmedAccount &&
                    !await _userManager.IsEmailConfirmedAsync(user))
                    return Fail("Votre courriel n’est pas confirmé. Vérifiez votre boîte courriel.");

                if (!string.IsNullOrWhiteSpace(Input.Role))
                {
                    var roleOk = RolesDisponibles.Contains(Input.Role)
                                 && await _userManager.IsInRoleAsync(user, Input.Role);
                    if (!roleOk)
                        return Fail(ErrInvalid);
                }

                var result = await _signInManager.PasswordSignInAsync(
                    user, Input.Password, Input.RememberMe, lockoutOnFailure: true);

                if (result.Succeeded)
                {
                    
                    var panierService =
                        HttpContext.RequestServices.GetRequiredService<IPanierService>();
                    await panierService.MergeAnonymousIntoUserAsync();

                    
                    if (!string.IsNullOrEmpty(Request.Query["returnToCheckout"]))
                        return LocalRedirect("/Checkout/Index");

                    
                    var mustChange =
                        claims.Any(c => c.Type == "must_change_password" && c.Value == "true");

                    if (mustChange)
                    {
                        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
                        var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

                        var resetUrl = Url.Page(
                            "/Account/ResetPassword",
                            pageHandler: null,
                            values: new { area = "Identity", code, email = user.Email },
                            protocol: Request.Scheme
                        ) ?? Url.Content("~/Identity/Account/ResetPassword");

                        TempData["FirstLoginMsg"] =
                            "Ce compte vient d’être créé. Vous pouvez modifier votre mot de passe maintenant :";
                        TempData["FirstLoginUrl"] = resetUrl;
                    }

                    _logger.LogInformation("Utilisateur {UserId} connecté.", user.Id);
                    return LocalRedirect(ReturnUrl);
                }

                if (result.RequiresTwoFactor)
                    return RedirectToPage("./LoginWith2fa",
                        new { ReturnUrl, RememberMe = Input.RememberMe });

                if (result.IsLockedOut)
                {
                    _logger.LogWarning("Compte verrouillé pour l'utilisateur {UserId}.", user?.Id);
                    return RedirectToPage("./Lockout");
                }

                return Fail(ErrInvalid);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erreur lors de la tentative de connexion.");
                return Fail(ErrInvalid);
            }
        }

        private IActionResult Fail(string message)
        {
            ModelState.AddModelError(string.Empty, message);
            return Page();
        }

        private string SanitizeReturnUrl(string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return returnUrl;
            return Url.Content("~/");
        }
    }
}
