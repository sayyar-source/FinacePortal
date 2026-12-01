namespace YuiFinance.Application.Contracts;

/// <summary>Succeeded transactions only. Inflow = deposits, outflow = withdrawals; transfers are internal movements.</summary>
public sealed record SummaryReportDto(
    DateTimeOffset From, DateTimeOffset To,
    decimal TotalInflow, decimal TotalOutflow, decimal NetFlow, decimal TransferVolume,
    long DepositCount, long WithdrawalCount, long TransferCount);

public sealed record PeriodicReportItemDto(
    DateTimeOffset PeriodStart, long TotalCount, long SucceededCount, long FailedCount,
    decimal Inflow, decimal Outflow, decimal TransferVolume);

public sealed record PeriodicReportDto(
    ReportGranularity Granularity, DateTimeOffset From, DateTimeOffset To,
    IReadOnlyList<PeriodicReportItemDto> Periods);

public sealed record AccountMovementReportDto(
    Guid AccountId, string AccountNumber, string Currency, decimal CurrentBalance,
    DateTimeOffset From, DateTimeOffset To,
    decimal TotalInflow, decimal TotalOutflow, decimal NetChange,
    long InflowCount, long OutflowCount, long FailedCount);

public sealed record TypeStatisticsDto(string Type, long Total, long Succeeded, long Failed);

public sealed record FailureStatisticsDto(string Code, long Count);

public sealed record TransactionStatisticsDto(
    DateTimeOffset From, DateTimeOffset To,
    long Total, long Succeeded, long Failed, long Pending, double SuccessRate,
    IReadOnlyList<TypeStatisticsDto> ByType, IReadOnlyList<FailureStatisticsDto> FailuresByCode);
