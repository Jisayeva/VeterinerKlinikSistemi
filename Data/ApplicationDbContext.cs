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
        ) : base(options)
        {
            _currentClinicService = currentClinicService;
        }

        // Veritabani tablolari (ApplicationUser, IdentityDbConstext tarafindan otomatik yonetilir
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

            // Coklu klinik izolasyonu: Personel yalnizca kendi kliniginin verilerini gorur.
            // SuperAdmin tum verilere erisebilir; Pet ve Vaccination ise klinik bagimsizdir.
            builder.Entity<Service>()
                .HasQueryFilter(s => _currentClinicService.IsSuperAdmin ||
                    (_currentClinicService.CurrentClinicId != null && s.ClinicId == _currentClinicService.CurrentClinicId));
            builder.Entity<Appointment>()
                .HasQueryFilter(a => _currentClinicService.IsSuperAdmin ||
                    (_currentClinicService.CurrentClinicId != null && a.ClinicId == _currentClinicService.CurrentClinicId));
            builder.Entity<ExaminationRecord>()
                .HasQueryFilter(e => _currentClinicService.IsSuperAdmin ||
                (_currentClinicService.CurrentClinicId != null && e.ClinicId == _currentClinicService.CurrentClinicId));

            
            builder.Entity<ClinicMembership>()
                .HasIndex(cm => new { cm.UserId, cm.ClinicId })
                .IsUnique();

            // Her randevuya en fazla bir muayene kaydi girilebilir ( 1-1 iliski)
            builder.Entity<ExaminationRecord>()
                .HasOne(e => e.Appointment)
                .WithOne(a => a.ExaminationRecord)
                .HasForeignKey<ExaminationRecord>(e => e.AppointmentId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ExaminationRecord>()
                .HasIndex(e => e.AppointmentId)
                .IsUnique();

            // Her veteriner profili tek bir kullanici hesabina baglidir (1-1 iliski)
            builder.Entity<Veterinarian>()
                .HasOne(v => v.User)
                .WithOne()
                .HasForeignKey<Veterinarian>(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Tablo iliskileri ve silme kisitlamalari  (zincirleme veri kaybini onler)
            builder.Entity<ClinicMembership>()
               .HasOne(cm => cm.User)
               .WithMany(u => u.ClinicMemberships)
               .HasForeignKey(cm => cm.UserId)
               .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<ClinicMembership>()
                .HasOne(cm => cm.Clinic)
                .WithMany()
                .HasForeignKey(cm => cm.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Service>()
                .HasOne(s => s.Clinic)
                .WithMany()
                .HasForeignKey(s => s.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Pet>()
                .HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Vaccination>()
                .HasOne(v => v.Pet)
                .WithMany(p => p.Vaccinations)
                .HasForeignKey(v => v.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            // Kilinik silinse bile hayvanin aşı  gecmisi korunur, yalnizca klinik alani boşalır
            builder.Entity<Vaccination>()
                .HasOne(v => v.Clinic)
                .WithMany()
                .HasForeignKey(v => v.ClinicId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Entity<Appointment>()
                .HasOne(a => a.Clinic)
                .WithMany()
                .HasForeignKey(a => a.ClinicId)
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

        public override int SaveChanges()
        {
            ApplyClinicSecurity();
            return base.SaveChanges();
        }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            ApplyClinicSecurity();
            return base.SaveChangesAsync(cancellationToken);
        }

        private void ApplyClinicSecurity()
        {
            var currentClinicId = _currentClinicService.CurrentClinicId;

            if (!currentClinicId.HasValue)
                return;

            foreach (var entry in ChangeTracker.Entries().Where(e => e.State == EntityState.Added))
            {
                if (entry.Entity is Service services)
                    services.ClinicId = currentClinicId.Value;

                if (entry.Entity is Appointment appointment)
                    appointment.ClinicId = currentClinicId.Value;

                if (entry.Entity is ExaminationRecord record)
                    record.ClinicId = currentClinicId.Value;
            }
        }
    }
}
