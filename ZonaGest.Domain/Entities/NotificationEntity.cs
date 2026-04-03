namespace ZonaGest.Domain.Entities;

public class NotificationEntity
{
    public Guid Id { get; set; }
    public Guid UsuarioId { get; set; }
    public AppUser Usuario { get; set; } = null!;
    public string Titulo { get; set; } = "";
    public string Mensagem { get; set; } = "";
    public NotificationTypeEnum Tipo { get; set; }
    public bool Lida { get; set; }
    public DateTime DataHoraUtc { get; set; }
}
