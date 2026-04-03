namespace ZonaGest.Domain.Entities;

public class Employee
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string Cargo { get; set; } = "";
    public string Turno { get; set; } = "";
    public string Telefone { get; set; } = "";

    public ICollection<EmployeeEnvironmentLink> EnvironmentLinks { get; set; } = new List<EmployeeEnvironmentLink>();
}
