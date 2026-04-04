namespace ZonaGest.Domain.Entities;

public class WorkTask
{
    public Guid Id { get; set; }
    public Guid TenantAdminId { get; set; }
    public string Titulo { get; set; } = "";
    public string Descricao { get; set; } = "";
    public Guid AmbienteId { get; set; }
    public WorkEnvironment Ambiente { get; set; } = null!;
    public Guid TaskTemplateId { get; set; }
    public TaskTemplate TaskTemplate { get; set; } = null!;
    public Guid ResponsavelUserId { get; set; }
    public AppUser Responsavel { get; set; } = null!;
    public TaskPriorityType Prioridade { get; set; }
    public TaskStatusType Status { get; set; }
    public DateTime DataCriacaoUtc { get; set; }
    public DateTime? PrazoUtc { get; set; }
    public DateTime? DataInicioUtc { get; set; }
    public DateTime? DataConclusaoUtc { get; set; }
    public string? Observacao { get; set; }
    public string? MotivoPausa { get; set; }
}
