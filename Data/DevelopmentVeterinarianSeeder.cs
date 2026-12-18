using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinikTakip.Models;

namespace VeterinerKlinikTakip.Data;

public static class DevelopmentVeterinarianSeeder
{
    public static async Task SeedAsync(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IConfiguration configuration)
    {
        var idText = configuration["VeterinarianSeed:Id"];
        var email = configuration["VeterinarianSeed:Email"];
        var password = configuration["VeterinarianSeed:Password"];

        // Hesap oluşturma ayarları yoksa işlem yapma.
        if (string.IsNullOrWhiteSpace(idText) &&
            string.IsNullOrWhiteSpace(email) &&
            string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        if (!int.TryParse(idText, out var vetId) ||
            vetId <= 0 ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException(
                "Veteriner hesabı ayarları eksik veya geçersiz.");
        }

        await using var transaction =
            await context.Database.BeginTransactionAsync();

        var vet = await context.Veterinarians
            .FirstOrDefaultAsync(v => v.Id == vetId && v.IsActive);

        if (vet == null)
        {
            throw new InvalidOperationException(
                "Aktif veteriner kaydı bulunamadı.");
        }

        var user = await userManager.FindByEmailAsync(email);

        if (user != null && vet.ApplicationUserId != user.Id)
        {
            throw new InvalidOperationException(
                "Bu e-posta mevcut bir hesaba ait. Hesap otomatik bağlanmadı.");
        }

        if (user == null)
        {
            if (vet.ApplicationUserId != null)
            {
                throw new InvalidOperationException(
                    "Veteriner zaten başka bir hesaba bağlı.");
            }

            user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                FirstName = vet.FirstName,
                LastName = vet.LastName,
                EmailConfirmed = true
            };

            var createResult = await userManager.CreateAsync(
                user, password);

            if (!createResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(", ", createResult.Errors
                        .Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(user, "Veterinarian"))
        {
            var roleResult = await userManager.AddToRoleAsync(
                user, "Veterinarian");

            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    "Veteriner rolü atanamadı.");
            }
        }

        vet.ApplicationUserId = user.Id;

        await context.SaveChangesAsync();
        await transaction.CommitAsync();

        Console.WriteLine(
            $"Veteriner hesabı hazır: {vet.FullName}");
    }
}