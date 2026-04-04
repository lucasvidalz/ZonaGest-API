using Microsoft.EntityFrameworkCore;
using ZonaGest.Domain.Entities;

namespace ZonaGest.Infrastructure.Persistence;

public class ZonaGestDbContext(DbContextOptions<ZonaGestDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeEnvironmentLink> EmployeeEnvironments => Set<EmployeeEnvironmentLink>();
    public DbSet<WorkEnvironment> WorkEnvironments => Set<WorkEnvironment>();
    public DbSet<TaskTemplate> TaskTemplates => Set<TaskTemplate>();
    public DbSet<TaskTemplateChecklistItem> TaskTemplateChecklistItens => Set<TaskTemplateChecklistItem>();
    public DbSet<WorkTask> Tasks => Set<WorkTask>();
    public DbSet<TaskExecutionHistoryEntry> TaskExecutionHistory => Set<TaskExecutionHistoryEntry>();
    public DbSet<NotificationEntity> Notifications => Set<NotificationEntity>();
    public DbSet<OccurrenceEntity> Occurrences => Set<OccurrenceEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppUser>(e =>
        {
            e.ToTable("users");
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantAdminId).IsRequired();
            e.Property(x => x.Email).HasMaxLength(320).IsRequired();
            e.Property(x => x.PasswordHash).HasMaxLength(500).IsRequired();
            e.Property(x => x.FullName).HasMaxLength(200).IsRequired();
            e.Property(x => x.Matricula).HasMaxLength(50).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasIndex(x => x.TenantAdminId);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.TenantAdminId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Employee).WithOne(x => x.User).HasForeignKey<Employee>(x => x.UserId);
        });

        modelBuilder.Entity<Employee>(e =>
        {
            e.ToTable("employees");
            e.HasKey(x => x.Id);
            e.Property(x => x.Cargo).HasMaxLength(120);
            e.Property(x => x.Turno).HasMaxLength(80);
            e.Property(x => x.Telefone).HasMaxLength(40);
        });

        modelBuilder.Entity<WorkEnvironment>(e =>
        {
            e.ToTable("work_environments");
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantAdminId).IsRequired();
            e.HasIndex(x => x.TenantAdminId);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.TenantAdminId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Nome).HasMaxLength(200).IsRequired();
            e.Property(x => x.Codigo).HasMaxLength(80).IsRequired();
            e.Property(x => x.Unidade).HasMaxLength(120);
            e.Property(x => x.Setor).HasMaxLength(120);
            e.Property(x => x.Tipo).HasMaxLength(120);
            e.Property(x => x.Descricao).HasMaxLength(2000);
        });

        modelBuilder.Entity<EmployeeEnvironmentLink>(e =>
        {
            e.ToTable("employee_environments");
            e.HasKey(x => new { x.EmployeeId, x.EnvironmentId });
            e.HasOne(x => x.Employee).WithMany(x => x.EnvironmentLinks).HasForeignKey(x => x.EmployeeId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Environment).WithMany(x => x.EmployeeLinks).HasForeignKey(x => x.EnvironmentId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TaskTemplate>(e =>
        {
            e.ToTable("task_templates");
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantAdminId).IsRequired();
            e.HasIndex(x => x.TenantAdminId);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.TenantAdminId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Nome).HasMaxLength(200).IsRequired();
            e.Property(x => x.Descricao).HasMaxLength(4000);
            e.Property(x => x.Categoria).HasMaxLength(120);
            e.HasOne(x => x.AmbienteCompativel).WithMany().HasForeignKey(x => x.AmbienteCompativelId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<TaskTemplateChecklistItem>(e =>
        {
            e.ToTable("task_template_checklist_itens");
            e.HasKey(x => x.Id);
            e.Property(x => x.Texto).HasMaxLength(500).IsRequired();
            e.HasOne(x => x.TaskTemplate).WithMany(x => x.ChecklistItens).HasForeignKey(x => x.TaskTemplateId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<WorkTask>(e =>
        {
            e.ToTable("work_tasks");
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantAdminId).IsRequired();
            e.HasIndex(x => x.TenantAdminId);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.TenantAdminId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Titulo).HasMaxLength(300).IsRequired();
            e.Property(x => x.Descricao).HasMaxLength(4000);
            e.Property(x => x.Observacao).HasMaxLength(4000);
            e.Property(x => x.MotivoPausa).HasMaxLength(1000);
            e.HasOne(x => x.Ambiente).WithMany().HasForeignKey(x => x.AmbienteId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.TaskTemplate).WithMany().HasForeignKey(x => x.TaskTemplateId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Responsavel).WithMany().HasForeignKey(x => x.ResponsavelUserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TaskExecutionHistoryEntry>(e =>
        {
            e.ToTable("task_execution_history");
            e.HasKey(x => x.Id);
            e.Property(x => x.Descricao).HasMaxLength(2000).IsRequired();
            e.HasOne(x => x.Task).WithMany().HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<NotificationEntity>(e =>
        {
            e.ToTable("notifications");
            e.HasKey(x => x.Id);
            e.Property(x => x.Titulo).HasMaxLength(300).IsRequired();
            e.Property(x => x.Mensagem).HasMaxLength(4000).IsRequired();
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OccurrenceEntity>(e =>
        {
            e.ToTable("occurrences");
            e.HasKey(x => x.Id);
            e.Property(x => x.TenantAdminId).IsRequired();
            e.HasIndex(x => x.TenantAdminId);
            e.HasOne<AppUser>().WithMany().HasForeignKey(x => x.TenantAdminId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Descricao).HasMaxLength(4000).IsRequired();
            e.HasOne(x => x.Tarefa).WithMany().HasForeignKey(x => x.TarefaId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Usuario).WithMany().HasForeignKey(x => x.UsuarioId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Ambiente).WithMany().HasForeignKey(x => x.AmbienteId).OnDelete(DeleteBehavior.Restrict);
        });

    }
}
