using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZonaGest.Domain;
using ZonaGest.Domain.Entities;

namespace ZonaGest.Infrastructure.Persistence;

/// <summary>
/// Dados extras para testes de performance/UI (apenas desenvolvimento).
/// Executa se houver poucas tarefas no banco; idempotente por contagem.
/// </summary>
public static class DevBulkDataSeeder
{
    private const int SkipWhenTaskCountAtLeast = 300;

    private static readonly string[] Setores = ["Produção", "Logística", "Manutenção", "Qualidade", "Expedição"];
    private static readonly string[] Turnos = ["Manhã", "Tarde", "Noite", "Administrativo"];
    private static readonly string[] Cargos = ["Operador", "Técnico", "Auxiliar", "Supervisor", "Conferente"];
    private static readonly TaskStatusType[] TaskStatuses =
    [
        TaskStatusType.PENDENTE,
        TaskStatusType.ATRIBUIDA,
        TaskStatusType.VISUALIZADA,
        TaskStatusType.EM_ANDAMENTO,
        TaskStatusType.PAUSADA,
        TaskStatusType.CONCLUIDA,
        TaskStatusType.ATRASADA,
        TaskStatusType.CANCELADA,
    ];

    public static async Task SeedAsync(
        ZonaGestDbContext db,
        PasswordHasher<AppUser> passwordHasher,
        CancellationToken ct = default)
    {
        if (await db.Tasks.CountAsync(ct) >= SkipWhenTaskCountAtLeast)
            return;

        var admin = await db.Users.AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == "admin@zonagest.com", ct);
        if (admin is null)
            return;

        var adminId = admin.Id;
        var rng = new Random(42);
        var now = DateTime.UtcNow;
        var funcPassword = passwordHasher.HashPassword(new AppUser(), "Func@123");

        var workerUsers = await db.Users.AsNoTracking()
            .Where(u => u.TenantAdminId == adminId && u.Profile == UserProfileType.FUNCIONARIO)
            .ToListAsync(ct);

        if (workerUsers.Count < 12)
        {
            var newUsers = new List<AppUser>();
            var newEmployees = new List<Employee>();
            for (var i = workerUsers.Count; i < 12; i++)
            {
                var userId = Guid.NewGuid();
                var empId = Guid.NewGuid();
                newUsers.Add(new AppUser
                {
                    Id = userId,
                    TenantAdminId = adminId,
                    Email = $"func{i + 1}@zonagest.com",
                    FullName = $"Funcionário Teste {i + 1}",
                    Matricula = $"F-{100 + i}",
                    Profile = UserProfileType.FUNCIONARIO,
                    Status = EntityStatusType.ATIVO,
                    PasswordHash = funcPassword,
                });
                newEmployees.Add(new Employee
                {
                    Id = empId,
                    UserId = userId,
                    Cargo = Cargos[i % Cargos.Length],
                    Turno = Turnos[i % Turnos.Length],
                    Telefone = $"(11) 9{8000 + i:D4}",
                });
            }

            db.Users.AddRange(newUsers);
            db.Employees.AddRange(newEmployees);
            await db.SaveChangesAsync(ct);
            workerUsers = await db.Users.AsNoTracking()
                .Where(u => u.TenantAdminId == adminId && u.Profile == UserProfileType.FUNCIONARIO)
                .ToListAsync(ct);
        }

        var workerIds = workerUsers.Select(u => u.Id).ToList();

        var envCount = await db.WorkEnvironments.CountAsync(e => e.TenantAdminId == adminId, ct);
        if (envCount < 25)
        {
            var envs = new List<WorkEnvironment>();
            for (var i = envCount; i < 25; i++)
            {
                envs.Add(new WorkEnvironment
                {
                    Id = Guid.NewGuid(),
                    TenantAdminId = adminId,
                    Nome = $"Ambiente operacional {i + 1}",
                    Codigo = $"AMB-{i + 1:D3}",
                    Unidade = $"UN-{(i % 3) + 1}",
                    Setor = Setores[i % Setores.Length],
                    Tipo = i % 2 == 0 ? "Industrial" : "Armazenagem",
                    Descricao = $"Área de teste #{i + 1} para carga de dados.",
                    Criticidade = (EnvironmentCriticalityType)(i % 4),
                    Status = EntityStatusType.ATIVO,
                });
            }

            db.WorkEnvironments.AddRange(envs);
            await db.SaveChangesAsync(ct);
        }

        var environmentIds = await db.WorkEnvironments.AsNoTracking()
            .Where(e => e.TenantAdminId == adminId)
            .Select(e => e.Id)
            .ToListAsync(ct);

        var tplCount = await db.TaskTemplates.CountAsync(t => t.TenantAdminId == adminId, ct);
        if (tplCount < 15)
        {
            var templates = new List<TaskTemplate>();
            var checklist = new List<TaskTemplateChecklistItem>();
            for (var i = tplCount; i < 15; i++)
            {
                var tplId = Guid.NewGuid();
                templates.Add(new TaskTemplate
                {
                    Id = tplId,
                    TenantAdminId = adminId,
                    Nome = $"Modelo de tarefa {i + 1}",
                    Descricao = $"Procedimento padrão #{i + 1}.",
                    Categoria = i % 2 == 0 ? "Operacional" : "Segurança",
                    Prioridade = (TaskPriorityType)(i % 4),
                    DuracaoEstimadaMinutos = 20 + i * 5,
                    AmbienteCompativelId = environmentIds[rng.Next(environmentIds.Count)],
                    ExigeChecklist = i % 3 == 0,
                    ExigeEvidencia = i % 4 == 0,
                    Status = EntityStatusType.ATIVO,
                });
                for (var c = 0; c < 3; c++)
                {
                    checklist.Add(new TaskTemplateChecklistItem
                    {
                        Id = Guid.NewGuid(),
                        TaskTemplateId = tplId,
                        Ordem = c,
                        Texto = $"Item checklist {c + 1} — modelo {i + 1}",
                    });
                }
            }

            db.TaskTemplates.AddRange(templates);
            db.TaskTemplateChecklistItens.AddRange(checklist);
            await db.SaveChangesAsync(ct);
        }

        var templateIds = await db.TaskTemplates.AsNoTracking()
            .Where(t => t.TenantAdminId == adminId)
            .Select(t => t.Id)
            .ToListAsync(ct);

        var employees = await db.Employees.AsNoTracking().ToListAsync(ct);
        var links = new List<EmployeeEnvironmentLink>();
        foreach (var emp in employees)
        {
            var take = rng.Next(2, Math.Min(6, environmentIds.Count + 1));
            foreach (var envId in environmentIds.OrderBy(_ => rng.Next()).Take(take))
            {
                if (links.Any(l => l.EmployeeId == emp.Id && l.EnvironmentId == envId))
                    continue;
                links.Add(new EmployeeEnvironmentLink { EmployeeId = emp.Id, EnvironmentId = envId });
            }
        }

        db.EmployeeEnvironments.AddRange(links);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            // vínculos já existentes
        }

        var tasks = new List<WorkTask>();
        var targetTasks = 350;
        for (var i = 0; i < targetTasks; i++)
        {
            var status = TaskStatuses[rng.Next(TaskStatuses.Length)];
            var created = now.AddDays(-rng.Next(0, 60)).AddHours(-rng.Next(0, 24));
            DateTime? prazo = created.AddHours(rng.Next(4, 96));
            DateTime? inicio = null;
            DateTime? conclusao = null;
            string? observacao = null;
            string? motivoPausa = null;

            if (status is TaskStatusType.EM_ANDAMENTO or TaskStatusType.PAUSADA or TaskStatusType.CONCLUIDA)
                inicio = created.AddHours(rng.Next(1, 12));
            if (status == TaskStatusType.CONCLUIDA)
                conclusao = inicio?.AddHours(rng.Next(1, 8)) ?? created.AddHours(2);
            if (status == TaskStatusType.PAUSADA)
                motivoPausa = "Pausa operacional (dados de teste)";
            if (status == TaskStatusType.ATRASADA)
                prazo = now.AddHours(-rng.Next(1, 72));
            if (rng.Next(4) == 0)
                observacao = "Observação gerada para teste de volume.";

            tasks.Add(new WorkTask
            {
                Id = Guid.NewGuid(),
                TenantAdminId = adminId,
                Titulo = $"Tarefa de teste #{i + 1}",
                Descricao = $"Descrição da tarefa {i + 1} para validação de listagens e relatórios.",
                AmbienteId = environmentIds[rng.Next(environmentIds.Count)],
                TaskTemplateId = templateIds[rng.Next(templateIds.Count)],
                ResponsavelUserId = workerIds[rng.Next(workerIds.Count)],
                Prioridade = (TaskPriorityType)(rng.Next(4)),
                Status = status,
                DataCriacaoUtc = created,
                PrazoUtc = prazo,
                DataInicioUtc = inicio,
                DataConclusaoUtc = conclusao,
                Observacao = observacao,
                MotivoPausa = motivoPausa,
            });
        }

        const int batch = 100;
        for (var offset = 0; offset < tasks.Count; offset += batch)
        {
            db.Tasks.AddRange(tasks.Skip(offset).Take(batch));
            await db.SaveChangesAsync(ct);
        }

        var taskIds = await db.Tasks.AsNoTracking()
            .Where(t => t.TenantAdminId == adminId)
            .Select(t => new { t.Id, t.ResponsavelUserId, t.Status, t.DataCriacaoUtc })
            .ToListAsync(ct);

        var history = new List<TaskExecutionHistoryEntry>();
        foreach (var t in taskIds.Where(t =>
                     t.Status is TaskStatusType.EM_ANDAMENTO or TaskStatusType.PAUSADA
                         or TaskStatusType.CONCLUIDA or TaskStatusType.VISUALIZADA))
        {
            var entries = rng.Next(1, 5);
            for (var h = 0; h < entries; h++)
            {
                history.Add(new TaskExecutionHistoryEntry
                {
                    Id = Guid.NewGuid(),
                    TaskId = t.Id,
                    UserId = t.ResponsavelUserId,
                    Descricao = h switch
                    {
                        0 => "Iniciou a tarefa",
                        1 => "Pausou: verificação",
                        2 => "Retomou execução",
                        _ => "Registro de acompanhamento",
                    },
                    DataHoraUtc = t.DataCriacaoUtc.AddHours(h + 1),
                });
            }
        }

        for (var offset = 0; offset < history.Count; offset += batch)
        {
            db.TaskExecutionHistory.AddRange(history.Skip(offset).Take(batch));
            await db.SaveChangesAsync(ct);
        }

        var notifications = new List<NotificationEntity>();
        var notifTypes = Enum.GetValues<NotificationTypeEnum>();
        for (var i = 0; i < 180; i++)
        {
            var userId = i % 3 == 0 ? adminId : workerIds[rng.Next(workerIds.Count)];
            notifications.Add(new NotificationEntity
            {
                Id = Guid.NewGuid(),
                UsuarioId = userId,
                Titulo = $"Aviso de teste #{i + 1}",
                Mensagem = $"Mensagem automática {i + 1} para teste de listagem e marcação como lida.",
                Tipo = notifTypes[rng.Next(notifTypes.Length)],
                Lida = rng.Next(3) == 0,
                DataHoraUtc = now.AddDays(-rng.Next(0, 30)).AddMinutes(-rng.Next(0, 1440)),
            });
        }

        for (var offset = 0; offset < notifications.Count; offset += batch)
        {
            db.Notifications.AddRange(notifications.Skip(offset).Take(batch));
            await db.SaveChangesAsync(ct);
        }

        var occurrenceTypes = Enum.GetValues<OccurrenceTypeEnum>();
        var occurrenceStatuses = Enum.GetValues<OccurrenceStatusType>();
        var occurrences = new List<OccurrenceEntity>();
        var sampleTaskIds = taskIds.OrderBy(_ => rng.Next()).Take(80).Select(t => t.Id).ToList();
        for (var i = 0; i < 90; i++)
        {
            var userId = workerIds[rng.Next(workerIds.Count)];
            occurrences.Add(new OccurrenceEntity
            {
                Id = Guid.NewGuid(),
                TenantAdminId = adminId,
                TarefaId = rng.Next(3) == 0 ? null : sampleTaskIds[rng.Next(sampleTaskIds.Count)],
                UsuarioId = userId,
                AmbienteId = environmentIds[rng.Next(environmentIds.Count)],
                Tipo = occurrenceTypes[rng.Next(occurrenceTypes.Length)],
                Descricao = $"Ocorrência de teste #{i + 1} registrada para validação do painel admin.",
                DataHoraUtc = now.AddDays(-rng.Next(0, 45)),
                Status = occurrenceStatuses[rng.Next(occurrenceStatuses.Length)],
            });
        }

        db.Occurrences.AddRange(occurrences);
        await db.SaveChangesAsync(ct);
    }
}
