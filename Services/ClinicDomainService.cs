using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public class ClinicDomainService
{
    private readonly ApplicationDbContext _db;

    public ClinicDomainService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<PetSummaryDto>> SearchPetsAsync(string? query)
    {
        var petsQuery = _db.Pets
            .Include(p => p.Owner)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            petsQuery = petsQuery.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Species.ToLower().Contains(term) ||
                p.Breed.ToLower().Contains(term) ||
                (p.MicrochipCode != null && p.MicrochipCode.ToLower().Contains(term)) ||
                (p.Owner != null && p.Owner.Email != null && p.Owner.Email.ToLower().Contains(term)));
        }

        return await petsQuery
            .OrderBy(p => p.Name)
            .Select(p => new PetSummaryDto(
                p.Id,
                p.Name,
                p.Species,
                p.Breed,
                p.WeightKg,
                p.Owner != null ? (p.Owner.Email ?? string.Empty) : string.Empty
            ))
            .ToListAsync();
    }

    public async Task<List<AppointmentSlotDto>> GetAppointmentsForDateAsync(DateTime date)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        return await _db.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
            .Include(a => a.ServiceItem)
            .AsNoTracking()
            .Where(a => a.AppointmentDate >= dayStart && a.AppointmentDate < dayEnd)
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
    }

    public async Task<List<DueVaccineDto>> GetDueVaccinesAsync(int withinDays = 30)
    {
        var limitDate = DateTime.Today.AddDays(Math.Max(1, withinDays));

        return await _db.VaccineRecords
            .Include(v => v.Pet)
            .ThenInclude(p => p!.Owner)
            .AsNoTracking()
            .Where(v => v.NextDueDate != null && v.NextDueDate <= limitDate)
            .OrderBy(v => v.NextDueDate)
            .Select(v => new DueVaccineDto(
                v.PetId,
                v.Pet != null ? v.Pet.Name : string.Empty,
                v.Pet != null && v.Pet.Owner != null ? (v.Pet.Owner.Email ?? string.Empty) : string.Empty,
                v.VaccineName,
                v.NextDueDate
            ))
            .ToListAsync();
    }
}
