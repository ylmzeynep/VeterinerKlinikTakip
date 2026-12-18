using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikTakip.Models;

namespace VeterinerKlinikTakip.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public DbSet<Pet> Pets { get; set; }
    public DbSet<Veterinarian> Veterinarians { get; set; }
    public DbSet<Service> Services { get; set; }
    public DbSet<Appointment> Appointments { get; set; }
    public DbSet<VaccinationRecord> VaccinationRecords { get; set; }
    public DbSet<Clinic> Clinics { get; set; }
    public DbSet<ClinicWorkingHour> ClinicWorkingHours { get; set; }
    public DbSet<VeterinarianWorkingHour> VeterinarianWorkingHours { get; set; }

    public ApplicationDbContext(
        DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Pet>()
            .Property(pet => pet.WeightKg)
            .IsRequired(false);

        modelBuilder.Entity<ClinicWorkingHour>()
            .HasIndex(hour => new { hour.ClinicId, hour.DayOfWeek })
            .IsUnique();

        modelBuilder.Entity<VeterinarianWorkingHour>()
            .HasIndex(hour => new
            {
                hour.VeterinarianId,
                hour.DayOfWeek
            })
            .IsUnique();

        modelBuilder.Entity<Service>()
            .HasOne(service => service.Clinic)
            .WithMany(clinic => clinic.Services)
            .HasForeignKey(service => service.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Veterinarian>()
            .HasOne(veterinarian => veterinarian.Clinic)
            .WithMany(clinic => clinic.Veterinarians)
            .HasForeignKey(veterinarian => veterinarian.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        // Veteriner ve giriş hesabı arasındaki ilişki
        modelBuilder.Entity<Veterinarian>()
            .HasOne(veterinarian => veterinarian.ApplicationUser)
            .WithOne()
            .HasForeignKey<Veterinarian>(
                veterinarian => veterinarian.ApplicationUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .HasOne(appointment => appointment.Clinic)
            .WithMany(clinic => clinic.Appointments)
            .HasForeignKey(appointment => appointment.ClinicId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .HasOne(appointment => appointment.Service)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .HasOne(appointment => appointment.Veterinarian)
            .WithMany()
            .OnDelete(DeleteBehavior.Restrict);
    }
}