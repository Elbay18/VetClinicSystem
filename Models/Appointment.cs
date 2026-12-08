namespace VetClinicSystem.Models;

public class Appointment
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }
    public int PetId { get; set; }
    public Pet? Pet { get; set; }
    public int VeterinarianId { get; set; }
    public Veterinarian? Veterinarian { get; set; }
    public int ServiceItemId { get; set; }
    public ServiceItem? ServiceItem { get; set; }
    public DateTime AppointmentDate { get; set; }
    public AppointmentStatus Status { get; set; } = AppointmentStatus.Pending;
    public string? Complaint { get; set; }
    public string? ClinicalNotes { get; set; }
}
