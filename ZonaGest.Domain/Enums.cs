namespace ZonaGest.Domain;

public enum UserProfileType
{
    ADMIN,
    FUNCIONARIO,
}

public enum EntityStatusType
{
    ATIVO,
    INATIVO,
}

public enum TaskPriorityType
{
    BAIXA,
    MEDIA,
    ALTA,
    CRITICA,
}

public enum TaskStatusType
{
    PENDENTE,
    ATRIBUIDA,
    VISUALIZADA,
    EM_ANDAMENTO,
    PAUSADA,
    CONCLUIDA,
    ATRASADA,
    CANCELADA,
}

public enum EnvironmentCriticalityType
{
    BAIXA,
    MEDIA,
    ALTA,
    CRITICA,
}

public enum NotificationTypeEnum
{
    NOVA_TAREFA,
    MUDANCA_STATUS,
    GERAL,
    OCORRENCIA,
}

public enum OccurrenceTypeEnum
{
    AMBIENTE_INACESSIVEL,
    FALTA_MATERIAL,
    PROBLEMA_EQUIPAMENTO,
    RISCO_OPERACIONAL,
    OUTRO,
}

public enum OccurrenceStatusType
{
    ABERTA,
    EM_ANALISE,
    RESOLVIDA,
}
