using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ZonaGest.Application;
using ZonaGest.Application.Abstractions;
using ZonaGest.Application.Dtos;
using ZonaGest.Domain;
using ZonaGest.Domain.Entities;
using ZonaGest.Infrastructure.Persistence;

namespace ZonaGest.Infrastructure.Services;

public class ZonaGestAppService(
    ZonaGestDbContext db,
    IJwtTokenService jwt,
    PasswordHasher<AppUser> passwordHasher) : IZonaGestAppService
{
    private static long ToMillis(DateTime utc) =>
        new DateTimeOffset(DateTime.SpecifyKind(utc, DateTimeKind.Utc)).ToUnixTimeMilliseconds();

    private static DateTime FromMillis(long ms) => DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime;

    private static UserDto MapUser(AppUser u) =>
        new(
            u.Id.ToString(),
            u.FullName ?? "",
            u.Email ?? "",
            u.Profile,
            u.Matricula ?? "",
            u.Status,
            u.MustChangePassword);

    private static EnvironmentDto MapEnv(WorkEnvironment e) =>
        new(e.Id.ToString(), e.Nome, e.Codigo, e.Unidade, e.Setor, e.Tipo, e.Descricao, e.Criticidade, e.Status);

    private static TaskTemplateDto MapTpl(TaskTemplate t) =>
        new(
            t.Id.ToString(),
            t.Nome,
            t.Descricao,
            t.Categoria,
            t.Prioridade,
            t.DuracaoEstimadaMinutos,
            t.AmbienteCompativelId?.ToString(),
            t.ExigeChecklist,
            t.ExigeEvidencia,
            t.Status,
            t.ChecklistItens.OrderBy(c => c.Ordem).Select(c => c.Texto).ToList());

    private static TaskItemDto MapTask(WorkTask t) =>
        new(
            t.Id.ToString(),
            t.Titulo,
            t.Descricao,
            t.AmbienteId.ToString(),
            t.TaskTemplateId.ToString(),
            t.ResponsavelUserId.ToString(),
            t.Prioridade,
            t.Status,
            ToMillis(t.DataCriacaoUtc),
            t.PrazoUtc is { } p ? ToMillis(p) : null,
            t.DataInicioUtc is { } di ? ToMillis(di) : null,
            t.DataConclusaoUtc is { } dc ? ToMillis(dc) : null,
            t.Observacao,
            t.MotivoPausa);

    private async Task<Guid> RequireTenantAdminIdAsync(CurrentUser current, CancellationToken ct)
    {
        if (current.IsAdmin) return current.Id;
        var tid = await db.Users.AsNoTracking()
            .Where(u => u.Id == current.Id)
            .Select(u => u.TenantAdminId)
            .FirstOrDefaultAsync(ct);
        if (tid == Guid.Empty)
            throw new UnauthorizedAccessException();
        return tid;
    }

    public async Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken ct = default)
    {
        var email = request.Email.Trim();
        var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower(), ct);
        if (user == null) return null;
        if (string.IsNullOrEmpty(user.PasswordHash)) return null;

        PasswordVerificationResult verifyResult;
        try
        {
            verifyResult = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        }
        catch (FormatException)
        {
            return null;
        }

        if (verifyResult == PasswordVerificationResult.Failed) return null;
        if (user.Status != EntityStatusType.ATIVO) return null;

        var token = jwt.CreateToken(user.Id, user.Profile);
        return new LoginResponseDto(token, MapUser(user));
    }

    public async Task ChangePasswordAsync(CurrentUser current, ChangePasswordRequestDto request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 6)
            throw new ArgumentException("A nova senha deve ter pelo menos 6 caracteres.");

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == current.Id, ct)
            ?? throw new UnauthorizedAccessException();

        if (string.IsNullOrEmpty(user.PasswordHash))
            throw new InvalidOperationException("Utilizador sem senha definida.");

        var verify = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (verify == PasswordVerificationResult.Failed)
            throw new ArgumentException("Senha atual incorreta.");

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.MustChangePassword = false;
        await db.SaveChangesAsync(ct);
    }

    public async Task<LoginResponseDto?> RegisterAdminAsync(RegisterAdminRequestDto request, CancellationToken ct = default)
    {
        var email = request.Email.Trim();
        var fullName = request.FullName.Trim();
        var matricula = request.Matricula.Trim();
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Informe o nome completo.");
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Informe o e-mail.");
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            throw new ArgumentException("A senha deve ter pelo menos 6 caracteres.");
        if (string.IsNullOrWhiteSpace(matricula))
            throw new ArgumentException("Informe a matrícula.");

        if (await db.Users.AnyAsync(u => u.Email.ToLower() == email.ToLower(), ct))
            return null;

        var user = new AppUser
        {
            Id = Guid.NewGuid(),
            Email = email,
            FullName = fullName,
            Matricula = matricula,
            Profile = UserProfileType.ADMIN,
            Status = EntityStatusType.ATIVO,
            PasswordHash = passwordHasher.HashPassword(new AppUser(), request.Password),
            MustChangePassword = false,
        };
        user.TenantAdminId = user.Id;
        db.Users.Add(user);
        await db.SaveChangesAsync(ct);

        var token = jwt.CreateToken(user.Id, user.Profile);
        return new LoginResponseDto(token, MapUser(user));
    }

    public async Task<PagedResultDto<UserDto>> GetUsersAsync(
        CurrentUser current, int page, int pageSize, CancellationToken ct = default)
    {
        if (!current.IsAdmin)
            return Pagination.Create(Array.Empty<UserDto>(), 0, 1, pageSize);
        var q = db.Users.AsNoTracking()
            .Where(u => u.TenantAdminId == current.Id)
            .OrderBy(u => u.FullName);
        var (p, ps) = Pagination.Normalize(page, pageSize);
        var total = await q.CountAsync(ct);
        var list = await q.Skip((p - 1) * ps).Take(ps).ToListAsync(ct);
        return Pagination.Create(list.Select(MapUser).ToList(), total, p, ps);
    }

    public async Task<UserDto?> GetUserByIdAsync(CurrentUser current, string userId, CancellationToken ct = default)
    {
        if (!Guid.TryParse(userId, out var id)) return null;
        if (current.IsAdmin)
        {
            var u = await db.Users.AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == id && x.TenantAdminId == current.Id, ct);
            return u == null ? null : MapUser(u);
        }

        if (current.Id != id) return null;
        var self = await db.Users.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return self == null ? null : MapUser(self);
    }

    public async Task<PagedResultDto<EmployeeDto>> GetEmployeesAsync(
        CurrentUser current, int page, int pageSize, CancellationToken ct = default)
    {
        if (!current.IsAdmin)
            return Pagination.Create(Array.Empty<EmployeeDto>(), 0, 1, pageSize);
        var q = db.Employees
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.EnvironmentLinks)
            .Where(e => e.User.TenantAdminId == current.Id)
            .OrderBy(e => e.User.FullName);
        var (p, ps) = Pagination.Normalize(page, pageSize);
        var total = await q.CountAsync(ct);
        var list = await q.Skip((p - 1) * ps).Take(ps).ToListAsync(ct);
        var items = list.Select(e => new EmployeeDto(
            e.Id.ToString(),
            e.UserId.ToString(),
            e.Cargo,
            e.Turno,
            e.Telefone,
            e.EnvironmentLinks.Select(l => l.EnvironmentId.ToString()).ToList())).ToList();
        return Pagination.Create(items, total, p, ps);
    }

    public async Task UpsertEmployeeAsync(CurrentUser current, EmployeeUpsertRequestDto dto, CancellationToken ct = default)
    {
        if (!current.IsAdmin) throw new UnauthorizedAccessException();

        Guid userId = dto.UserId != null && Guid.TryParse(dto.UserId, out var u0) ? u0 : Guid.NewGuid();
        Guid employeeId = dto.EmployeeId != null && Guid.TryParse(dto.EmployeeId, out var e0) ? e0 : Guid.NewGuid();

        var existingEmp = await db.Employees.Include(e => e.User).Include(e => e.EnvironmentLinks)
            .FirstOrDefaultAsync(e => e.Id == employeeId && e.User.TenantAdminId == current.Id, ct);

        if (existingEmp == null && (string.IsNullOrWhiteSpace(dto.InitialPassword) || dto.InitialPassword!.Length < 6))
            throw new ArgumentException("Informe uma senha inicial com pelo menos 6 caracteres.");

        var defaultPwd = dto.InitialPassword!;
        if (existingEmp != null)
        {
            var usr = existingEmp.User;
            usr.FullName = dto.Name;
            usr.Email = dto.Email.Trim();
            usr.Matricula = dto.Matricula;
            usr.Profile = dto.Profile;
            usr.Status = EntityStatusType.ATIVO;
            existingEmp.Cargo = dto.Cargo;
            existingEmp.Turno = dto.Turno;
            existingEmp.Telefone = dto.Telefone;
            db.EmployeeEnvironments.RemoveRange(existingEmp.EnvironmentLinks);
            foreach (var aid in dto.AmbientesVinculadosIds ?? Array.Empty<string>())
            {
                if (Guid.TryParse(aid, out var envId) &&
                    await db.WorkEnvironments.AnyAsync(w => w.Id == envId && w.TenantAdminId == current.Id, ct))
                    db.EmployeeEnvironments.Add(new EmployeeEnvironmentLink { EmployeeId = existingEmp.Id, EnvironmentId = envId });
            }
        }
        else
        {
            // Novo membro da equipe: sempre funcionário; administradores criam conta pelo cadastro do app.
            var usr = new AppUser
            {
                Id = userId,
                TenantAdminId = current.Id,
                Email = dto.Email.Trim(),
                FullName = dto.Name,
                Matricula = dto.Matricula,
                Profile = UserProfileType.FUNCIONARIO,
                Status = EntityStatusType.ATIVO,
                PasswordHash = passwordHasher.HashPassword(new AppUser(), defaultPwd),
                MustChangePassword = true,
            };
            var emp = new Employee
            {
                Id = employeeId,
                UserId = usr.Id,
                Cargo = dto.Cargo,
                Turno = dto.Turno,
                Telefone = dto.Telefone,
            };
            db.Users.Add(usr);
            db.Employees.Add(emp);
            foreach (var aid in dto.AmbientesVinculadosIds ?? Array.Empty<string>())
            {
                if (Guid.TryParse(aid, out var envId) &&
                    await db.WorkEnvironments.AnyAsync(w => w.Id == envId && w.TenantAdminId == current.Id, ct))
                    db.EmployeeEnvironments.Add(new EmployeeEnvironmentLink { EmployeeId = emp.Id, EnvironmentId = envId });
            }
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteEmployeeAsync(CurrentUser current, string employeeId, CancellationToken ct = default)
    {
        if (!current.IsAdmin) throw new UnauthorizedAccessException();
        if (!Guid.TryParse(employeeId, out var eid)) return;
        var emp = await db.Employees.Include(e => e.User)
            .FirstOrDefaultAsync(e => e.Id == eid && e.User.TenantAdminId == current.Id, ct);
        if (emp == null) return;
        var uid = emp.UserId;
        var hasTasks = await db.Tasks.AnyAsync(t => t.TenantAdminId == current.Id && t.ResponsavelUserId == uid, ct);
        if (hasTasks) throw new InvalidOperationException("Não é possível excluir: há tarefas atribuídas a este usuário.");
        db.EmployeeEnvironments.RemoveRange(await db.EmployeeEnvironments.Where(x => x.EmployeeId == eid).ToListAsync(ct));
        db.Employees.Remove(emp);
        db.Users.Remove(emp.User);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResultDto<EnvironmentDto>> GetEnvironmentsAsync(
        CurrentUser current, int page, int pageSize, CancellationToken ct = default)
    {
        IQueryable<WorkEnvironment> q;
        if (current.IsAdmin)
        {
            q = db.WorkEnvironments.AsNoTracking().Where(e => e.TenantAdminId == current.Id);
        }
        else
        {
            var tenant = await RequireTenantAdminIdAsync(current, ct);
            var allowedEnvIds = db.EmployeeEnvironments
                .Where(link => db.Employees.Any(em => em.Id == link.EmployeeId && em.UserId == current.Id))
                .Select(link => link.EnvironmentId)
                .Distinct();
            q = db.WorkEnvironments.AsNoTracking()
                .Where(e => e.TenantAdminId == tenant && allowedEnvIds.Contains(e.Id));
        }

        var ordered = q.OrderBy(e => e.Nome);
        var (p, ps) = Pagination.Normalize(page, pageSize);
        var total = await ordered.CountAsync(ct);
        var list = await ordered.Skip((p - 1) * ps).Take(ps).ToListAsync(ct);
        return Pagination.Create(list.Select(MapEnv).ToList(), total, p, ps);
    }

    public async Task UpsertEnvironmentAsync(CurrentUser current, EnvironmentDto dto, CancellationToken ct = default)
    {
        if (!current.IsAdmin) throw new UnauthorizedAccessException();
        if (!Guid.TryParse(dto.Id, out var id)) id = Guid.NewGuid();
        var existing = await db.WorkEnvironments.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (existing != null)
        {
            if (existing.TenantAdminId != current.Id)
                throw new UnauthorizedAccessException();
            existing.Nome = dto.Nome;
            existing.Codigo = dto.Codigo;
            existing.Unidade = dto.Unidade;
            existing.Setor = dto.Setor;
            existing.Tipo = dto.Tipo;
            existing.Descricao = dto.Descricao;
            existing.Criticidade = dto.Criticidade;
            existing.Status = dto.Status;
        }
        else
        {
            db.WorkEnvironments.Add(new WorkEnvironment
            {
                Id = id,
                TenantAdminId = current.Id,
                Nome = dto.Nome,
                Codigo = dto.Codigo,
                Unidade = dto.Unidade,
                Setor = dto.Setor,
                Tipo = dto.Tipo,
                Descricao = dto.Descricao,
                Criticidade = dto.Criticidade,
                Status = dto.Status,
            });
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteEnvironmentAsync(CurrentUser current, string id, CancellationToken ct = default)
    {
        if (!current.IsAdmin) throw new UnauthorizedAccessException();
        if (!Guid.TryParse(id, out var eid)) return;
        var env = await db.WorkEnvironments.FirstOrDefaultAsync(e => e.Id == eid && e.TenantAdminId == current.Id, ct);
        if (env == null) return;
        var used = await db.Tasks.AnyAsync(t => t.AmbienteId == eid && t.TenantAdminId == current.Id, ct);
        if (used) throw new InvalidOperationException("Ambiente vinculado a tarefas.");
        var hasOccurrences = await db.Occurrences.AnyAsync(o => o.AmbienteId == eid && o.TenantAdminId == current.Id, ct);
        if (hasOccurrences) throw new InvalidOperationException("Não é possível excluir: há ocorrências registradas neste ambiente.");
        db.EmployeeEnvironments.RemoveRange(await db.EmployeeEnvironments.Where(x => x.EnvironmentId == eid).ToListAsync(ct));
        db.WorkEnvironments.Remove(env);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResultDto<TaskTemplateDto>> GetTaskTemplatesAsync(
        CurrentUser current, int page, int pageSize, CancellationToken ct = default)
    {
        var tenant = current.IsAdmin ? current.Id : await RequireTenantAdminIdAsync(current, ct);
        var (p, ps) = Pagination.Normalize(page, pageSize);
        var q = db.TaskTemplates.AsNoTracking()
            .Include(t => t.ChecklistItens)
            .Where(t => t.TenantAdminId == tenant)
            .OrderBy(t => t.Nome);
        var total = await q.CountAsync(ct);
        var list = await q.Skip((p - 1) * ps).Take(ps).ToListAsync(ct);
        return Pagination.Create(list.Select(MapTpl).ToList(), total, p, ps);
    }

    public async Task UpsertTaskTemplateAsync(CurrentUser current, TaskTemplateDto dto, CancellationToken ct = default)
    {
        if (!current.IsAdmin) throw new UnauthorizedAccessException();
        if (!Guid.TryParse(dto.Id, out var id)) id = Guid.NewGuid();
        Guid? compat = string.IsNullOrEmpty(dto.AmbienteCompativelId) || !Guid.TryParse(dto.AmbienteCompativelId, out var c)
            ? null
            : c;
        if (compat is { } cid &&
            !await db.WorkEnvironments.AnyAsync(w => w.Id == cid && w.TenantAdminId == current.Id, ct))
            throw new ArgumentException("Ambiente compatível inválido ou de outra organização.");
        var existing = await db.TaskTemplates.Include(t => t.ChecklistItens).FirstOrDefaultAsync(t => t.Id == id, ct);
        if (existing != null)
        {
            if (existing.TenantAdminId != current.Id)
                throw new UnauthorizedAccessException();
            existing.Nome = dto.Nome;
            existing.Descricao = dto.Descricao;
            existing.Categoria = dto.Categoria;
            existing.Prioridade = dto.Prioridade;
            existing.DuracaoEstimadaMinutos = dto.DuracaoEstimadaMinutos;
            existing.AmbienteCompativelId = compat;
            existing.ExigeChecklist = dto.ExigeChecklist;
            existing.ExigeEvidencia = dto.ExigeEvidencia;
            existing.Status = dto.Status;
            db.TaskTemplateChecklistItens.RemoveRange(existing.ChecklistItens);
            var ordem = 0;
            foreach (var texto in dto.ChecklistItens)
            {
                db.TaskTemplateChecklistItens.Add(new TaskTemplateChecklistItem
                {
                    Id = Guid.NewGuid(),
                    TaskTemplateId = existing.Id,
                    Ordem = ordem++,
                    Texto = texto,
                });
            }
        }
        else
        {
            var tpl = new TaskTemplate
            {
                Id = id,
                TenantAdminId = current.Id,
                Nome = dto.Nome,
                Descricao = dto.Descricao,
                Categoria = dto.Categoria,
                Prioridade = dto.Prioridade,
                DuracaoEstimadaMinutos = dto.DuracaoEstimadaMinutos,
                AmbienteCompativelId = compat,
                ExigeChecklist = dto.ExigeChecklist,
                ExigeEvidencia = dto.ExigeEvidencia,
                Status = dto.Status,
            };
            db.TaskTemplates.Add(tpl);
            var ordem = 0;
            foreach (var texto in dto.ChecklistItens)
            {
                db.TaskTemplateChecklistItens.Add(new TaskTemplateChecklistItem
                {
                    Id = Guid.NewGuid(),
                    TaskTemplateId = tpl.Id,
                    Ordem = ordem++,
                    Texto = texto,
                });
            }
        }
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteTaskTemplateAsync(CurrentUser current, string id, CancellationToken ct = default)
    {
        if (!current.IsAdmin) throw new UnauthorizedAccessException();
        if (!Guid.TryParse(id, out var tid)) return;
        var used = await db.Tasks.AnyAsync(t => t.TaskTemplateId == tid && t.TenantAdminId == current.Id, ct);
        if (used) throw new InvalidOperationException("Modelo usado em tarefas.");
        var tpl = await db.TaskTemplates.Include(t => t.ChecklistItens)
            .FirstOrDefaultAsync(t => t.Id == tid && t.TenantAdminId == current.Id, ct);
        if (tpl == null) return;
        db.TaskTemplateChecklistItens.RemoveRange(tpl.ChecklistItens);
        db.TaskTemplates.Remove(tpl);
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResultDto<TaskItemDto>> GetTasksAsync(
        CurrentUser current,
        int page,
        int pageSize,
        TaskStatusType? status = null,
        CancellationToken ct = default)
    {
        var tenant = current.IsAdmin ? current.Id : await RequireTenantAdminIdAsync(current, ct);
        IQueryable<WorkTask> q = db.Tasks.AsNoTracking().Where(t => t.TenantAdminId == tenant);
        if (!current.IsAdmin)
            q = q.Where(t => t.ResponsavelUserId == current.Id);
        if (status.HasValue)
            q = q.Where(t => t.Status == status.Value);
        var ordered = q.OrderByDescending(t => t.DataCriacaoUtc);
        var (p, ps) = Pagination.Normalize(page, pageSize);
        var total = await ordered.CountAsync(ct);
        var list = await ordered.Skip((p - 1) * ps).Take(ps).ToListAsync(ct);
        return Pagination.Create(list.Select(MapTask).ToList(), total, p, ps);
    }

    public async Task<TaskItemDto?> GetTaskByIdAsync(CurrentUser current, string taskId, CancellationToken ct = default)
    {
        if (!Guid.TryParse(taskId, out var tid)) return null;
        var tenant = current.IsAdmin ? current.Id : await RequireTenantAdminIdAsync(current, ct);
        IQueryable<WorkTask> q = db.Tasks.AsNoTracking().Where(t => t.Id == tid && t.TenantAdminId == tenant);
        if (!current.IsAdmin)
            q = q.Where(t => t.ResponsavelUserId == current.Id);
        var task = await q.FirstOrDefaultAsync(ct);
        return task == null ? null : MapTask(task);
    }

    public async Task CreateTaskAsync(CurrentUser current, TaskCreateRequestDto dto, CancellationToken ct = default)
    {
        if (!current.IsAdmin) throw new UnauthorizedAccessException();
        var id = dto.Id != null && Guid.TryParse(dto.Id, out var parsed) ? parsed : Guid.NewGuid();
        if (!Guid.TryParse(dto.AmbienteId, out var envId) || !Guid.TryParse(dto.TipoTarefaId, out var tplId) ||
            !Guid.TryParse(dto.ResponsavelUserId, out var respId))
            throw new ArgumentException("IDs inválidos.");
        if (!await db.WorkEnvironments.AnyAsync(w => w.Id == envId && w.TenantAdminId == current.Id, ct) ||
            !await db.TaskTemplates.AnyAsync(t => t.Id == tplId && t.TenantAdminId == current.Id, ct) ||
            !await db.Users.AnyAsync(u => u.Id == respId && u.TenantAdminId == current.Id, ct))
            throw new ArgumentException("Ambiente, modelo ou responsável inválido para esta organização.");
        var now = DateTime.UtcNow;
        var prazo = dto.PrazoMillis is { } pm ? FromMillis(pm) : (DateTime?)null;
        var task = new WorkTask
        {
            Id = id,
            TenantAdminId = current.Id,
            Titulo = dto.Titulo,
            Descricao = dto.Descricao,
            AmbienteId = envId,
            TaskTemplateId = tplId,
            ResponsavelUserId = respId,
            Prioridade = dto.Prioridade,
            Status = TaskStatusType.ATRIBUIDA,
            DataCriacaoUtc = now,
            PrazoUtc = prazo,
        };
        db.Tasks.Add(task);
        db.Notifications.Add(new NotificationEntity
        {
            Id = Guid.NewGuid(),
            UsuarioId = respId,
            Titulo = "Nova tarefa atribuída",
            Mensagem = $"Você recebeu: {dto.Titulo}",
            Tipo = NotificationTypeEnum.NOVA_TAREFA,
            Lida = false,
            DataHoraUtc = now,
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task PatchTaskStatusAsync(CurrentUser current, string taskId, TaskStatusPatchDto dto, CancellationToken ct = default)
    {
        if (!Guid.TryParse(taskId, out var tid)) return;
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == tid, ct);
        if (task == null) return;
        if (current.IsAdmin)
        {
            if (task.TenantAdminId != current.Id)
                throw new UnauthorizedAccessException();
        }
        else if (task.ResponsavelUserId != current.Id)
            throw new UnauthorizedAccessException();

        var now = DateTime.UtcNow;
        var start = task.DataInicioUtc;
        if (dto.Status == TaskStatusType.EM_ANDAMENTO && start == null)
            start = now;
        var end = dto.Status == TaskStatusType.CONCLUIDA ? now : task.DataConclusaoUtc;
        task.Status = dto.Status;
        task.Observacao = dto.Observacao ?? task.Observacao;
        task.MotivoPausa = dto.MotivoPausa ?? task.MotivoPausa;
        task.DataInicioUtc = start;
        task.DataConclusaoUtc = end;

        db.Notifications.Add(new NotificationEntity
        {
            Id = Guid.NewGuid(),
            UsuarioId = task.TenantAdminId,
            Titulo = "Status da tarefa",
            Mensagem = $"Tarefa \"{task.Titulo}\" agora: {dto.Status}",
            Tipo = NotificationTypeEnum.MUDANCA_STATUS,
            Lida = false,
            DataHoraUtc = now,
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResultDto<TaskHistoryEntryDto>> GetTaskHistoryAsync(
        CurrentUser current,
        int page,
        int pageSize,
        string? userIdFilter = null,
        CancellationToken ct = default)
    {
        IQueryable<TaskExecutionHistoryEntry> q = db.TaskExecutionHistory.AsNoTracking();
        if (current.IsAdmin)
        {
            var tenantTaskIds = db.Tasks.Where(t => t.TenantAdminId == current.Id).Select(t => t.Id);
            q = q.Where(h => tenantTaskIds.Contains(h.TaskId));
            if (!string.IsNullOrEmpty(userIdFilter) && Guid.TryParse(userIdFilter, out var uid) &&
                await db.Users.AnyAsync(u => u.Id == uid && u.TenantAdminId == current.Id, ct))
                q = q.Where(h => h.UserId == uid);
        }
        else
        {
            var tenant = await RequireTenantAdminIdAsync(current, ct);
            var tenantTaskIds = db.Tasks.Where(t => t.TenantAdminId == tenant).Select(t => t.Id);
            q = q.Where(h => h.UserId == current.Id && tenantTaskIds.Contains(h.TaskId));
        }

        var (p, ps) = Pagination.Normalize(page, pageSize);
        var ordered = q.OrderByDescending(h => h.DataHoraUtc);
        var total = await ordered.CountAsync(ct);
        var list = await ordered.Skip((p - 1) * ps).Take(ps).ToListAsync(ct);
        var items = list.Select(h => new TaskHistoryEntryDto(
            h.Id.ToString(),
            h.TaskId.ToString(),
            h.UserId.ToString(),
            h.Descricao,
            ToMillis(h.DataHoraUtc))).ToList();
        return Pagination.Create(items, total, p, ps);
    }

    public async Task AppendTaskHistoryAsync(CurrentUser current, string taskId, TaskHistoryCreateDto dto,
        CancellationToken ct = default)
    {
        if (!Guid.TryParse(taskId, out var tid)) return;
        var task = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tid, ct);
        if (task == null) return;
        if (current.IsAdmin)
        {
            if (task.TenantAdminId != current.Id)
                throw new UnauthorizedAccessException();
        }
        else if (task.ResponsavelUserId != current.Id)
            throw new UnauthorizedAccessException();
        db.TaskExecutionHistory.Add(new TaskExecutionHistoryEntry
        {
            Id = Guid.NewGuid(),
            TaskId = tid,
            UserId = current.Id,
            Descricao = dto.Descricao,
            DataHoraUtc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResultDto<NotificationDto>> GetNotificationsAsync(
        CurrentUser current, int page, int pageSize, CancellationToken ct = default)
    {
        var q = db.Notifications.AsNoTracking()
            .Where(n => n.UsuarioId == current.Id)
            .OrderByDescending(n => n.DataHoraUtc);
        var (p, ps) = Pagination.Normalize(page, pageSize);
        var total = await q.CountAsync(ct);
        var list = await q.Skip((p - 1) * ps).Take(ps).ToListAsync(ct);
        var items = list.Select(n => new NotificationDto(
            n.Id.ToString(),
            n.UsuarioId.ToString(),
            n.Titulo,
            n.Mensagem,
            n.Tipo,
            n.Lida,
            ToMillis(n.DataHoraUtc))).ToList();
        return Pagination.Create(items, total, p, ps);
    }

    public async Task MarkNotificationReadAsync(CurrentUser current, string id, CancellationToken ct = default)
    {
        if (!Guid.TryParse(id, out var nid)) return;
        var n = await db.Notifications.FirstOrDefaultAsync(x => x.Id == nid && x.UsuarioId == current.Id, ct);
        if (n == null) return;
        n.Lida = true;
        await db.SaveChangesAsync(ct);
    }

    public async Task<PagedResultDto<OccurrenceDto>> GetOccurrencesAsync(
        CurrentUser current, int page, int pageSize, CancellationToken ct = default)
    {
        if (!current.IsAdmin)
            return Pagination.Create(Array.Empty<OccurrenceDto>(), 0, 1, pageSize);
        var q = db.Occurrences.AsNoTracking()
            .Where(o => o.TenantAdminId == current.Id)
            .OrderByDescending(o => o.DataHoraUtc);
        var (p, ps) = Pagination.Normalize(page, pageSize);
        var total = await q.CountAsync(ct);
        var list = await q.Skip((p - 1) * ps).Take(ps).ToListAsync(ct);
        var items = list.Select(o => new OccurrenceDto(
            o.Id.ToString(),
            o.TarefaId?.ToString(),
            o.UsuarioId.ToString(),
            o.AmbienteId.ToString(),
            o.Tipo,
            o.Descricao,
            ToMillis(o.DataHoraUtc),
            o.Status)).ToList();
        return Pagination.Create(items, total, p, ps);
    }

    public async Task AddOccurrenceAsync(CurrentUser current, OccurrenceCreateDto dto, CancellationToken ct = default)
    {
        var tenant = current.IsAdmin ? current.Id : await RequireTenantAdminIdAsync(current, ct);
        if (!Guid.TryParse(dto.AmbienteId, out var ambId)) throw new ArgumentException("Ambiente inválido.");
        var env = await db.WorkEnvironments.AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == ambId && e.TenantAdminId == tenant, ct);
        if (env == null) throw new ArgumentException("Ambiente inválido.");
        Guid? taskId = string.IsNullOrEmpty(dto.TarefaId) || !Guid.TryParse(dto.TarefaId, out var tidOcc)
            ? null
            : tidOcc;
        if (taskId is { } tId)
        {
            var wt = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tId, ct);
            if (wt == null || wt.TenantAdminId != tenant)
                throw new ArgumentException("Tarefa inválida para este ambiente.");
        }

        var now = DateTime.UtcNow;
        var occ = new OccurrenceEntity
        {
            Id = Guid.NewGuid(),
            TenantAdminId = tenant,
            TarefaId = taskId,
            UsuarioId = current.Id,
            AmbienteId = ambId,
            Tipo = dto.Tipo,
            Descricao = dto.Descricao,
            DataHoraUtc = now,
            Status = OccurrenceStatusType.ABERTA,
        };
        db.Occurrences.Add(occ);
        db.Notifications.Add(new NotificationEntity
        {
            Id = Guid.NewGuid(),
            UsuarioId = env.TenantAdminId,
            Titulo = "Nova ocorrência",
            Mensagem = dto.Descricao.Length > 120 ? dto.Descricao[..120] : dto.Descricao,
            Tipo = NotificationTypeEnum.OCORRENCIA,
            Lida = false,
            DataHoraUtc = now,
        });
        await db.SaveChangesAsync(ct);
    }

    public async Task<DashboardSummaryDto> GetDashboardAsync(CurrentUser current, CancellationToken ct = default)
    {
        if (!current.IsAdmin) throw new UnauthorizedAccessException();
        var tasks = await db.Tasks.AsNoTracking().Where(t => t.TenantAdminId == current.Id).ToListAsync(ct);
        var envs = await db.WorkEnvironments.AsNoTracking().Where(e => e.TenantAdminId == current.Id).ToListAsync(ct);
        var emps = await db.Employees.AsNoTracking()
            .Include(e => e.User)
            .Where(e => e.User.TenantAdminId == current.Id)
            .ToListAsync(ct);
        var users = await db.Users.AsNoTracking().Where(u => u.TenantAdminId == current.Id).ToListAsync(ct);
        var now = DateTime.UtcNow;
        var dayStart = now.Date;
        return new DashboardSummaryDto(
            tasks.Count(t => t.Status is TaskStatusType.PENDENTE or TaskStatusType.ATRIBUIDA),
            tasks.Count(t => t.Status is TaskStatusType.VISUALIZADA or TaskStatusType.EM_ANDAMENTO or TaskStatusType.PAUSADA),
            tasks.Count(t => t.Status == TaskStatusType.CONCLUIDA && t.DataConclusaoUtc >= dayStart),
            tasks.Count(t => t.Status == TaskStatusType.ATRASADA),
            envs.Count(e => e.Criticidade == EnvironmentCriticalityType.CRITICA && e.Status == EntityStatusType.ATIVO),
            emps.Count(e => users.FirstOrDefault(u => u.Id == e.UserId)?.Status == EntityStatusType.ATIVO));
    }

    public async Task<ReportSummaryDto> GetReportsAsync(CurrentUser current, CancellationToken ct = default)
    {
        if (!current.IsAdmin) throw new UnauthorizedAccessException();
        var tasks = await db.Tasks.AsNoTracking().Where(t => t.TenantAdminId == current.Id).ToListAsync(ct);
        var users = await db.Users.AsNoTracking().Where(u => u.TenantAdminId == current.Id).ToListAsync(ct);
        var envs = await db.WorkEnvironments.AsNoTracking().Where(e => e.TenantAdminId == current.Id).ToListAsync(ct);
        var workerNames = users.Where(u => u.Profile == UserProfileType.FUNCIONARIO)
            .ToDictionary(u => u.Id, u => u.FullName);
        var envNames = envs.ToDictionary(e => e.Id, e => e.Nome);
        var byStatus = Enum.GetValues<TaskStatusType>()
            .Select(s => new StatusCountDto(s, tasks.Count(t => t.Status == s)))
            .ToList();
        var atrasos = tasks.Where(t => t.Status == TaskStatusType.ATRASADA)
            .GroupBy(t => workerNames.GetValueOrDefault(t.ResponsavelUserId, t.ResponsavelUserId.ToString()))
            .Select(g => new LabelCountDto(g.Key, g.Count()))
            .ToList();
        var prod = tasks.Where(t => t.Status == TaskStatusType.CONCLUIDA)
            .GroupBy(t => envNames.GetValueOrDefault(t.AmbienteId, t.AmbienteId.ToString()))
            .Select(g => new LabelCountDto(g.Key, g.Count()))
            .ToList();
        var concluded = tasks.Count(t => t.Status == TaskStatusType.CONCLUIDA);
        var period = new List<LabelCountDto>
        {
            new("Sem 1", 4),
            new("Sem 2", 7),
            new("Sem 3", 5),
            new("Sem 4", concluded),
        };
        return new ReportSummaryDto(period, atrasos, prod, byStatus);
    }
}
