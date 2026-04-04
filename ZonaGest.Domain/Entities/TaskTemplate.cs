namespace ZonaGest.Domain.Entities;

public class TaskTemplate
{
    public Guid Id { get; set; }
    public Guid TenantAdminId { get; set; }
    public string Nome { get; set; } = "";
    public string Descricao { get; set; } = "";
    public string Categoria { get; set; } = "";
    public TaskPriorityType Prioridade { get; set; }
    public int DuracaoEstimadaMinutos { get; set; }
    public Guid? AmbienteCompativelId { get; set; }
    public WorkEnvironment? AmbienteCompativel { get; set; }
    public bool ExigeChecklist { get; set; }
    public bool ExigeEvidencia { get; set; }
    public EntityStatusType Status { get; set; }

    public ICollection<TaskTemplateChecklistItem> ChecklistItens { get; set; } = new List<TaskTemplateChecklistItem>();
}
