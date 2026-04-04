using ZonaGest.Application.Dtos;
using ZonaGest.Domain;

namespace ZonaGest.Application.Abstractions;

public interface IZonaGestAppService
{
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken ct = default);

    /// <summary>Cria administrador (e-mail único). Retorna null se o e-mail já existir.</summary>
    Task<LoginResponseDto?> RegisterAdminAsync(RegisterAdminRequestDto request, CancellationToken ct = default);

    Task<IReadOnlyList<UserDto>> GetUsersAsync(CurrentUser current, CancellationToken ct = default);
    Task<UserDto?> GetUserByIdAsync(CurrentUser current, string userId, CancellationToken ct = default);

    Task<IReadOnlyList<EmployeeDto>> GetEmployeesAsync(CurrentUser current, CancellationToken ct = default);
    Task UpsertEmployeeAsync(CurrentUser current, EmployeeUpsertRequestDto dto, CancellationToken ct = default);
    Task DeleteEmployeeAsync(CurrentUser current, string employeeId, CancellationToken ct = default);

    Task<IReadOnlyList<EnvironmentDto>> GetEnvironmentsAsync(CurrentUser current, CancellationToken ct = default);
    Task UpsertEnvironmentAsync(CurrentUser current, EnvironmentDto dto, CancellationToken ct = default);
    Task DeleteEnvironmentAsync(CurrentUser current, string id, CancellationToken ct = default);

    Task<IReadOnlyList<TaskTemplateDto>> GetTaskTemplatesAsync(CurrentUser current, CancellationToken ct = default);
    Task UpsertTaskTemplateAsync(CurrentUser current, TaskTemplateDto dto, CancellationToken ct = default);
    Task DeleteTaskTemplateAsync(CurrentUser current, string id, CancellationToken ct = default);

    Task<IReadOnlyList<TaskItemDto>> GetTasksAsync(CurrentUser current, CancellationToken ct = default);
    Task CreateTaskAsync(CurrentUser current, TaskCreateRequestDto dto, CancellationToken ct = default);
    Task PatchTaskStatusAsync(CurrentUser current, string taskId, TaskStatusPatchDto dto, CancellationToken ct = default);

    Task<IReadOnlyList<TaskHistoryEntryDto>> GetTaskHistoryAsync(CurrentUser current, string? userIdFilter, CancellationToken ct = default);
    Task AppendTaskHistoryAsync(CurrentUser current, string taskId, TaskHistoryCreateDto dto, CancellationToken ct = default);

    Task<IReadOnlyList<NotificationDto>> GetNotificationsAsync(CurrentUser current, CancellationToken ct = default);
    Task MarkNotificationReadAsync(CurrentUser current, string id, CancellationToken ct = default);

    Task<IReadOnlyList<OccurrenceDto>> GetOccurrencesAsync(CurrentUser current, CancellationToken ct = default);
    Task AddOccurrenceAsync(CurrentUser current, OccurrenceCreateDto dto, CancellationToken ct = default);

    Task<DashboardSummaryDto> GetDashboardAsync(CurrentUser current, CancellationToken ct = default);
    Task<ReportSummaryDto> GetReportsAsync(CurrentUser current, CancellationToken ct = default);
}

public record CurrentUser(Guid Id, UserProfileType Profile)
{
    public bool IsAdmin => Profile == UserProfileType.ADMIN;
}
