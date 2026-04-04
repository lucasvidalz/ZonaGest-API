namespace ZonaGest.Domain.Entities;

public class OccurrenceEntity
{
    public Guid Id { get; set; }
    public Guid TenantAdminId { get; set; }
    public Guid? TarefaId { get; set; }
    public WorkTask? Tarefa { get; set; }
    public Guid UsuarioId { get; set; }
    public AppUser Usuario { get; set; } = null!;
    public Guid AmbienteId { get; set; }
    public WorkEnvironment Ambiente { get; set; } = null!;
    public OccurrenceTypeEnum Tipo { get; set; }
    public string Descricao { get; set; } = "";
    public DateTime DataHoraUtc { get; set; }
    public OccurrenceStatusType Status { get; set; }
}
