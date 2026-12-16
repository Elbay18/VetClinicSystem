namespace VetClinicSystem.Models;

public class Pet
{
    public int Id { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public ApplicationUser? Owner { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string Breed { get; set; } = string.Empty;
    public DateTime? BirthDate { get; set; }
    public double WeightKg { get; set; }
    public string? MicrochipCode { get; set; }
    public string? Notes { get; set; }
    public string? PhotoPath { get; set; }
    public ICollection<VaccineRecord> VaccineRecords { get; set; } = new List<VaccineRecord>();
    public ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();
}