using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Models;

namespace VetClinicSystem.Data;

public static class DbSeeder
{
    public const string AdminEmail = "B241210565@sakarya.edu.tr";
    public const string AdminPassword = "sau";

    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        await db.Database.EnsureCreatedAsync();

        string[] roles = ["Admin", "Veterinarian", "Üye"];
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 1. Admin Hesabı
        var adminUser = await userManager.FindByEmailAsync(AdminEmail);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = AdminEmail,
                Email = AdminEmail,
                FullName = "Admin Kullanıcı (B241210565)",
                Role = "Admin",
                EmailConfirmed = true
            };
            var res = await userManager.CreateAsync(adminUser, AdminPassword);
            if (res.Succeeded)
                await userManager.AddToRoleAsync(adminUser, "Admin");
        }
        else if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            await userManager.AddToRoleAsync(adminUser, "Admin");
        }

        // 2. Örnek Üye Hesapları
        var member1 = await EnsureMemberAsync(userManager, "sahip@vetclinic.local", "Owner123!", "Mehmet Demir");
        var member2 = await EnsureMemberAsync(userManager, "ayse.sahip@vetclinic.local", "Owner123!", "Ayşe Kaya");

        // 3. Klinik
        var clinic = await db.Clinics.FirstOrDefaultAsync();
        if (clinic is null)
        {
            clinic = new Clinic
            {
                Name = "Sakarya Veteriner Kliniği",
                Address = "Serdivan, Sakarya",
                Phone = "0264 000 00 00"
            };
            db.Clinics.Add(clinic);
            await db.SaveChangesAsync();
        }

        // 4. Veteriner Hekimler (4 Hekim + Uzmanlık ve Lisans İçerikleri)
        var targetVets = new[]
        {
            new Veterinarian
            {
                ClinicId = clinic.Id,
                FullName = "Uzm. Vet. Hek. Ahmet Yılmaz",
                Specialization = "Küçük Hayvan İç Hastalıkları & Kardiyoloji",
                LicenseNumber = "VET-1001",
                IsAvailable = true
            },
            new Veterinarian
            {
                ClinicId = clinic.Id,
                FullName = "Op. Dr. Vet. Elif Kaya",
                Specialization = "Yumuşak Doku & Ortopedik Cerrahi",
                LicenseNumber = "VET-1002",
                IsAvailable = true
            },
            new Veterinarian
            {
                ClinicId = clinic.Id,
                FullName = "Uzm. Vet. Hek. Can Demir",
                Specialization = "Dermatoloji, Alerji & Bağışıklık",
                LicenseNumber = "VET-1003",
                IsAvailable = true
            },
            new Veterinarian
            {
                ClinicId = clinic.Id,
                FullName = "Vet. Hek. Zeynep Arslan",
                Specialization = "Egzotik Hayvanlar, Kuş & Kemirgen Sağlığı",
                LicenseNumber = "VET-1004",
                IsAvailable = true
            }
        };

        var existingVetNames = await db.Veterinarians
            .Select(v => v.FullName)
            .ToListAsync();

        var missingVets = targetVets
            .Where(v => !existingVetNames.Contains(v.FullName))
            .ToList();

        if (missingVets.Count > 0)
        {
            db.Veterinarians.AddRange(missingVets);
            await db.SaveChangesAsync();
        }

        // 5. Hizmetler
        if (!await db.ServiceItems.AnyAsync())
        {
            db.ServiceItems.AddRange(
                new ServiceItem
                {
                    ClinicId = clinic.Id,
                    Name = "Genel Klinik Muayene",
                    DurationMinutes = 30,
                    Price = 600
                },
                new ServiceItem
                {
                    ClinicId = clinic.Id,
                    Name = "Aşı & Parazit Uygulaması",
                    DurationMinutes = 20,
                    Price = 450
                },
                new ServiceItem
                {
                    ClinicId = clinic.Id,
                    Name = "Dermatoloji & Alerji Kontrolü",
                    DurationMinutes = 30,
                    Price = 850
                },
                new ServiceItem
                {
                    ClinicId = clinic.Id,
                    Name = "Cerrahi Müdahale",
                    DurationMinutes = 60,
                    Price = 2800
                }
            );
            await db.SaveChangesAsync();
        }

        // 6. Evcil Hayvan / Hasta Sayısını Artırma
        if (member1 is not null && member2 is not null && await db.Pets.CountAsync() < 6)
        {
            db.Pets.AddRange(
                new Pet
                {
                    Name = "Pamuk",
                    Species = "Kedi",
                    Breed = "British Shorthair",
                    WeightKg = 4.4,
                    MicrochipCode = "TR-9001001",
                    OwnerId = member1.Id
                },
                new Pet
                {
                    Name = "Paşa",
                    Species = "Köpek",
                    Breed = "Golden Retriever",
                    WeightKg = 28.5,
                    MicrochipCode = "TR-9001002",
                    OwnerId = member1.Id
                },
                new Pet
                {
                    Name = "Boncuk",
                    Species = "Kedi",
                    Breed = "Tekir",
                    WeightKg = 3.8,
                    MicrochipCode = "TR-9001003",
                    OwnerId = member1.Id
                },
                new Pet
                {
                    Name = "Zeytin",
                    Species = "Köpek",
                    Breed = "Fransız Buldogu",
                    WeightKg = 11.2,
                    MicrochipCode = "TR-9001004",
                    OwnerId = member2.Id
                },
                new Pet
                {
                    Name = "Limon",
                    Species = "Kuş",
                    Breed = "Sultan Papağanı",
                    WeightKg = 0.12,
                    MicrochipCode = "TR-9001005",
                    OwnerId = member2.Id
                },
                new Pet
                {
                    Name = "Misket",
                    Species = "Kemirgen",
                    Breed = "Holland Lop Tavşan",
                    WeightKg = 1.9,
                    MicrochipCode = "TR-9001006",
                    OwnerId = member2.Id
                }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task<ApplicationUser?> EnsureMemberAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, "Üye"))
                await userManager.AddToRoleAsync(existing, "Üye");
            return existing;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            Role = "Üye",
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded) return null;

        await userManager.AddToRoleAsync(user, "Üye");
        return user;
    }
}