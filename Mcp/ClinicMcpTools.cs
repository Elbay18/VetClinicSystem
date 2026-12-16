using System.ComponentModel;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetClinicSystem.Data;
using VetClinicSystem.Services;

namespace VetClinicSystem.Mcp;

[McpServerToolType]
[Authorize]
public class ClinicMcpTools
{
    private readonly ClinicDomainService _domain;
    private readonly ApplicationDbContext _db;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public ClinicMcpTools(
        ClinicDomainService domain,
        ApplicationDbContext db,
        IHttpContextAccessor httpContextAccessor)
    {
        _domain = domain;
        _db = db;
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Seçilen hizmet ve tarih için uygun veteriner hekim ve müsait saat aralıklarını listeler.")]
    public async Task<List<AvailableVetSlotDto>> UygunSaatler(
        [Description("Hizmet kimliği (ServiceItemId)")] int hizmetId,
        [Description("Randevu tarihi (YYYY-MM-DD)")] string tarih)
    {
        var parsedDate = DateTime.TryParse(tarih, out var d) ? d.Date : DateTime.Today.AddDays(1);
        return await _domain.GetAvailableSlotsAsync(hizmetId, parsedDate);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapan kullanıcının yetkili olduğu evcil hayvanın geçmiş ve yaklaşan aşılarını döndürür.")]
    public async Task<PetVaccineReportDto?> AsiTakvimi(
        [Description("Evcil hayvan adı")] string hayvanAdi)
    {
        var principal = _httpContextAccessor.HttpContext?.User;
        var userId = principal?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        var isAdmin = principal?.IsInRole("Admin") ?? false;

        var term = hayvanAdi.Trim().ToLower();
        var petQuery = _db.Pets.AsNoTracking().Where(p => p.Name.ToLower().Contains(term));
        if (!isAdmin)
        {
            petQuery = petQuery.Where(p => p.OwnerId == userId);
        }

        var pet = await petQuery.FirstOrDefaultAsync();
        if (pet is null) return null;

        return await _domain.GetPetVaccineReportAsync(pet.Id, userId, isAdmin);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("İlgili kullanıcı için 'Pending' (Bekliyor) durumunda randevu oluşturur; çakışma veya mesai dışı saat varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan kimliği (PetId)")] int petId,
        [Description("Veteriner hekim kimliği (VeterinarianId)")] int veterinarianId,
        [Description("Hizmet kimliği (ServiceItemId)")] int serviceItemId,
        [Description("Başlangıç tarih ve saati (YYYY-MM-DDTHH:mm)")] DateTime appointmentDate,
        [Description("Şikayet / not")] string? complaint = null)
    {
        var principal = _httpContextAccessor.HttpContext?.User;
        var userId = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            return "Yetkilendirme başarısız: oturum açmış kullanıcı bulunamadı.";

        var isAdmin = principal?.IsInRole("Admin") ?? false;
        var result = await _domain.CreateAppointmentForUserAsync(
            userId,
            isAdmin,
            petId,
            veterinarianId,
            serviceItemId,
            appointmentDate,
            complaint);

        if (!result.Ok || result.Data is null)
            return $"Randevu oluşturulamadı: {result.Error}";

        return $"Randevu #{result.Data.Id} oluşturuldu. Durum: {result.Data.Status}, Hekim: {result.Data.VeterinarianName}, Tarih: {result.Data.AppointmentDate:dd.MM.yyyy HH:mm}.";
    }
}