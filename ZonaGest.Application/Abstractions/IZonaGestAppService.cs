using ZonaGest.Application.Dtos;
using ZonaGest.Domain;

namespace ZonaGest.Application.Abstractions;

public interface IZonaGestAppService
{
    Task<LoginResponseDto?> LoginAsync(LoginRequestDto request, CancellationToken ct = default);

    /// <summary>Cria administrador (e-mail único). Retorna null se o e-mail já existir.</summary>
    Task<LoginResponseDto?> RegisterAdminAsync(RegisterAdminRequestDto request, CancellationToken ct = default);

    Task ChangePasswordAsync(CurrentUser current, ChangePasswordRequestDto request, CancellationToken ct = default);

    Task<PagedResultDto<UserDto>> GetUsersAsync(CurrentUser current, int page, int pageSize, CancellationToken ct = default);
    Task<UserDto?> GetUserByIdAsync(CurrentUser current, string userId, CancellationToken ct = default);

    Task<PagedResultDto<EmployeeDto>> GetEmployeesAsync(CurrentUser current, int page, int pageSize, CancellationToken ct = default);
    Task UpsertEmployeeAsync(CurrentUser current, EmployeeUpsertRequestDto dto, CancellationToken ct = default);
    Task DeleteEmployeeAsync(CurrentUser current, string employeeId, CancellationToken ct = default);

    Task<PagedResultDto<EnvironmentDto>> GetEnvironmentsAsync(CurrentUser current, int page, int pageSize, CancellationToken ct = default);
    Task UpsertEnvironmentAsync(CurrentUser current, EnvironmentDto dto, CancellationToken ct = default);
    Task DeleteEnvironmentAsync(CurrentUser current, string id, CancellationToken ct = default);

    Task<PagedResultDto<TaskTemplateDto>> GetTaskTemplatesAsync(CurrentUser current, int page, int pageSize, CancellationToken ct = default);
    Task UpsertTaskTemplateAsync(CurrentUser current, TaskTemplateDto dto, CancellationToken ct = default);
    Task DeleteTaskTemplateAsync(CurrentUser current, string id, CancellationToken ct = default);

    Task<PagedResultDto<TaskItemDto>> GetTasksAsync(
        CurrentUser current,
        int page,
        int pageSize,
        TaskStatusType? status = null,
        CancellationToken ct = default);
    Task<TaskItemDto?> GetTaskByIdAsync(CurrentUser current, string taskId, CancellationToken ct = default);
    Task CreateTaskAsync(CurrentUser current, TaskCreateRequestDto dto, CancellationToken ct = default);
    Task PatchTaskStatusAsync(CurrentUser current, string taskId, TaskStatusPatchDto dto, CancellationToken ct = default);

    Task<PagedResultDto<TaskHistoryEntryDto>> GetTaskHistoryAsync(
        CurrentUser current,
        int page,
        int pageSize,
        string? userIdFilter = null,
        CancellationToken ct = default);
    Task AppendTaskHistoryAsync(CurrentUser current, string taskId, TaskHistoryCreateDto dto, CancellationToken ct = default);

    Task<PagedResultDto<NotificationDto>> GetNotificationsAsync(CurrentUser current, int page, int pageSize, CancellationToken ct = default);
    Task MarkNotificationReadAsync(CurrentUser current, string id, CancellationToken ct = default);

    Task<PagedResultDto<OccurrenceDto>> GetOccurrencesAsync(CurrentUser current, int page, int pageSize, CancellationToken ct = default);
    Task AddOccurrenceAsync(CurrentUser current, OccurrenceCreateDto dto, CancellationToken ct = default);

    Task<DashboardSummaryDto> GetDashboardAsync(CurrentUser current, CancellationToken ct = default);
    Task<ReportSummaryDto> GetReportsAsync(CurrentUser current, CancellationToken ct = default);
}

public record CurrentUser(Guid Id, UserProfileType Profile)
{
    public bool IsAdmin => Profile == UserProfileType.ADMIN;
}
