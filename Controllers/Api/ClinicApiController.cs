using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Authorize]
[Route("api/clinic")]
public class ClinicApiController : ControllerBase
{
    private readonly ClinicDomainService _domain;

    public ClinicApiController(ClinicDomainService domain)
    {
        _domain = domain;
    }

    [HttpGet("veterinarians")]
    public async Task<ActionResult<List<VeterinarianDto>>> GetVeterinarians(
        [FromQuery] string? specialization = null,
        [FromQuery] bool? available = null)
    {
        var list = await _domain.GetVeterinariansAsync(specialization, available);
        return Ok(list);
    }

    [HttpGet("available-slots")]
    public async Task<ActionResult<List<AvailableVetSlotDto>>> GetAvailableSlots(
        [FromQuery] int serviceItemId,
        [FromQuery] DateTime? date = null)
    {
        if (serviceItemId <= 0)
            return BadRequest(new { message = "Geçerli bir hizmet seçilmelidir." });

        var targetDate = (date ?? DateTime.Today.AddDays(1)).Date;
        var slots = await _domain.GetAvailableSlotsAsync(serviceItemId, targetDate);
        return Ok(slots);
    }

    [HttpGet("pets/{petId:int}/vaccines")]
    public async Task<ActionResult<PetVaccineReportDto>> GetPetVaccines(int petId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isAdmin = User.IsInRole("Admin");

        var report = await _domain.GetPetVaccineReportAsync(petId, userId, isAdmin);
        if (report is null)
            return NotFound(new { message = "Kayıt bulunamadı veya erişim yetkiniz yok." });

        return Ok(report);
    }

    [HttpGet("reports/services")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<List<ServiceRevenueReportDto>>> GetServiceRevenueReport()
    {
        var report = await _domain.GetServiceRevenueReportAsync();
        return Ok(report);
    }

    [HttpPost("appointments")]
    public async Task<ActionResult<CreatedAppointmentDto>> CreateAppointment([FromBody] CreateAppointmentRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return Unauthorized();

        var isAdmin = User.IsInRole("Admin");
        var result = await _domain.CreateAppointmentForUserAsync(
            userId,
            isAdmin,
            request.PetId,
            request.VeterinarianId,
            request.ServiceItemId,
            request.AppointmentDate,
            request.Complaint);

        if (!result.Ok || result.Data is null)
            return BadRequest(new { message = result.Error });

        return CreatedAtAction(nameof(GetAvailableSlots), new { serviceItemId = request.ServiceItemId, date = request.AppointmentDate.Date }, result.Data);
    }
}

public sealed record CreateAppointmentRequest(
    int PetId,
    int VeterinarianId,
    int ServiceItemId,
    DateTime AppointmentDate,
    string? Complaint);