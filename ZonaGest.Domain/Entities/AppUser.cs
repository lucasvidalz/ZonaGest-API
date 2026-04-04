namespace ZonaGest.Domain.Entities;

public class AppUser
{
    public Guid Id { get; set; }
    /// <summary>Administrador dono do espaço lógico. Para perfil ADMIN, igual a <see cref="Id"/>.</summary>
    public Guid TenantAdminId { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Matricula { get; set; } = "";
    public UserProfileType Profile { get; set; }
    public EntityStatusType Status { get; set; }

    public Employee? Employee { get; set; }
}
