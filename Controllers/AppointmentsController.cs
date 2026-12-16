using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ClinicDomainService _domainService;

    public AppointmentsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        ClinicDomainService domainService)
    {
        _db = db;
        _userManager = userManager;
        _domainService = domainService;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var query = _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem)
            .Include(a => a.Owner)
            .AsNoTracking()
            .AsQueryable();

        if (!User.IsInRole("Admin"))
        {
            if (IsStaffRole())
            {
                query = query.Where(a => a.Veterinarian != null && a.Veterinarian.FullName == user.FullName);
            }
            else
            {
                query = query.Where(a => a.OwnerId == user.Id);
            }
        }

        var list = await query
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();

        return View(list);
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id is null) return NotFound();

        var appt = await _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem)
            .Include(a => a.Owner)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appt is null) return NotFound();
        if (!await CanAccessAppointmentAsync(appt)) return Forbid();

        return View(appt);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        await PopulateDropdownsAsync(user);
        return View(new Appointment { AppointmentDate = DateTime.Today.AddDays(1).AddHours(10) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Appointment appointment)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        if (!User.IsInRole("Admin"))
        {
            var ownsPet = await _db.Pets.AnyAsync(p => p.Id == appointment.PetId && p.OwnerId == user.Id);
            if (!ownsPet)
            {
                ModelState.AddModelError(nameof(Appointment.PetId), "Yalnızca kendi evcil hayvanınız için randevu alabilirsiniz.");
            }
        }

        appointment.OwnerId = user.Id;
        appointment.Status = AppointmentStatus.Pending;
        appointment.ClinicalNotes = null;
        ModelState.Remove(nameof(Appointment.OwnerId));

        var slotCheck = await _domainService.ValidateAppointmentSlotAsync(
            appointment.VeterinarianId,
            appointment.ServiceItemId,
            appointment.AppointmentDate);

        if (!slotCheck.IsValid)
        {
            ModelState.AddModelError(nameof(Appointment.AppointmentDate), slotCheck.ErrorMessage);
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(user);
            return View(appointment);
        }

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Randevunuz 'Bekliyor' durumunda oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id is null) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var appt = await _db.Appointments
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appt is null) return NotFound();
        if (!await CanAccessAppointmentAsync(appt)) return Forbid();

        await PopulateDropdownsAsync(user);
        return View(appt);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Appointment appointment)
    {
        if (id != appointment.Id) return NotFound();

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var existing = await _db.Appointments
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (existing is null) return NotFound();
        if (!await CanAccessAppointmentAsync(existing)) return Forbid();

        if (!User.IsInRole("Admin") && !IsStaffRole())
        {
            var ownsPet = await _db.Pets.AnyAsync(p => p.Id == appointment.PetId && p.OwnerId == user.Id);
            if (!ownsPet)
            {
                ModelState.AddModelError(nameof(Appointment.PetId), "Yalnızca kendi evcil hayvanınızı seçebilirsiniz.");
            }
        }

        appointment.OwnerId = existing.OwnerId;
        if (!User.IsInRole("Admin") && !IsStaffRole())
        {
            appointment.Status = existing.Status;
        }
        ModelState.Remove(nameof(Appointment.OwnerId));

        var slotCheck = await _domainService.ValidateAppointmentSlotAsync(
            appointment.VeterinarianId,
            appointment.ServiceItemId,
            appointment.AppointmentDate,
            ignoreAppointmentId: id);

        if (!slotCheck.IsValid)
        {
            ModelState.AddModelError(nameof(Appointment.AppointmentDate), slotCheck.ErrorMessage);
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(user);
            return View(appointment);
        }

        existing.PetId = appointment.PetId;
        existing.VeterinarianId = appointment.VeterinarianId;
        existing.ServiceItemId = appointment.ServiceItemId;
        existing.AppointmentDate = appointment.AppointmentDate;
        existing.Complaint = appointment.Complaint;

        if (User.IsInRole("Admin") || IsStaffRole())
        {
            existing.Status = appointment.Status;
            existing.ClinicalNotes = appointment.ClinicalNotes;
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Randevu güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id is null) return NotFound();

        var appt = await _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem)
            .Include(a => a.Owner)
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appt is null) return NotFound();
        if (!await CanAccessAppointmentAsync(appt)) return Forbid();

        return View(appt);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var appt = await _db.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appt is null) return NotFound();
        if (!await CanAccessAppointmentAsync(appt)) return Forbid();

        _db.Appointments.Remove(appt);
        await _db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veterinarian,Veteriner")]
    public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status)
    {
        var appt = await _db.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appt is null) return NotFound();
        if (!await CanAccessAppointmentAsync(appt)) return Forbid();

        appt.Status = status;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Randevu durumu '{status}' olarak güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veterinarian,Veteriner")]
    public async Task<IActionResult> AddClinicalNote(int id, string? clinicalNotes, bool markCompleted = true)
    {
        var appt = await _db.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appt is null) return NotFound();
        if (!await CanAccessAppointmentAsync(appt)) return Forbid();

        appt.ClinicalNotes = clinicalNotes?.Trim();
        if (markCompleted)
        {
            appt.Status = AppointmentStatus.Completed;
        }

        await _db.SaveChangesAsync();
        TempData["Success"] = "Muayene notu kaydedildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    private bool IsStaffRole() =>
        User.IsInRole("Veterinarian") || User.IsInRole("Veteriner");

    private async Task<bool> CanAccessAppointmentAsync(Appointment appt)
    {
        if (User.IsInRole("Admin")) return true;

        var user = await _userManager.GetUserAsync(User);
        if (user is null) return false;

        if (appt.OwnerId == user.Id) return true;

        if (IsStaffRole())
        {
            var vet = appt.Veterinarian ?? await _db.Veterinarians.FindAsync(appt.VeterinarianId);
            if (vet is not null && vet.FullName == user.FullName)
                return true;
        }

        return false;
    }

    private async Task PopulateDropdownsAsync(ApplicationUser user)
    {
        var petsQuery = _db.Pets.AsQueryable();
        if (!User.IsInRole("Admin") && !IsStaffRole())
        {
            petsQuery = petsQuery.Where(p => p.OwnerId == user.Id);
        }

        var services = await _db.ServiceItems.AsNoTracking().OrderBy(s => s.Name).ToListAsync();

        ViewBag.Pets = new SelectList(await petsQuery.OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
        ViewBag.Veterinarians = new SelectList(
            await _db.Veterinarians.AsNoTracking().Where(v => v.IsAvailable).OrderBy(v => v.FullName).ToListAsync(),
            "Id",
            "FullName");
        ViewBag.Services = new SelectList(services, "Id", "Name");
        ViewBag.ServiceDetails = services.Select(s => new
        {
            s.Id,
            s.Name,
            s.DurationMinutes,
            s.Price
        }).ToList();
    }
}