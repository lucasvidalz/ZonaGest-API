namespace ZonaGest.Domain.Entities;

public class EmployeeEnvironmentLink
{
    public Guid EmployeeId { get; set; }
    public Employee Employee { get; set; } = null!;
    public Guid EnvironmentId { get; set; }
    public WorkEnvironment Environment { get; set; } = null!;
}
