namespace ZonaGest.Domain.Entities;

public class TaskTemplateChecklistItem
{
    public Guid Id { get; set; }
    public Guid TaskTemplateId { get; set; }
    public TaskTemplate TaskTemplate { get; set; } = null!;
    public int Ordem { get; set; }
    public string Texto { get; set; } = "";
}
