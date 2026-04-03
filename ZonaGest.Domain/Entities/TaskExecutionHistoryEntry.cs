namespace ZonaGest.Domain.Entities;

public class TaskExecutionHistoryEntry
{
    public Guid Id { get; set; }
    public Guid TaskId { get; set; }
    public WorkTask Task { get; set; } = null!;
    public Guid UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string Descricao { get; set; } = "";
    public DateTime DataHoraUtc { get; set; }
}
