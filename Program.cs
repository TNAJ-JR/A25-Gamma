using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Filters;
using Projet.Models;
using Projet.Services;
using Projet.Services.Commande;
using Projet.Services.Employe;
using Projet.Services.Inventaire;
using Projet.Services.Moderation;
using Projet.Services.PanierService;
using Projet.Services.Promotion;
using Projet.Services.Stripe;
using Stripe;

var builder = WebApplication.CreateBuilder(args);

var emailConfig = builder.Configuration
    .GetRequiredSection("EmailConfiguration")
    .Get<EmailConfiguration>();
builder.Services.AddSingleton(emailConfig!);
builder.Services.AddScoped<IEmailSender, EmailService>();
builder.Services.AddScoped<CarteImportService>();
builder.Services.AddScoped<PrixImportService>();
//builder.Services.AddHostedService<CarteAutoImportHostedService>();
builder.Services.AddHttpClient();
builder.Services.AddScoped<Projet.Services.CardService>();
builder.Services.AddScoped<IEmployeService, EmployeService>();
builder.Services.AddScoped<IModerationService, ModerationService>();
builder.Services.AddScoped<IInventaireQueryHelper, InventaireQueryHelper>();
builder.Services.AddScoped<IInventaireSearchService, InventaireSearchService>();
builder.Services.AddScoped<IInventaireCountService, InventaireCountService>();
builder.Services.AddScoped<IInventaireLookupService, InventaireLookupService>();
builder.Services.AddScoped<IInventaireQueryService, InventaireQueryService>();
builder.Services.AddScoped<IInventaireUpdateService, InventaireUpdateService>();
builder.Services.AddScoped<IInventaireService, InventaireService>();
builder.Services.AddScoped<IPanierService, PanierService>();
builder.Services.AddScoped<IStripeService, StripeService>();
builder.Services.AddScoped<ICommandeService, CommandeService>();
builder.Services.AddScoped<IPromotionService, PromotionService>();

builder.Services.AddHttpContextAccessor();
builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = 2L * 1024 * 1024 * 1024;
    options.Limits.KeepAliveTimeout = TimeSpan.FromMinutes(10);
    options.Limits.RequestHeadersTimeout = TimeSpan.FromMinutes(10);
});
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 2L * 1024 * 1024 * 1024;
});

var connectionString = builder.Configuration.GetConnectionString("ApplicationDBContextConnection")
    ?? throw new InvalidOperationException("Connection string 'ApplicationDBContextConnection' not found.");

builder.Services.AddDbContext<ApplicationDBContext>(options =>
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.CommandTimeout(300);
    }));

builder.Services
    .AddDefaultIdentity<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.User.RequireUniqueEmail = true;


    })
    .AddRoles<IdentityRole>()
    .AddErrorDescriber<CustomIdentityErrorDescriber>()
    .AddEntityFrameworkStores<ApplicationDBContext>()
    .AddDefaultTokenProviders();


builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = ".Projet.Auth";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;

    options.LoginPath = "/Identity/Account/Login";
    options.LogoutPath = "/Identity/Account/Logout";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";

    options.SlidingExpiration = true;
    options.ExpireTimeSpan = TimeSpan.FromHours(8);
});


builder.Services.Configure<SecurityStampValidatorOptions>(o =>
{
    o.ValidationInterval = TimeSpan.FromMinutes(30);
});
builder.Services.AddDistributedMemoryCache();
builder.Services.AddHttpContextAccessor();
builder.Services.AddSession(o =>
{
    o.Cookie.Name = ".Projet.Session";
    o.IdleTimeout = TimeSpan.FromHours(8);
    o.Cookie.HttpOnly = true;
    o.Cookie.IsEssential = true;
});

builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add<EffacerRechercheAvanceeFilter>();
});

builder.Services.AddRazorPages();
builder.Services.AddAuthorization();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.Use(async (context, next) =>
{
    await next();

    if (context.Response.StatusCode == 404 && !context.Response.HasStarted)
    {
        context.Request.Path = "/NotFound";
        await next();
    }
});

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

//Configuration de Stripe
StripeConfiguration.ApiKey = builder.Configuration.GetSection("StripeSettings:SecretKey").Get<string>();

app.UseSession();


app.UseAuthentication();
app.Use(async (context, next) =>
{
    if (context.User?.Identity?.IsAuthenticated == true &&
        !context.Request.Path.StartsWithSegments("/Identity/Account/Lockout"))
    {
        var userManager = context.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var signInManager = context.RequestServices.GetRequiredService<SignInManager<ApplicationUser>>();

        var user = await userManager.GetUserAsync(context.User);
        if (user != null)
        {
            var lockoutEnd = await userManager.GetLockoutEndDateAsync(user);

            if (lockoutEnd.HasValue && lockoutEnd.Value > DateTimeOffset.UtcNow)
            {
                await signInManager.SignOutAsync();

                context.Response.Redirect("/Identity/Account/Lockout");
                return;
            }
        }
    }

    await next();
});
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();


using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDBContext>();
        context.Database.Migrate();

        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        await RolesIntializer.InitializeAsync(userManager, roleManager, context);
        if (app.Environment.IsDevelopment())
        {
            //Si nous sommes dans dev, des utilisateurs tests sont cr�er pour aider le test
            await RolesIntializer.CreateTestUsers(userManager, context);
        }
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Erreur en configurant la BD");
    }
}

app.Run();
