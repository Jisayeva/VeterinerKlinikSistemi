using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.AspNetCore;
using ModelContextProtocol.Server;
using VeterinerKlinikSistemi.Data;
using VeterinerKlinikSistemi.Mcp;
using VeterinerKlinikSistemi.Models;
using VeterinerKlinikSistemi.Services;

var builder = WebApplication.CreateBuilder(args);

// PostgreSql Baglantisi (secrets.json icindeki DefaultConnection'i okur)
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(connectionString));

// Identity (Kullanici ve Rol Yonetimi)
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = false;
    options.Password.RequiredLength = 3;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredUniqueChars = 1;
    options.Password.RequireLowercase = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>()
.AddDefaultTokenProviders();

// Giris yapmamis kullanicilarin yonlendirilecegi sayfa
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

// Coklu klinik baglam servisi
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentClinicService, CurrentClinicService>();

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddScoped<ClinicQueryService>();
builder.Services.AddScoped<AppointmentService>();


builder.Services
    .AddMcpServer()
    .WithHttpTransport(options =>
    {
        options.SessionMode = HttpServerSessionMode.Stateless;
    })
    .WithTools<ClinicMcpTools>();

var app = builder.Build();
await DbInitializer.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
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

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapMcp("/mcp").RequireAuthorization();

app.Run();
