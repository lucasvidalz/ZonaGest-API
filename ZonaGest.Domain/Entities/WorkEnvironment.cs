namespace ZonaGest.Domain.Entities;

public class WorkEnvironment
{
    public Guid Id { get; set; }
    public Guid TenantAdminId { get; set; }
    public string Nome { get; set; } = "";
    public string Codigo { get; set; } = "";
    public string Unidade { get; set; } = "";
    public string Setor { get; set; } = "";
    public string Tipo { get; set; } = "";
    public string Descricao { get; set; } = "";
    public EnvironmentCriticalityType Criticidade { get; set; }
    public EntityStatusType Status { get; set; }

    public ICollection<EmployeeEnvironmentLink> EmployeeLinks { get; set; } = new List<EmployeeEnvironmentLink>();
}
