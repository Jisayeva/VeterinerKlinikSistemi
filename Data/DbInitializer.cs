using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Data;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Data
{
    public class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            using var scope = serviceProvider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
            var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var env = scope.ServiceProvider.GetRequiredService<IWebHostEnvironment>();

            // Sadece gelistirme ortaminda otomatik migration uygular
            if (env.IsDevelopment())
            {
                await context.Database.MigrateAsync();
            }

            // Rolleri olusturur
            await SeedRolesAsync(roleManager);

            // Varsayilan klinigi olusturur
            var clinic = await SeedDefaultClinicAsync(context);

            // Klinige özel örnek hizmetleri olusturur
            await SeedServicesAsync(context, clinic.Id);

            // Demo sifrelerini yapilandirmadan okur
            var adminPassword = configuration["SeedSettings:AdminPassword"] ?? "sau";
            var vetPassword = configuration["SeedSettings:VetPassword"] ?? "Vet123";
            var memberPassword = configuration["SeedSettings:MemberPassword"] ?? "Member123";

            // Admin Hesabi ve Klinik Uyeligi
            var adminUser = await EnsureUserAsync(
                userManager,
                email: "b241210563@sakarya.edu.tr",
                firstName: "Sistem",
                lastName: "Yoneticisi",
                phoneNumber: "05550000000",
                password: adminPassword,
                systemRoles: new[] { "SuperAdmin", "ClinicAdmin" }
                );

            await EnsureClinicMembershipAsync(context, adminUser.Id, clinic.Id, ClinicRole.ClinicAdmin);

            // Veteriner Hesabi, Veterinerin Kaydi ve Klinik Uyeligi
            var vetUser = await EnsureUserAsync(
                userManager,
                email: "vet@veteriner.com",
                firstName: "Hasan",
                lastName: "Ali",
                phoneNumber: "05550000001",
                password: vetPassword,
                systemRoles: new[] {"Veterinarian"}
                );

            await EnsureClinicMembershipAsync(
                context,
                vetUser.Id,
                clinic.Id,
                ClinicRole.Veterinarian,
                workStart: new TimeSpan(9, 0, 0),
                workEnd: new TimeSpan(18, 0, 0)
                );

            await EnsureVeterinarianProfileAsync(context, vetUser.Id, "Cerrahi ve İç Hastalıkları", "TR-VET-5401");

            // Member (Hayvan Sahibi) Hesabi
            await EnsureUserAsync(
                userManager,
                email: "uye@veteriner.com",
                firstName: "Asude",
                lastName: "Elif",
                phoneNumber: "05550000002",
                password: memberPassword,
                systemRoles: new[] {"Member"}
            );
        }

        private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
        {
            string[] roles = {"SuperAdmin", "ClinicAdmin", "Veterinarian", "Member"};
            foreach(var  role in roles)
            {
                if(!await roleManager.RoleExistsAsync(role))
                {
                    var result = await roleManager.CreateAsync(new IdentityRole(role));
                    if (!result.Succeeded)
                    {
                        var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                        throw new Exception($"Rol oluşturulamadı ({role}): {errors}");
                    }
                }
            }
        }

        private static async Task<Clinic> SeedDefaultClinicAsync(ApplicationDbContext context)
        {
            var clinic = await context.Clinics.FirstOrDefaultAsync();
            if(clinic == null)
            {
                clinic = new Clinic
                {
                    Name = "Merkez Veteriner Kliniği",
                    Address = "Serdivan / Sakarya",
                    PhoneNumber = "02654441516",
                    IsActive = true
                };
                context.Clinics.Add(clinic);
                await context.SaveChangesAsync();
            }
            return clinic;
        }

        private static async Task SeedServicesAsync(ApplicationDbContext context, int clinicId)
        {
            bool hasServices = await context.Services
                .IgnoreQueryFilters()
                .AnyAsync(s => s.ClinicId == clinicId);

            if (!hasServices)
            {
                context.Services.AddRange(
                    new Service { ClinicId = clinicId, Name = "Genel Muayene", Price = 500, DurationMinutes = 30 },
                    new Service { ClinicId = clinicId, Name = "Karma Aşı Uygulaması", Price = 750, DurationMinutes = 20 },
                    new Service { ClinicId = clinicId, Name = "Diş Bakımı ve Temizliği", Price = 1200, DurationMinutes = 45 }
                );
                await context.SaveChangesAsync();
            }
        }

        private static async Task<ApplicationUser> EnsureUserAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string firstName,
            string lastName,
            string phoneNumber,
            string password,
            string[] systemRoles)
        {
            var user = await userManager.FindByEmailAsync( email );
            if(user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FirstName = firstName,
                    LastName = lastName,
                    PhoneNumber = phoneNumber,
                    EmailConfirmed = true
                };

                var createResult = await userManager.CreateAsync( user, password );
                if (!createResult.Succeeded)
                {
                    var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
                    throw new Exception($"Kullanıcı oluşturulamadı ({email}): {errors}");
                }
            }

            // Kullanici zaten varsa bile eksik rolleri tamamlar
            foreach (var role in systemRoles)
            {
                if(!await userManager.IsInRoleAsync(user, role))
                {
                    var roleResult = await userManager.AddToRoleAsync(user, role);
                    if (!roleResult.Succeeded)
                    {
                        var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
                        throw new Exception($"Rol atanamadı ({email} -> {role}): {errors}");
                    }
                }
            }

            return user;
        }

        private static async Task EnsureClinicMembershipAsync(
            ApplicationDbContext context,
            string userId,
            int clinicId,
            ClinicRole clinicRole,
            TimeSpan? workStart = null,
            TimeSpan? workEnd = null)
        {
            var exists = await context.ClinicMemberships
                .IgnoreQueryFilters()
                .AnyAsync(cm => cm.UserId == userId && cm.ClinicId == clinicId);
            if (!exists)
            {
                context.ClinicMemberships.Add(new ClinicMembership
                {
                    UserId = userId,
                    ClinicId = clinicId,
                    Role = clinicRole,
                    WorkStartTime = workStart ?? new TimeSpan(9, 0, 0),
                    WorkEndTime = workEnd ?? new TimeSpan(18, 0, 0),
                    IsActive = true
                });
                await context.SaveChangesAsync();
            }
        }    
        private static async Task EnsureVeterinarianProfileAsync(
            ApplicationDbContext context,
            string userId,
            string specialization,
            string licenseNumber)
        {
            var exists = await context.Veterinarians
            .IgnoreQueryFilters()
            .AnyAsync(v => v.UserId == userId);

            if (!exists)
            {
                context.Veterinarians.Add(new Veterinarian
                {
                    UserId = userId,
                    Specialization = specialization,
                    LicenseNumber = licenseNumber
                });
                await context.SaveChangesAsync();

            }
        }
    }
}
