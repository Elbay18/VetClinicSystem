using System.ComponentModel;
using ModelContextProtocol.Server;
using VetClinicSystem.Models;
using VetClinicSystem.Services;

namespace VetClinicSystem.Mcp;

[McpServerToolType]
public class ClinicMcpTools
{
    private readonly ClinicDomainService _clinicService;

    public ClinicMcpTools(ClinicDomainService clinicService)
    {
        _clinicService = clinicService;
    }

    [McpServerTool, Description("Search registered pets by name, species, breed, microchip or owner email.")]
    public Task<List<PetSummaryDto>> SearchPets(
        [Description("Optional search keyword")] string? query = null)
        => _clinicService.SearchPetsAsync(query);

    [McpServerTool, Description("List clinic appointments scheduled on a specific calendar date (YYYY-MM-DD).")]
    public Task<List<AppointmentSlotDto>> GetAppointmentsByDate(
        [Description("Date in YYYY-MM-DD format; defaults to today")] string? date = null)
    {
        var parsedDate = DateTime.TryParse(date, out var dt) ? dt.Date : DateTime.Today;
        return _clinicService.GetAppointmentsForDateAsync(parsedDate);
    }

    [McpServerTool, Description("List pets whose vaccines are overdue or due within the specified number of days.")]
    public Task<List<DueVaccineDto>> GetDueVaccines(
        [Description("Lookahead window in days, default 30")] int withinDays = 30)
        => _clinicService.GetDueVaccinesAsync(withinDays);
}
