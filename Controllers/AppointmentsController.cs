using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AppointmentsController(ApplicationDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var list = await _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem)
            .Include(a => a.Owner)
            .AsNoTracking()
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();

        return View(list);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        await PopulateDropdownsAsync();
        return View(new Appointment { AppointmentDate = DateTime.Today.AddDays(1).AddHours(10) });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Appointment appointment)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        appointment.OwnerId = user.Id;
        appointment.Status = AppointmentStatus.Pending;
        ModelState.Remove(nameof(Appointment.OwnerId));

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync();
            return View(appointment);
        }

        _db.Appointments.Add(appointment);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, AppointmentStatus status)
    {
        var appt = await _db.Appointments.FindAsync(id);
        if (appt is null) return NotFound();

        appt.Status = status;
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdownsAsync()
    {
        ViewBag.Pets = new SelectList(await _db.Pets.OrderBy(p => p.Name).ToListAsync(), "Id", "Name");
        ViewBag.Veterinarians = new SelectList(await _db.Veterinarians.OrderBy(v => v.FullName).ToListAsync(), "Id", "FullName");
        ViewBag.Services = new SelectList(await _db.ServiceItems.OrderBy(s => s.Name).ToListAsync(), "Id", "Name");
    }
}
