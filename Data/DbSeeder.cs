using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models;

namespace VetClinicSystem.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await context.Database.MigrateAsync();

        string[] roles = ["Admin", "Vet", "Owner"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        const string adminEmail = "admin@vetclinic.local";
        var adminUser = await userManager.FindByEmailAsync(adminEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminEmail,
                Email = adminEmail,
                FullName = "Klinik Yöneticisi",
                Role = "Admin",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(adminUser, "Admin123!");
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        const string ownerEmail = "sahip@vetclinic.local";
        var ownerUser = await userManager.FindByEmailAsync(ownerEmail);
        if (ownerUser is null)
        {
            ownerUser = new ApplicationUser
            {
                UserName = ownerEmail,
                Email = ownerEmail,
                FullName = "Ayşe Demir",
                Role = "Owner",
                EmailConfirmed = true
            };
            await userManager.CreateAsync(ownerUser, "Owner123!");
            await userManager.AddToRoleAsync(ownerUser, "Owner");
        }

        Clinic clinic;
        if (!await context.Clinics.AnyAsync())
        {
            clinic = new Clinic
            {
                Name = "Pati Dostu Veteriner Kliniği",
                Address = "Serdivan Cad. No: 42, Sakarya",
                Phone = "+90 264 555 01 99",
                WorkingHours = "09:00 - 19:00"
            };
            context.Clinics.Add(clinic);
            await context.SaveChangesAsync();
        }
        else
        {
            clinic = await context.Clinics.FirstAsync();
        }

        ServiceItem checkupService, vaccineService;
        if (!await context.ServiceItems.AnyAsync())
        {
            checkupService = new ServiceItem
            {
                ClinicId = clinic.Id,
                Name = "Genel Muayene",
                Category = "Muayene",
                DurationMinutes = 30,
                Price = 850m
            };
            vaccineService = new ServiceItem
            {
                ClinicId = clinic.Id,
                Name = "Aşı Uygulaması",
                Category = "Aşılama",
                DurationMinutes = 20,
                Price = 650m
            };
            context.ServiceItems.AddRange(checkupService, vaccineService);
            await context.SaveChangesAsync();
        }
        else
        {
            checkupService = await context.ServiceItems.FirstAsync();
            vaccineService = await context.ServiceItems.Skip(1).FirstOrDefaultAsync() ?? checkupService;
        }

        Veterinarian vet;
        if (!await context.Veterinarians.AnyAsync())
        {
            vet = new Veterinarian
            {
                ClinicId = clinic.Id,
                FullName = "Dr. Mehmet Kaya",
                Specialization = "Dahiliye ve Aşılama",
                LicenseNumber = "VET-2026-001",
                IsAvailable = true
            };
            context.Veterinarians.Add(vet);
            await context.SaveChangesAsync();

            context.VeterinarianServices.AddRange(
                new VeterinarianService { VeterinarianId = vet.Id, ServiceItemId = checkupService.Id },
                new VeterinarianService { VeterinarianId = vet.Id, ServiceItemId = vaccineService.Id }
            );
            await context.SaveChangesAsync();
        }
        else
        {
            vet = await context.Veterinarians.FirstAsync();
        }

        if (!await context.Pets.AnyAsync())
        {
            var pet = new Pet
            {
                OwnerId = ownerUser.Id,
                Name = "Pamuk",
                Species = "Kedi",
                Breed = "Tekir",
                BirthDate = DateTime.Today.AddYears(-2),
                WeightKg = 4.3,
                MicrochipCode = "TR-900123456789012",
                Notes = "Sakin mizaçlı, düzenli kontrol takipli."
            };
            context.Pets.Add(pet);
            await context.SaveChangesAsync();

            context.VaccineRecords.Add(new VaccineRecord
            {
                PetId = pet.Id,
                VaccineName = "Karma Aşı",
                AdministeredDate = DateTime.Today.AddMonths(-6),
                NextDueDate = DateTime.Today.AddDays(10),
                BatchNumber = "LOT-8841",
                Notes = "Yıllık rapel yaklaşmış."
            });

            context.Appointments.Add(new Appointment
            {
                OwnerId = ownerUser.Id,
                PetId = pet.Id,
                VeterinarianId = vet.Id,
                ServiceItemId = checkupService.Id,
                AppointmentDate = DateTime.Today.AddDays(2).AddHours(10),
                Status = AppointmentStatus.Confirmed,
                Complaint = "Genel sağlık kontrolü ve kilo takibi"
            });

            await context.SaveChangesAsync();
        }
    }
}
