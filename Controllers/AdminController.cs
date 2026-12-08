using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;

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

        ViewBag.Services = services;
        return View(veterinarians);
    }
}
