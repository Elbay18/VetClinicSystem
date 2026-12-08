using Microsoft.AspNetCore.Mvc;
using VetClinicSystem.Services;

namespace VetClinicSystem.Controllers.Api;

[ApiController]
[Route("api/clinic")]
public class ClinicApiController : ControllerBase
{
    private readonly ClinicDomainService _clinicService;

    public ClinicApiController(ClinicDomainService clinicService)
    {
        _clinicService = clinicService;
    }

    [HttpGet("pets")]
    public async Task<IActionResult> GetPets([FromQuery] string? q = null)
        => Ok(await _clinicService.SearchPetsAsync(q));

    [HttpGet("appointments")]
    public async Task<IActionResult> GetAppointments([FromQuery] DateTime? date = null)
        => Ok(await _clinicService.GetAppointmentsForDateAsync(date ?? DateTime.Today));

    [HttpGet("due-vaccines")]
    public async Task<IActionResult> GetDueVaccines([FromQuery] int withinDays = 30)
        => Ok(await _clinicService.GetDueVaccinesAsync(withinDays));
}
