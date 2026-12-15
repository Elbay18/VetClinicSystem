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

    public async Task<(bool IsValid, string ErrorMessage)> ValidateAppointmentSlotAsync(
        int veterinarianId,
        int serviceItemId,
        DateTime startAt,
        int? ignoreAppointmentId = null)
    {
        var vet = await _db.Veterinarians.AsNoTracking().FirstOrDefaultAsync(v => v.Id == veterinarianId);
        if (vet is null)
            return (false, "Seçilen veteriner hekim bulunamadı.");

        if (!vet.IsAvailable)
            return (false, $"{vet.FullName} şu an randevu alımına müsait değildir.");

        var service = await _db.ServiceItems.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceItemId);
        if (service is null)
            return (false, "Seçilen hizmet bulunamadı.");

        if (startAt < DateTime.Now)
            return (false, "Geçmiş bir tarih/saat için randevu oluşturulamaz.");

        var durationMinutes = Math.Max(15, service.DurationMinutes);
        var endAt = startAt.AddMinutes(durationMinutes);

        var workStart = startAt.Date.AddHours(9);
        var workEnd = startAt.Date.AddHours(18);
        if (startAt < workStart || endAt > workEnd)
            return (false, "Randevu ve hizmet süresi hekimin müsaitlik saatleri (09:00 - 18:00) içinde olmalıdır.");

        var dayStart = startAt.Date;
        var dayEnd = dayStart.AddDays(1);

        var sameDayAppointments = await _db.Appointments
            .Include(a => a.ServiceItem)
            .AsNoTracking()
            .Where(a =>
                a.VeterinarianId == veterinarianId &&
                a.AppointmentDate >= dayStart &&
                a.AppointmentDate < dayEnd &&
                (!ignoreAppointmentId.HasValue || a.Id != ignoreAppointmentId.Value))
            .ToListAsync();

        foreach (var existing in sameDayAppointments)
        {
            var statusName = existing.Status.ToString();
            if (string.Equals(statusName, "Rejected", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(statusName, "Cancelled", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(statusName, "Reddedildi", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var existingStart = existing.AppointmentDate;
            var existingDuration = Math.Max(15, existing.ServiceItem?.DurationMinutes ?? 30);
            var existingEnd = existingStart.AddMinutes(existingDuration);

            // Aynı üye veya farklı bir üye fark etmeksizin saat aralığı çakışırsa engelle
            if (startAt < existingEnd && endAt > existingStart)
            {
                return (false,
                    $"Hata: {vet.FullName} için {startAt:dd.MM.yyyy} {startAt:HH:mm} - {endAt:HH:mm} ({durationMinutes} dk) aralığı dolu! Mevcut randevu: {existingStart:HH:mm} - {existingEnd:HH:mm}. Lütfen başka bir saat veya hekim seçin.");
            }
        }

        return (true, string.Empty);
    }
}