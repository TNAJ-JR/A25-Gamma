// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable enable

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Projet.Data;
using Projet.Models;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text;

namespace Projet.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IUserStore<ApplicationUser> _userStore;
        private readonly IUserEmailStore<ApplicationUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        private readonly IEmailSender _emailSender;
        private readonly ApplicationDBContext _context;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            IUserStore<ApplicationUser> userStore,
            SignInManager<ApplicationUser> signInManager,
            ILogger<RegisterModel> logger,
            IEmailSender emailSender,
            ApplicationDBContext context)
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            _emailSender = emailSender;
            _context = context;
        }

        [BindProperty] public InputModel Input { get; set; } = new();
        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Veuillez entrer un nom.")]
            [StringLength(50)]
            public string Nom { get; set; } = string.Empty;

            [Required(ErrorMessage = "Veuillez entrer un prénom.")]
            [StringLength(50)]
            [Display(Name = "Prénom")]
            public string Prenom { get; set; } = string.Empty;

            [Required(ErrorMessage = "Veuillez entrer une adresse courriel.")]
            [EmailAddress(ErrorMessage = "Le format de l'adresse courriel est invalide.")]
            [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Le format de l'adresse courriel n'est pas valide.")]
            [Display(Name = "Adresse courriel")]
            public string Email { get; set; } = string.Empty;

            [Required(ErrorMessage = "Veuillez entrer un mot de passe.")]
            [StringLength(100, ErrorMessage = "Le mot de passe doit contenir entre 8 et 100 caractères", MinimumLength = 8)]
            [DataType(DataType.Password)]
            [Display(Name = "Mot de passe")]
            public string Password { get; set; } = string.Empty;

            [Required(ErrorMessage = "Veuillez confirmer le mot de passe.")]
            [DataType(DataType.Password)]
            [Display(Name = "Confirmation de mot de passe")]
            [Compare("Password", ErrorMessage = "Le mot de passe et la confirmation du mot de passe ne correspondent pas")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
        {
            ReturnUrl ??= Url.Content("~/");

            if (!ModelState.IsValid)
                return Page();

            var user = CreateUser();
            user.Nom = Input.Nom.Trim();
            user.Prenom = Input.Prenom.Trim();

            await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
            await _emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);

            var resultUser = await _userManager.CreateAsync(user, Input.Password);

            if (resultUser.Succeeded)
            {
                //Ajouter le rôle Client
                var resultRole = await _userManager.AddToRoleAsync(user, Roles.Client);

                //Créer l'enregistrement Client dans la table Clients
                var client = new Client
                {
                    UserId = user.Id,
                };
                _context.Clients.Add(client);
                await _context.SaveChangesAsync();
                _context.Commandes.Where(c => c.UserId == null && c.AdresseCourriel.ToLower() == Input.Email.Trim().ToLower())
                                 .ToList()
                                 .ForEach(c => c.UserId = user.Id);
                await _context.SaveChangesAsync();
                await _userManager.AddClaimAsync(user, new Claim("registered", "true"));

                if (resultRole.Succeeded)
                {
                    _logger.LogInformation("Nouvel utilisateur créé avec succès.");

                    var userId = await _userManager.GetUserIdAsync(user);
                    var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
                    code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

                    var callbackUrl = Url.Page(
                        "/Account/ConfirmEmail",
                        pageHandler: null,
                        values: new { area = "Identity", userId = userId, code = code, returnUrl = ReturnUrl },
                        protocol: Request.Scheme)!;



                    if (_userManager.Options.SignIn.RequireConfirmedAccount)
                    {

                        return RedirectToPage("RegisterConfirmation", new { email = Input.Email, returnUrl = ReturnUrl });
                    }
                    else
                    {
                        await _signInManager.SignInAsync(user, isPersistent: false);
                        return LocalRedirect(ReturnUrl);
                    }
                }

                foreach (var error in resultRole.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
            }
            else
            {
                foreach (var error in resultUser.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        private ApplicationUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<ApplicationUser>();
            }
            catch
            {
                throw new InvalidOperationException(
                    $"Impossible de créer une instance de '{nameof(ApplicationUser)}'. " +
                    $"Vérifie que '{nameof(ApplicationUser)}' n'est pas abstraite et possède un constructeur sans paramètres.");
            }
        }

        private IUserEmailStore<ApplicationUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("L’UI par défaut requiert un user store avec support email.");
            }
            return (IUserEmailStore<ApplicationUser>)_userStore;
        }
    }
}
