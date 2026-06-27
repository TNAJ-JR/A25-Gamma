#nullable enable
using System.Text;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;  
using Projet.Models;
using Projet.Services;

namespace Projet.Areas.Identity.Pages.Account
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IEmailSender _emailSender;
        private readonly IConfiguration _config;

        public ForgotPasswordModel(
            UserManager<ApplicationUser> userManager,
            IEmailSender emailSender,
            IConfiguration config)
        {
            _userManager = userManager;
            _emailSender = emailSender;
            _config = config;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Display(Name = "Adresse courriel")]
            [Required(ErrorMessage = "Veuillez entrer une adresse courriel")]
            [EmailAddress(ErrorMessage = "Format de courriel invalide")]
            public string Email { get; set; } = string.Empty;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid) return Page();

            var user = await _userManager.FindByEmailAsync(Input.Email);
            if (user == null)
            {
                return RedirectToPage("./ForgotPasswordConfirmation");
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            var code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));

            
            string? publicBase = _config["AppSettings:PublicUrl"]?.TrimEnd('/');
            string resetUrl;

            if (!string.IsNullOrWhiteSpace(publicBase))
            {
                resetUrl = $"{publicBase}/Identity/Account/ResetPassword?code={code}&email={Uri.EscapeDataString(user.Email!)}";
            }
            else
            {
                resetUrl = Url.Page(
                    "/Account/ResetPassword",
                    pageHandler: null,
                    values: new { area = "Identity", code, email = user.Email },
                    protocol: Request.Scheme
                )!;
            }

            _emailSender.Send(
                user.Email!,
                "Réinitialisation de mot de passe",
                $@"<p>Bonjour,</p>
                   <p>Vous avez demandé à réinitialiser votre mot de passe.</p>
                   <p><a href=""{resetUrl}"">Cliquez ici pour choisir un nouveau mot de passe</a></p>
                   <p>Si vous n'êtes pas à l'origine de cette demande, ignorez ce message.</p>"
            );

            return RedirectToPage("./ForgotPasswordConfirmation");
        }
    }
}
