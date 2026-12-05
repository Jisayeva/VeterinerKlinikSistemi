using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikSistemi.Services;
using VeterinerKlinikSistemi.Models;

namespace VeterinerKlinikSistemi.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        private readonly ICurrentClinicService _currentClinicService;

        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options,
            ICurrentClinicService currentClinicService
        ) : base( options )
        {
            _currentClinicService = currentClinicService;
        }

        public DbSet<Clinic> Clinics => Set<Clinic>();
        public DbSet<ClinicMembership> ClinicMemberships => Set<ClinicMembership>();
        public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
        public DbSet<Service> Services => Set<Service>();
        public DbSet<Pet> Pets => Set<Pet>();
        public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
        public DbSet<Appointment> Appointments => Set<Appointment>();
        public DbSet<ExaminationRecord> ExaminationRecords => Set<ExaminationRecord>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            //Sadece kliniğe bağlı tablolar için
            builder.Entity<Service>()
                .HasQueryFilter(s => _currentClinicService.CurrentClinicId == null || s.ClinicId == _currentClinicService.CurrentClinicId);
            builder.Entity<Appointment>()
                .HasQueryFilter(a => _currentClinicService.CurrentClinicId == null || a.ClinicId == _currentClinicService.CurrentClinicId);
            builder.Entity<ExaminationRecord>()
                .HasQueryFilter(e => _currentClinicService.CurrentClinicId == null || e.ClinicId == _currentClinicService.CurrentClinicId);

            //Benzersiz Indeksler ve İlişki Kuralları
            builder.Entity<ClinicMembership>()
                .HasIndex(cm => new { cm.UserId, cm.ClinicId })
                .IsUnique();

            builder.Entity<Veterinarian>()
                .HasOne(v => v.User)
                .WithOne()
                .HasForeignKey<Veterinarian>(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Pet>()
                .HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
                .HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
               .HasOne(a => a.Veterinarian)
               .WithMany()
               .HasForeignKey(a => a.VeterinarianId)
               .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Appointment>()
               .HasOne(a => a.Service)
               .WithMany(s => s.Appointments)
               .HasForeignKey(a => a.ServiceId)
               .OnDelete(DeleteBehavior.Restrict);
        }

        //Yeni eklenen klinik kayıtlarına aktif ClinicId değerini otomatik atam
        public override Task<int>SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            var currentClinicId = _currentClinicService.CurrentClinicId;

            if(currentClinicId.HasValue)
            {
                foreach(var entry in ChangeTracker.Entries().Where(e => e.State == EntityState.Added))
                {
                    if (entry.Entity is Service services && services.ClinicId == 0)
                        services.ClinicId = currentClinicId.Value;

                    if (entry.Entity is Appointment appointment && appointment.ClinicId == 0)
                        appointment.ClinicId = currentClinicId.Value;

                    if (entry.Entity is ExaminationRecord record && record.ClinicId == 0)
                        record.ClinicId = currentClinicId.Value;
                }
            }

            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
