using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Localization;
using BookingTables;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using BookingTables.Components;
using BookingTables.Components.Account;
using BookingTables.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<IdentityRedirectManager>();
builder.Services.AddScoped<AuthenticationStateProvider, IdentityRevalidatingAuthenticationStateProvider>();

builder.Services.AddAuthentication(options =>
    {
        options.DefaultScheme = IdentityConstants.ApplicationScheme;
        options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
    })
    .AddIdentityCookies();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
// The factory gives each interactive component its own short-lived context;
// it also registers ApplicationDbContext as scoped for Identity.
builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddIdentityCore<ApplicationUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = true;
        options.Stores.SchemaVersion = IdentitySchemaVersions.Version3;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>()
    .AddErrorDescriber<LocalizedIdentityErrorDescriber>()
    .AddSignInManager()
    .AddDefaultTokenProviders();

builder.Services.AddSingleton<IEmailSender<ApplicationUser>, IdentityNoOpEmailSender>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<BookingTables.Services.BookingService>();

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Roles.Admin, policy => policy.RequireRole(Roles.Admin));

var app = builder.Build();

await DbInitializer.InitializeAsync(app.Services);

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

// Language: the picker's cookie first, then the browser's language, else English.
app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture(Text.Cultures[0])
    .AddSupportedCultures(Text.Cultures)
    .AddSupportedUICultures(Text.Cultures));

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Add additional endpoints required by the Identity /Account Razor components.
app.MapAdditionalIdentityEndpoints();

// The language picker posts here: remember the language for a year, then go back to the page.
app.MapGet("/culture/set", (string? culture, string? redirectUri, HttpContext context) =>
{
    if (culture is not null && Text.Cultures.Contains(culture))
    {
        context.Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, HttpOnly = true, SameSite = SameSiteMode.Lax });
    }

    return BackTo(redirectUri);
});

// The account Theme page posts here: remember the theme for a year, then go back.
app.MapGet("/theme/set", (string? theme, string? redirectUri, HttpContext context) =>
{
    if (Themes.IsKnown(theme))
    {
        context.Response.Cookies.Append(Themes.CookieName, theme!,
            new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, HttpOnly = true, SameSite = SameSiteMode.Lax });
    }
    return BackTo(redirectUri);
});

app.Run();

// Only redirect within this site.
static IResult BackTo(string? redirectUri) =>
    Results.LocalRedirect(redirectUri is ['/', ..] && !redirectUri.StartsWith("//") && !redirectUri.StartsWith("/\\") ? redirectUri : "/");
