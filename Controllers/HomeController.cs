using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _db;

    public HomeController(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.ClinicCount = await _db.Clinics.CountAsync();
        ViewBag.PetCount = await _db.Pets.CountAsync();
        ViewBag.AppointmentCount = await _db.Appointments.CountAsync();
        ViewBag.DueVaccineCount = await _db.VaccineRecords
            .CountAsync(v => v.NextDueDate != null && v.NextDueDate <= DateTime.Today.AddDays(30));
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
