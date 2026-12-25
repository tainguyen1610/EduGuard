using EduGuard.Data;
using EduGuard.Models;
using EduGuard.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

const string seedArgument = "--seed-demo";
var seedRequested = args.Contains(seedArgument, StringComparer.Ordinal);
var builder = WebApplication.CreateBuilder(args.Where(argument => argument != seedArgument).ToArray());

if (seedRequested && (!builder.Environment.IsDevelopment()
    || !builder.Configuration.GetValue<bool>("DemoSeed:Enabled")))
{
    Console.Error.WriteLine("Demo seeding requires Development and DemoSeed:Enabled=true.");
    Environment.ExitCode = 1;
    return;
}

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<RiskAssessmentService>();
builder.Services.AddSingleton<RecommendationService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<IPasswordHasher<Account>, PasswordHasher<Account>>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "__Host-EduGuard.Auth";
        options.Cookie.Path = "/";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = false;
    });
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
var connectionString = builder.Configuration.GetConnectionString("EduGuardDb")
    ?? throw new InvalidOperationException("Connection string 'EduGuardDb' is required.");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddScoped<ConsultationService>();

var app = builder.Build();

if (seedRequested)
{
    await using (app)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await DemoDataSeeder.SeedAsync(db, app.Logger, app.Lifetime.ApplicationStopping);
    }

    return;
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
