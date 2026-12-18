using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Web.Models.Entities;

namespace VeterinerKlinik.Web.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicWorkingHour> ClinicWorkingHours => Set<ClinicWorkingHour>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Specialization> Specializations => Set<Specialization>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianSpecialization> VeterinarianSpecializations => Set<VeterinarianSpecialization>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<McpApiToken> McpApiTokens => Set<McpApiToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ClinicWorkingHour>(e =>
        {
            e.HasIndex(x => new { x.ClinicId, x.DayOfWeek }).IsUnique();
            e.HasOne(x => x.Clinic)
                .WithMany(c => c.WorkingHours)
                .HasForeignKey(x => x.ClinicId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Service>(e =>
        {
            e.Property(x => x.Price).HasColumnType("numeric(10,2)");
            e.HasIndex(x => new { x.ClinicId, x.IsActive })
                .HasDatabaseName("IX_Services_Clinic_Active");
            e.HasOne(x => x.Clinic)
                .WithMany(c => c.Services)
                .HasForeignKey(x => x.ClinicId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Specialization>(e =>
        {
            e.HasIndex(x => x.Name).IsUnique();
        });

        builder.Entity<Veterinarian>(e =>
        {
            e.HasIndex(x => x.UserId).IsUnique();
            e.HasOne(x => x.User)
                .WithOne(u => u.VeterinarianProfile)
                .HasForeignKey<Veterinarian>(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Clinic)
                .WithMany(c => c.Veterinarians)
                .HasForeignKey(x => x.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VeterinarianSpecialization>(e =>
        {
            e.HasKey(x => new { x.VeterinarianId, x.SpecializationId });
            e.HasOne(x => x.Veterinarian)
                .WithMany(v => v.Specializations)
                .HasForeignKey(x => x.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Specialization)
                .WithMany(s => s.VeterinarianSpecializations)
                .HasForeignKey(x => x.SpecializationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VeterinarianService>(e =>
        {
            e.HasKey(x => new { x.VeterinarianId, x.ServiceId });
            e.HasOne(x => x.Veterinarian)
                .WithMany(v => v.Services)
                .HasForeignKey(x => x.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Service)
                .WithMany(s => s.VeterinarianServices)
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VeterinarianAvailability>(e =>
        {
            e.HasIndex(x => new { x.VeterinarianId, x.DayOfWeek, x.IsAvailable })
                .HasDatabaseName("IX_VetAvailabilities_Vet_Day_Avail");
            e.HasOne(x => x.Veterinarian)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(x => x.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Pet>(e =>
        {
            e.Property(x => x.WeightKg).HasColumnType("numeric(6,2)");
            e.HasIndex(x => new { x.OwnerId, x.Name })
                .HasDatabaseName("IX_Pets_Owner_Name");
            e.HasIndex(x => x.Name)
                .HasDatabaseName("IX_Pets_Name");
            e.HasOne(x => x.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(x => x.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VaccinationRecord>(e =>
        {
            e.HasIndex(x => new { x.PetId, x.DateAdministered })
                .IsDescending(false, true)
                .HasDatabaseName("IX_Vaccinations_Pet_DateDesc");
            e.HasIndex(x => x.DateAdministered)
                .IsDescending()
                .HasDatabaseName("IX_Vaccinations_DateAdministered_Desc");
            e.HasIndex(x => x.NextDueDate)
                .HasDatabaseName("IX_Vaccinations_NextDueDate");
            e.HasOne(x => x.Pet)
                .WithMany(p => p.VaccinationRecords)
                .HasForeignKey(x => x.PetId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Veterinarian)
                .WithMany()
                .HasForeignKey(x => x.VeterinarianId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Appointment>(e =>
        {
            e.Property(x => x.StartDateTime).HasColumnType("timestamp without time zone");
            e.Property(x => x.EndDateTime).HasColumnType("timestamp without time zone");
            e.Property(x => x.Fee).HasColumnType("numeric(10,2)");

            e.HasIndex(x => new { x.VeterinarianId, x.Status, x.StartDateTime, x.EndDateTime })
                .HasDatabaseName("IX_Appointments_Vet_Status_TimeRange");
            e.HasIndex(x => new { x.PetId, x.StartDateTime })
                .IsDescending(false, true)
                .HasDatabaseName("IX_Appointments_Pet_StartDesc");
            e.HasIndex(x => new { x.Status, x.StartDateTime })
                .IsDescending(false, true)
                .HasDatabaseName("IX_Appointments_Status_StartDesc");
            e.HasIndex(x => x.StartDateTime)
                .IsDescending()
                .HasDatabaseName("IX_Appointments_StartDateTime_Desc");
            e.HasIndex(x => new { x.ServiceId, x.StartDateTime })
                .HasDatabaseName("IX_Appointments_Service_Start");

            e.HasOne(x => x.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(x => x.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            e.HasOne(x => x.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(x => x.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(x => x.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<McpApiToken>(e =>
        {
            e.HasIndex(x => x.TokenHash).IsUnique();
            e.HasIndex(x => new { x.UserId, x.CreatedAt })
                .IsDescending(false, true)
                .HasDatabaseName("IX_McpApiTokens_User_CreatedDesc");
            e.HasOne(x => x.User)
                .WithMany(u => u.McpApiTokens)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
