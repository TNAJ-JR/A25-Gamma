// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models;

namespace Projet.Areas.Identity.Pages.Account.Manage
{
    [Authorize(Roles = Roles.Client)]
    public class AdressesModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDBContext _context;
        public AdressesModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDBContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public IEnumerable<Adresse> Adresses { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [TempData]
        public string StatusMessage { get; set; }

        //Chargement des adresses pour l'utilisateur connecté
        private async Task LoadAsync(ApplicationUser user)
        {
            var client = await _context.Clients
                .Include(c => c.Adresses)
                    .ThenInclude(a => a.Pays)
                .Include(c => c.Adresses)
                    .ThenInclude(a => a.Province)
                .FirstOrDefaultAsync(c => c.UserId == user.Id);

            Adresses = client?.Adresses ?? Enumerable.Empty<Adresse>();
        }

        // GET : /Manage/Adresses
        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Impossible de charger cet utilisateur");
            }

            await LoadAsync(user);
            return Page();
        }

        // GET : /Manage/Adresses?adresseId=...
        public async Task<IActionResult> OnGetDeleteAdresseAsync(int? adresseId)
        {
            if (adresseId == null)
            {
                return BadRequest();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound("Impossible de charger cet utilisateur");
            }

            var client = await _context.Clients
                .Include(c => c.Adresses)
                .FirstOrDefaultAsync(c => c.UserId == user.Id);
            if (client == null)
            {
                return NotFound("Impossible de trouver le client correspondant.");
            }

            var adresse = client.Adresses.FirstOrDefault(a => a.Id == adresseId);
            if (adresse == null)
            {
                return NotFound("Cette adresse n'existe pas ou n'appartient pas à cet utilisateur.");
            }

            _context.Adresses.Remove(adresse);
            await _context.SaveChangesAsync();
            await LoadAsync(user);

            StatusMessage = "Adresse supprimée avec succès.";
            return RedirectToPage("Index");
        }
            
        //public async Task<IActionResult> OnPostChangeEmailAsync()
        //{
        //    var user = await _userManager.GetUserAsync(User);
        //    if (user == null)
        //    {
        //        return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        //    }

        //    if (!ModelState.IsValid)
        //    {
        //        Load(user);
        //        return Page();
        //    }

        //    var email = await _userManager.GetEmailAsync(user);
        //    if (Input.NewEmail != email)
        //    {
        //        var userId = await _userManager.GetUserIdAsync(user);
        //        var code = await _userManager.GenerateChangeEmailTokenAsync(user, Input.NewEmail);
        //        code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        //        var callbackUrl = Url.Page(
        //            "/Account/ConfirmEmailChange",
        //            pageHandler: null,
        //            values: new { area = "Identity", userId = userId, email = Input.NewEmail, code = code },
        //            protocol: Request.Scheme);
        //        await _emailSender.SendEmailAsync(
        //            Input.NewEmail,
        //            "Confirm your email",
        //            $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");

        //        StatusMessage = "Confirmation link to change email sent. Please check your email.";
        //        return RedirectToPage();
        //    }

        //    StatusMessage = "Your email is unchanged.";
        //    return RedirectToPage();
        //}

        //public async Task<IActionResult> OnPostSendVerificationEmailAsync()
        //{
        //    var user = await _userManager.GetUserAsync(User);
        //    if (user == null)
        //    {
        //        return NotFound($"Unable to load user with ID '{_userManager.GetUserId(User)}'.");
        //    }

        //    if (!ModelState.IsValid)
        //    {
        //        Load(user);
        //        return Page();
        //    }

        //    var userId = await _userManager.GetUserIdAsync(user);
        //    var email = await _userManager.GetEmailAsync(user);
        //    var code = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        //    code = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));
        //    var callbackUrl = Url.Page(
        //        "/Account/ConfirmEmail",
        //        pageHandler: null,
        //        values: new { area = "Identity", userId = userId, code = code },
        //        protocol: Request.Scheme);
        //    await _emailSender.SendEmailAsync(
        //        email,
        //        "Confirm your email",
        //        $"Please confirm your account by <a href='{HtmlEncoder.Default.Encode(callbackUrl)}'>clicking here</a>.");

        //    StatusMessage = "Verification email sent. Please check your email.";
        //    return RedirectToPage();
        //}
    }
}
