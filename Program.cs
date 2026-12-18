using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.AspNetCore;
using VeterinerKlinikTakip.Data;
using VeterinerKlinikTakip.Models;
using VeterinerKlinikTakip.Mcp;
using VeterinerKlinikTakip.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;
    options.User.RequireUniqueEmail = true;

    if (builder.Environment.IsDevelopment())
    {
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
    }
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews();
builder.Services.AddScoped<BookingSlotService>();
builder.Services.AddScoped<AppointmentBookingService>();
builder.Services.AddRazorPages();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ServiceQueryService>();

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<ClinicTools>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    var userManager = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    await IdentitySeeder.SeedRolesAndAdminAsync(
        roleManager,
        userManager,
        app.Configuration);

        if (app.Environment.IsDevelopment())
        {
            var db = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            await DevelopmentVeterinarianSeeder.SeedAsync(
                db,
                userManager,
                app.Configuration);
        }

}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages();

if (app.Environment.IsDevelopment())
{
    app.Use(async (context, next) =>
    {
        if (context.Request.Path.StartsWithSegments("/mcp-test"))
        {
            var expected = app.Configuration["Mcp:TestKey"];
            var provided = context.Request.Headers["X-MCP-Key"].ToString();

            bool local = context.Connection.RemoteIpAddress != null &&
                System.Net.IPAddress.IsLoopback(
                    context.Connection.RemoteIpAddress);

            bool valid = !string.IsNullOrWhiteSpace(expected) &&
                System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(
                    System.Text.Encoding.UTF8.GetBytes(expected),
                    System.Text.Encoding.UTF8.GetBytes(provided));

            if (!local || !valid)
            {
                context.Response.StatusCode = 401;
                return;
            }
        }

        await next();
    });
}

if (app.Environment.IsDevelopment())
{
    app.MapMcp("/mcp-test");
}
else
{
    app.MapMcp("/mcp")
        .RequireAuthorization(policy => policy.RequireRole("Admin"));
}

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();