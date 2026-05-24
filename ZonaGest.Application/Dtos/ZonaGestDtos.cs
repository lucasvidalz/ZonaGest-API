using ZonaGest.Domain;

namespace ZonaGest.Application.Dtos;

public record LoginRequestDto(string Email, string Password);

/// <summary>Cadastro público pelo app: sempre cria perfil ADMIN.</summary>
public record RegisterAdminRequestDto(string FullName, string Email, string Password, string Matricula);

public record LoginResponseDto(string AccessToken, UserDto User);

public record UserDto(
    string Id,
    string Name,
    string Email,
    UserProfileType Profile,
    string Matricula,
    EntityStatusType Status,
    bool MustChangePassword = false);

public record ChangePasswordRequestDto(string CurrentPassword, string NewPassword);

public record EmployeeDto(
    string Id,
    string UserId,
    string Cargo,
    string Turno,
    string Telefone,
    IReadOnlyList<string> AmbientesVinculadosIds);

public record EmployeeUpsertRequestDto(
    string? EmployeeId,
    string? UserId,
    string Name,
    string Email,
    string Matricula,
    string Cargo,
    string Turno,
    string Telefone,
    UserProfileType Profile,
    IReadOnlyList<string>? AmbientesVinculadosIds,
    string? InitialPassword);

public record EnvironmentDto(
    string Id,
    string Nome,
    string Codigo,
    string Unidade,
    string Setor,
    string Tipo,
    string Descricao,
    EnvironmentCriticalityType Criticidade,
    EntityStatusType Status);

public record TaskTemplateDto(
    string Id,
    string Nome,
    string Descricao,
    string Categoria,
    TaskPriorityType Prioridade,
    int DuracaoEstimadaMinutos,
    string? AmbienteCompativelId,
    bool ExigeChecklist,
    bool ExigeEvidencia,
    EntityStatusType Status,
    IReadOnlyList<string> ChecklistItens);

public record TaskItemDto(
    string Id,
    string Titulo,
    string Descricao,
    string AmbienteId,
    string TipoTarefaId,
    string ResponsavelUserId,
    TaskPriorityType Prioridade,
    TaskStatusType Status,
    long DataCriacaoMillis,
    long? PrazoMillis,
    long? DataInicioMillis,
    long? DataConclusaoMillis,
    string? Observacao,
    string? MotivoPausa);

public record TaskCreateRequestDto(
    string? Id,
    string Titulo,
    string Descricao,
    string AmbienteId,
    string TipoTarefaId,
    string ResponsavelUserId,
    TaskPriorityType Prioridade,
    long? PrazoMillis);

public record TaskStatusPatchDto(
    TaskStatusType Status,
    string? Observacao,
    string? MotivoPausa);

public record TaskHistoryEntryDto(
    string Id,
    string TaskId,
    string UserId,
    string Descricao,
    long DataHoraMillis);

public record TaskHistoryCreateDto(string Descricao);

public record NotificationDto(
    string Id,
    string UsuarioId,
    string Titulo,
    string Mensagem,
    NotificationTypeEnum Tipo,
    bool Lida,
    long DataHoraMillis);

public record OccurrenceDto(
    string Id,
    string? TarefaId,
    string UsuarioId,
    string AmbienteId,
    OccurrenceTypeEnum Tipo,
    string Descricao,
    long DataHoraMillis,
    OccurrenceStatusType Status);

public record OccurrenceCreateDto(
    string? TarefaId,
    string AmbienteId,
    OccurrenceTypeEnum Tipo,
    string Descricao);

public record DashboardSummaryDto(
    int Pendentes,
    int EmAndamento,
    int ConcluidasHoje,
    int Atrasadas,
    int AmbientesCriticos,
    int FuncionariosAtivos);

public record LabelCountDto(string Label, int Count);

public record StatusCountDto(TaskStatusType Status, int Count);

public record ReportSummaryDto(
    IReadOnlyList<LabelCountDto> ConcluidasPorPeriodo,
    IReadOnlyList<LabelCountDto> AtrasosPorFuncionario,
    IReadOnlyList<LabelCountDto> ProdutividadePorAmbiente,
    IReadOnlyList<StatusCountDto> DistribuicaoPorStatus);
