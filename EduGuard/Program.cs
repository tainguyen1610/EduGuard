using EduGuard.Data;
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
var connectionString = builder.Configuration.GetConnectionString("EduGuardDb")
    ?? throw new InvalidOperationException("Connection string 'EduGuardDb' is required.");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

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

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
