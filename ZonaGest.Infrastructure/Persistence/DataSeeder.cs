using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZonaGest.Domain;
using ZonaGest.Domain.Entities;

namespace ZonaGest.Infrastructure.Persistence;

public static class DataSeeder
{
    public static async Task SeedAsync(ZonaGestDbContext db, PasswordHasher<AppUser> passwordHasher, CancellationToken ct = default)
    {
        if (await db.Users.AnyAsync(ct)) return;

        var adminId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var funcId = Guid.Parse("22222222-2222-2222-2222-222222222222");
        var empAdmin = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        var empFunc = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
        var env1 = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
        var env2 = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
        var tpl1 = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
        var tpl2 = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");

        var adminUser = new AppUser
        {
            Id = adminId,
            TenantAdminId = adminId,
            Email = "admin@zonagest.com",
            FullName = "Ana Administradora",
            Matricula = "A-001",
            Profile = UserProfileType.ADMIN,
            Status = EntityStatusType.ATIVO,
            PasswordHash = passwordHasher.HashPassword(new AppUser(), "Admin@123"),
        };
        var funcUser = new AppUser
        {
            Id = funcId,
            TenantAdminId = adminId,
            Email = "func@zonagest.com",
            FullName = "Bruno Funcionário",
            Matricula = "F-100",
            Profile = UserProfileType.FUNCIONARIO,
            Status = EntityStatusType.ATIVO,
            PasswordHash = passwordHasher.HashPassword(new AppUser(), "Func@123"),
        };

        db.Users.AddRange(adminUser, funcUser);

        db.WorkEnvironments.AddRange(
            new WorkEnvironment
            {
                Id = env1,
                TenantAdminId = adminId,
                Nome = "Linha de produção A",
                Codigo = "LPA-01",
                Unidade = "SP-1",
                Setor = "Produção",
                Tipo = "Industrial",
                Descricao = "Área principal de montagem.",
                Criticidade = EnvironmentCriticalityType.ALTA,
                Status = EntityStatusType.ATIVO,
            },
            new WorkEnvironment
            {
                Id = env2,
                TenantAdminId = adminId,
                Nome = "Depósito frio",
                Codigo = "DEP-C",
                Unidade = "SP-1",
                Setor = "Logística",
                Tipo = "Armazenagem",
                Descricao = "Câmara refrigerada.",
                Criticidade = EnvironmentCriticalityType.CRITICA,
                Status = EntityStatusType.ATIVO,
            });

        db.Employees.AddRange(
            new Employee { Id = empAdmin, UserId = adminId, Cargo = "Gestão", Turno = "Administrativo", Telefone = "(11) 90000-0001" },
            new Employee { Id = empFunc, UserId = funcId, Cargo = "Operador", Turno = "Manhã", Telefone = "(11) 90000-0002" });

        db.EmployeeEnvironments.AddRange(
            new EmployeeEnvironmentLink { EmployeeId = empAdmin, EnvironmentId = env1 },
            new EmployeeEnvironmentLink { EmployeeId = empAdmin, EnvironmentId = env2 },
            new EmployeeEnvironmentLink { EmployeeId = empFunc, EnvironmentId = env1 });

        var template1 = new TaskTemplate
        {
            Id = tpl1,
            TenantAdminId = adminId,
            Nome = "Inspeção de segurança",
            Descricao = "Checklist padrão de EPI e rotas.",
            Categoria = "Segurança",
            Prioridade = TaskPriorityType.ALTA,
            DuracaoEstimadaMinutos = 30,
            ExigeChecklist = true,
            ExigeEvidencia = false,
            Status = EntityStatusType.ATIVO,
        };
        var template2 = new TaskTemplate
        {
            Id = tpl2,
            TenantAdminId = adminId,
            Nome = "Higienização",
            Descricao = "Limpeza conforme POP.",
            Categoria = "Qualidade",
            Prioridade = TaskPriorityType.MEDIA,
            DuracaoEstimadaMinutos = 45,
            AmbienteCompativelId = env2,
            ExigeChecklist = false,
            ExigeEvidencia = true,
            Status = EntityStatusType.ATIVO,
        };
        db.TaskTemplates.AddRange(template1, template2);
        db.TaskTemplateChecklistItens.AddRange(
            new TaskTemplateChecklistItem { Id = Guid.NewGuid(), TaskTemplateId = tpl1, Ordem = 0, Texto = "Extintores OK" },
            new TaskTemplateChecklistItem { Id = Guid.NewGuid(), TaskTemplateId = tpl1, Ordem = 1, Texto = "Rotas desobstruídas" });

        var now = DateTime.UtcNow;
        db.Tasks.AddRange(
            new WorkTask
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1"),
                TenantAdminId = adminId,
                Titulo = "Inspeção matinal — Linha A",
                Descricao = "Executar checklist tpl-1.",
                AmbienteId = env1,
                TaskTemplateId = tpl1,
                ResponsavelUserId = funcId,
                Prioridade = TaskPriorityType.ALTA,
                Status = TaskStatusType.ATRIBUIDA,
                DataCriacaoUtc = now.AddDays(-1),
                PrazoUtc = now.AddHours(1),
            },
            new WorkTask
            {
                Id = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2"),
                TenantAdminId = adminId,
                Titulo = "Conferência depósito",
                Descricao = "Verificar temperatura e lacres.",
                AmbienteId = env2,
                TaskTemplateId = tpl2,
                ResponsavelUserId = funcId,
                Prioridade = TaskPriorityType.MEDIA,
                Status = TaskStatusType.ATRASADA,
                DataCriacaoUtc = now.AddDays(-2),
                PrazoUtc = now.AddHours(-1),
            });

        db.Notifications.AddRange(
            new NotificationEntity
            {
                Id = Guid.NewGuid(),
                UsuarioId = funcId,
                Titulo = "Bem-vindo ao ZonaGest",
                Mensagem = "Use func@zonagest.com para testar o perfil funcionário.",
                Tipo = NotificationTypeEnum.GERAL,
                Lida = false,
                DataHoraUtc = now,
            },
            new NotificationEntity
            {
                Id = Guid.NewGuid(),
                UsuarioId = adminId,
                Titulo = "Resumo do dia",
                Mensagem = "Há tarefas pendentes de atribuição.",
                Tipo = NotificationTypeEnum.GERAL,
                Lida = true,
                DataHoraUtc = now.AddDays(-1),
            });

        await db.SaveChangesAsync(ct);
    }
}
