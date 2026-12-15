using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var veterinarians = await _db.Veterinarians
            .Include(v => v.Clinic)
            .AsNoTracking()
            .ToListAsync();

        var services = await _db.ServiceItems
            .Include(s => s.Clinic)
            .AsNoTracking()
            .ToListAsync();

        var appointments = await _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem)
            .OrderByDescending(a => a.AppointmentDate)
            .AsNoTracking()
            .ToListAsync();

        ViewBag.Services = services;
        ViewBag.Appointments = appointments;
        return View(veterinarians);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateService(string name, int durationMinutes, decimal price, int? clinicId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            TempData["Error"] = "Hizmet adı zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var targetClinicId = clinicId ?? await _db.Clinics.Select(c => c.Id).FirstOrDefaultAsync();
        if (targetClinicId == 0)
        {
            TempData["Error"] = "Kayıtlı klinik bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var item = new ServiceItem
        {
            Name = name.Trim(),
            DurationMinutes = Math.Max(10, durationMinutes),
            Price = Math.Max(0, price),
            ClinicId = targetClinicId
        };

        _db.ServiceItems.Add(item);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteService(int id)
    {
        var item = await _db.ServiceItems.FindAsync(id);
        if (item is null) return NotFound();

        _db.ServiceItems.Remove(item);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateVeterinarian(
        string fullName,
        string? specialization,
        string? licenseNumber,
        bool isAvailable = true,
        int? clinicId = null)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            TempData["Error"] = "Veteriner hekim adı zorunludur.";
            return RedirectToAction(nameof(Index));
        }

        var targetClinicId = clinicId ?? await _db.Clinics.Select(c => c.Id).FirstOrDefaultAsync();
        if (targetClinicId == 0)
        {
            TempData["Error"] = "Kayıtlı klinik bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        var vet = new Veterinarian
        {
            FullName = fullName.Trim(),
            Specialization = string.IsNullOrWhiteSpace(specialization) ? "Genel Klinik" : specialization.Trim(),
            LicenseNumber = string.IsNullOrWhiteSpace(licenseNumber) ? $"VET-{Random.Shared.Next(1000, 9999)}" : licenseNumber.Trim(),
            IsAvailable = isAvailable,
            ClinicId = targetClinicId
        };

        _db.Veterinarians.Add(vet);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Veteriner hekim eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVeterinarian(int id)
    {
        var vet = await _db.Veterinarians.FindAsync(id);
        if (vet is null) return NotFound();

        _db.Veterinarians.Remove(vet);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Veteriner hekim silindi.";
        return RedirectToAction(nameof(Index));
    }
}