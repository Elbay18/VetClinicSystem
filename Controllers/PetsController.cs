using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetClinicSystem.Data;
using VetClinicSystem.Models;

namespace VetClinicSystem.Controllers;

[Authorize]
public class PetsController : Controller
{
    private static readonly string[] AllowedExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoSizeBytes = 5 * 1024 * 1024;

    private readonly ApplicationDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;

    public PetsController(
        ApplicationDbContext db,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env)
    {
        _db = db;
        _userManager = userManager;
        _env = env;
    }

    public async Task<IActionResult> Index(string? q)
    {
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser is null) return Challenge();

        var query = _db.Pets
            .Include(p => p.Owner)
            .Include(p => p.VaccineRecords)
            .AsNoTracking()
            .AsQueryable();

        if (!CanManageAllPets())
        {
            query = query.Where(p => p.OwnerId == currentUser.Id);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Species.ToLower().Contains(term) ||
                p.Breed.ToLower().Contains(term));
        }

        ViewBag.SearchQuery = q;
        return View(await query.OrderBy(p => p.Name).ToListAsync());
    }

    [HttpGet]
    public IActionResult Create() => View(new Pet());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pet pet, IFormFile? photoFile)
    {
        var currentUser = await _userManager.GetUserAsync(User);
        if (currentUser is null) return Challenge();

        pet.OwnerId = currentUser.Id;
        ModelState.Remove(nameof(Pet.OwnerId));

        if (photoFile is not null && photoFile.Length > 0)
        {
            var validationError = ValidatePhoto(photoFile);
            if (validationError is not null)
                ModelState.AddModelError(nameof(photoFile), validationError);
        }

        if (!ModelState.IsValid)
            return View(pet);

        if (photoFile is not null && photoFile.Length > 0)
        {
            pet.PhotoPath = await SavePhotoAsync(photoFile);
        }

        _db.Pets.Add(pet);
        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _db.Pets.FindAsync(id);
        if (pet is null) return NotFound();
        if (!await CanAccessPetAsync(pet)) return Forbid();

        return View(pet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Pet updated, IFormFile? photoFile, bool removePhoto = false)
    {
        if (id != updated.Id) return BadRequest();

        var existing = await _db.Pets.FindAsync(id);
        if (existing is null) return NotFound();
        if (!await CanAccessPetAsync(existing)) return Forbid();

        updated.OwnerId = existing.OwnerId;
        ModelState.Remove(nameof(Pet.OwnerId));

        if (photoFile is not null && photoFile.Length > 0)
        {
            var validationError = ValidatePhoto(photoFile);
            if (validationError is not null)
                ModelState.AddModelError(nameof(photoFile), validationError);
        }

        if (!ModelState.IsValid)
        {
            updated.PhotoPath = existing.PhotoPath;
            return View(updated);
        }

        existing.Name = updated.Name;
        existing.Species = updated.Species;
        existing.Breed = updated.Breed;
        existing.BirthDate = updated.BirthDate;
        existing.WeightKg = updated.WeightKg;
        existing.MicrochipCode = updated.MicrochipCode;
        existing.Notes = updated.Notes;

        if (photoFile is not null && photoFile.Length > 0)
        {
            DeletePhotoFile(existing.PhotoPath);
            existing.PhotoPath = await SavePhotoAsync(photoFile);
        }
        else if (removePhoto)
        {
            DeletePhotoFile(existing.PhotoPath);
            existing.PhotoPath = null;
        }

        await _db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Vaccines(int id)
    {
        var pet = await _db.Pets
            .Include(p => p.VaccineRecords.OrderByDescending(v => v.AdministeredDate))
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pet is null) return NotFound();
        if (!await CanAccessPetAsync(pet)) return Forbid();

        return View(pet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVaccine(int petId, string vaccineName, DateTime administeredDate, DateTime? nextDueDate, string? batchNumber, string? notes)
    {
        var pet = await _db.Pets.FindAsync(petId);
        if (pet is null) return NotFound();
        if (!await CanAccessPetAsync(pet)) return Forbid();

        if (!string.IsNullOrWhiteSpace(vaccineName))
        {
            _db.VaccineRecords.Add(new VaccineRecord
            {
                PetId = petId,
                VaccineName = vaccineName.Trim(),
                AdministeredDate = administeredDate,
                NextDueDate = nextDueDate,
                BatchNumber = batchNumber?.Trim(),
                Notes = notes?.Trim()
            });
            await _db.SaveChangesAsync();
        }

        return RedirectToAction(nameof(Vaccines), new { id = petId });
    }

    private string? ValidatePhoto(IFormFile file)
    {
        if (file.Length > MaxPhotoSizeBytes)
            return "Fotoğraf boyutu en fazla 5 MB olabilir.";

        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedExtensions.Contains(ext))
            return "Yalnızca .jpg, .jpeg, .png veya .webp uzantılı görseller yüklenebilir.";

        return null;
    }

    private async Task<string> SavePhotoAsync(IFormFile file)
    {
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        var uploadsDir = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsDir);

        var fileName = $"{Guid.NewGuid()}{ext}";
        var fullPath = Path.Combine(uploadsDir, fileName);

        await using var stream = new FileStream(fullPath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }

    private void DeletePhotoFile(string? photoPath)
    {
        if (string.IsNullOrWhiteSpace(photoPath)) return;

        var webRoot = _env.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot))
            webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

        var relativePath = photoPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(webRoot, relativePath));
        var uploadsRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads", "pets"));

        if (fullPath.StartsWith(uploadsRoot, StringComparison.OrdinalIgnoreCase) && System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }

    private bool CanManageAllPets() =>
        User.IsInRole("Admin") || User.IsInRole("Veteriner") || User.IsInRole("Vet");

    private async Task<bool> CanAccessPetAsync(Pet pet)
    {
        if (CanManageAllPets()) return true;

        var currentUser = await _userManager.GetUserAsync(User);
        return currentUser is not null && pet.OwnerId == currentUser.Id;
    }
}   