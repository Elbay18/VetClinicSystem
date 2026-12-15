using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[Authorize]
[ApiController]
[Route("api/clinic")]
public class ClinicApiController : ControllerBase
{
    private readonly ClinicDomainService _clinicService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ApplicationDbContext _db;

    public ClinicApiController(
        ClinicDomainService clinicService,
        UserManager<ApplicationUser> userManager,
        ApplicationDbContext db)
    {
        _clinicService = clinicService;
        _userManager = userManager;
        _db = db;
    }

    [HttpGet("pets")]
    public async Task<IActionResult> GetPets([FromQuery] string? q = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var pets = await _clinicService.SearchPetsAsync(q);
        if (!IsStaff() && !string.IsNullOrWhiteSpace(user.Email))
        {
            pets = pets
                .Where(p => string.Equals(p.OwnerEmail, user.Email, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return Ok(pets);
    }

    [HttpGet("appointments")]
    public async Task<IActionResult> GetAppointments([FromQuery] DateTime? date = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var targetDate = (date ?? DateTime.Today).Date;
        var dayEnd = targetDate.AddDays(1);

        var query = _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem)
            .AsNoTracking()
            .Where(a => a.AppointmentDate >= targetDate && a.AppointmentDate < dayEnd);

        if (!IsStaff())
        {
            query = query.Where(a => a.OwnerId == user.Id);
        }

        var items = await query
            .OrderBy(a => a.AppointmentDate)
            .Select(a => new AppointmentSlotDto(
                a.Id,
                a.AppointmentDate,
                a.Pet != null ? a.Pet.Name : string.Empty,
                a.Veterinarian != null ? a.Veterinarian.FullName : string.Empty,
                a.ServiceItem != null ? a.ServiceItem.Name : string.Empty,
                a.Status.ToString()
            ))
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("due-vaccines")]
    public async Task<IActionResult> GetDueVaccines([FromQuery] int withinDays = 30)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var vaccines = await _clinicService.GetDueVaccinesAsync(withinDays);
        if (!IsStaff() && !string.IsNullOrWhiteSpace(user.Email))
        {
            vaccines = vaccines
                .Where(v => string.Equals(v.OwnerEmail, user.Email, StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return Ok(vaccines);
    }

    private bool IsStaff() =>
        User.IsInRole("Admin") || User.IsInRole("Veteriner") || User.IsInRole("Vet");
}