using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Services;

public record PetSummaryDto(int Id, string Name, string Species, string Breed, double WeightKg, string OwnerEmail);
public record AppointmentSlotDto(int Id, DateTime AppointmentDate, string PetName, string VeterinarianName, string ServiceName, string Status);
public record DueVaccineDto(int PetId, string PetName, string OwnerEmail, string VaccineName, DateTime? NextDueDate);
public record VeterinarianDto(int Id, string FullName, string Specialization, string LicenseNumber, bool IsAvailable, string ClinicName);
public record AvailableVetSlotDto(int VeterinarianId, string VeterinarianName, string Specialization, DateTime SlotStart, DateTime SlotEnd);
public record VaccineHistoryItemDto(int Id, string VaccineName, DateTime? DateAdministered, DateTime? NextDueDate, string? Notes, bool IsUpcoming);
public record PetVaccineReportDto(int PetId, string PetName, string OwnerEmail, List<VaccineHistoryItemDto> PastVaccines, List<VaccineHistoryItemDto> UpcomingVaccines);
public record ServiceRevenueReportDto(int ServiceItemId, string ServiceName, int DurationMinutes, decimal UnitPrice, int AppointmentCount, decimal TotalRevenue);
public record CreatedAppointmentDto(int Id, DateTime AppointmentDate, string PetName, string VeterinarianName, string ServiceName, string Status);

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

    public async Task<List<VeterinarianDto>> GetVeterinariansAsync(string? specialization = null, bool? onlyAvailable = null)
    {
        var query = _db.Veterinarians
            .Include(v => v.Clinic)
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(specialization))
        {
            var term = specialization.Trim().ToLower();
            query = query.Where(v => v.Specialization.ToLower().Contains(term));
        }

        if (onlyAvailable.HasValue)
        {
            query = query.Where(v => v.IsAvailable == onlyAvailable.Value);
        }

        return await query
            .OrderBy(v => v.FullName)
            .Select(v => new VeterinarianDto(
                v.Id,
                v.FullName,
                v.Specialization,
                v.LicenseNumber,
                v.IsAvailable,
                v.Clinic != null ? v.Clinic.Name : string.Empty))
            .ToListAsync();
    }

    public async Task<List<AvailableVetSlotDto>> GetAvailableSlotsAsync(int serviceItemId, DateTime date)
    {
        var service = await _db.ServiceItems.AsNoTracking().FirstOrDefaultAsync(s => s.Id == serviceItemId);
        if (service is null) return [];

        var duration = Math.Max(15, service.DurationMinutes);
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        var vets = await _db.Veterinarians
            .AsNoTracking()
            .Where(v => v.IsAvailable)
            .OrderBy(v => v.FullName)
            .ToListAsync();

        var dayAppointments = await _db.Appointments
            .Include(a => a.ServiceItem)
            .AsNoTracking()
            .Where(a => a.AppointmentDate >= dayStart && a.AppointmentDate < dayEnd)
            .ToListAsync();

        var results = new List<AvailableVetSlotDto>();

        foreach (var vet in vets)
        {
            var vetAppts = dayAppointments
                .Where(a => a.VeterinarianId == vet.Id && !IsRejectedOrCancelled(a.Status))
                .ToList();

            var cursor = dayStart.AddHours(9);
            var workEnd = dayStart.AddHours(18);

            while (cursor.AddMinutes(duration) <= workEnd)
            {
                var slotEnd = cursor.AddMinutes(duration);
                var hasConflict = vetAppts.Any(a =>
                {
                    var exStart = a.AppointmentDate;
                    var exEnd = exStart.AddMinutes(Math.Max(15, a.ServiceItem?.DurationMinutes ?? 30));
                    return cursor < exEnd && slotEnd > exStart;
                });

                if (!hasConflict && cursor >= DateTime.Now)
                {
                    results.Add(new AvailableVetSlotDto(vet.Id, vet.FullName, vet.Specialization, cursor, slotEnd));
                }

                cursor = cursor.AddMinutes(30);
            }
        }

        return results;
    }

    public async Task<PetVaccineReportDto?> GetPetVaccineReportAsync(int petId, string userId, bool isAdmin)
    {
        var pet = await _db.Pets
            .Include(p => p.Owner)
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet is null) return null;
        if (!isAdmin && pet.OwnerId != userId) return null;

        var records = await _db.VaccineRecords
            .AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.Id)
            .ToListAsync();

        var today = DateTime.Today;

        var upcoming = records
            .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today)
            .OrderBy(v => v.NextDueDate)
            .Select(v => new VaccineHistoryItemDto(v.Id, v.VaccineName, null, v.NextDueDate, v.Notes, true))
            .ToList();

        var past = records
            .Where(v => !v.NextDueDate.HasValue || v.NextDueDate.Value.Date < today)
            .OrderByDescending(v => v.NextDueDate)
            .Select(v => new VaccineHistoryItemDto(v.Id, v.VaccineName, null, v.NextDueDate, v.Notes, false))
            .ToList();

        return new PetVaccineReportDto(
            pet.Id,
            pet.Name,
            pet.Owner?.Email ?? string.Empty,
            past,
            upcoming);
    }

    public async Task<List<ServiceRevenueReportDto>> GetServiceRevenueReportAsync()
    {
        var services = await _db.ServiceItems.AsNoTracking().ToListAsync();
        var activeAppointments = await _db.Appointments
            .AsNoTracking()
            .Where(a => a.Status != AppointmentStatus.Rejected)
            .ToListAsync();

        return services
            .Select(s =>
            {
                var matching = activeAppointments.Where(a => a.ServiceItemId == s.Id).ToList();
                var count = matching.Count;
                return new ServiceRevenueReportDto(
                    s.Id,
                    s.Name,
                    s.DurationMinutes,
                    s.Price,
                    count,
                    count * s.Price);
            })
            .OrderByDescending(r => r.TotalRevenue)
            .ToList();
    }

    public async Task<(bool Ok, string Error, CreatedAppointmentDto? Data)> CreateAppointmentForUserAsync(
        string userId,
        bool isAdmin,
        int petId,
        int veterinarianId,
        int serviceItemId,
        DateTime appointmentDate,
        string? complaint)
    {
        var pet = await _db.Pets.FirstOrDefaultAsync(p => p.Id == petId);
        if (pet is null)
            return (false, "Evcil hayvan bulunamadı.", null);

        if (!isAdmin && pet.OwnerId != userId)
            return (false, "Yalnızca kendi evcil hayvanınız için randevu oluşturabilirsiniz.", null);

        var check = await ValidateAppointmentSlotAsync(veterinarianId, serviceItemId, appointmentDate);
        if (!check.IsValid)
            return (false, check.ErrorMessage, null);

        var appt = new Appointment
        {
            OwnerId = isAdmin ? pet.OwnerId : userId,
            PetId = pet.Id,
            VeterinarianId = veterinarianId,
            ServiceItemId = serviceItemId,
            AppointmentDate = appointmentDate,
            Status = AppointmentStatus.Pending,
            Complaint = complaint?.Trim()
        };

        _db.Appointments.Add(appt);
        await _db.SaveChangesAsync();

        var vetName = await _db.Veterinarians.Where(v => v.Id == veterinarianId).Select(v => v.FullName).FirstOrDefaultAsync() ?? string.Empty;
        var serviceName = await _db.ServiceItems.Where(s => s.Id == serviceItemId).Select(s => s.Name).FirstOrDefaultAsync() ?? string.Empty;

        return (true, string.Empty, new CreatedAppointmentDto(
            appt.Id,
            appt.AppointmentDate,
            pet.Name,
            vetName,
            serviceName,
            appt.Status.ToString()));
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
            if (IsRejectedOrCancelled(existing.Status))
                continue;

            var existingStart = existing.AppointmentDate;
            var existingDuration = Math.Max(15, existing.ServiceItem?.DurationMinutes ?? 30);
            var existingEnd = existingStart.AddMinutes(existingDuration);

            if (startAt < existingEnd && endAt > existingStart)
            {
                return (false,
                    $"Hata: {vet.FullName} için {startAt:dd.MM.yyyy} {startAt:HH:mm} - {endAt:HH:mm} ({durationMinutes} dk) aralığı dolu! Mevcut randevu: {existingStart:HH:mm} - {existingEnd:HH:mm}.");
            }
        }

        return (true, string.Empty);
    }

    private static bool IsRejectedOrCancelled(AppointmentStatus status)
    {
        var name = status.ToString();
        return status == AppointmentStatus.Rejected ||
               string.Equals(name, "Cancelled", StringComparison.OrdinalIgnoreCase) ||
               string.Equals(name, "Reddedildi", StringComparison.OrdinalIgnoreCase);
    }
}