using YuiFinance.Application.Abstractions;
using YuiFinance.Application.Contracts;
using YuiFinance.Application.Exceptions;

namespace YuiFinance.Application.Services;

public sealed class ReportService(IReportQueries reports, TimeProvider clock) : IReportService
{
    private static readonly TimeSpan DefaultPeriodicWindow = TimeSpan.FromDays(30);

    public Task<SummaryReportDto> GetSummaryAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct)
    {
        var (f, t) = ResolveRange(from, to, null);
        return reports.GetSummaryAsync(f, t, ct);
    }

    public async Task<PeriodicReportDto> GetPeriodicAsync(ReportGranularity granularity, DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct)
    {
        var (f, t) = ResolveRange(from, to, DefaultPeriodicWindow);
        var periods = await reports.GetPeriodicAsync(granularity, f, t, ct);
        return new PeriodicReportDto(granularity, f, t, periods);
    }

    public async Task<AccountMovementReportDto> GetAccountMovementAsync(Guid accountId, DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct)
    {
        var (f, t) = ResolveRange(from, to, null);
        return await reports.GetAccountMovementAsync(accountId, f, t, ct) ?? throw new NotFoundException("Account", accountId);
    }

    public Task<TransactionStatisticsDto> GetStatisticsAsync(DateTimeOffset? from, DateTimeOffset? to, CancellationToken ct)
    {
        var (f, t) = ResolveRange(from, to, null);
        return reports.GetStatisticsAsync(f, t, ct);
    }

    /// <summary>Range is [from, to). Open ends become concrete instants so the DB receives plain parameters.</summary>
    private (DateTimeOffset From, DateTimeOffset To) ResolveRange(DateTimeOffset? from, DateTimeOffset? to, TimeSpan? defaultWindow)
    {
        var now = clock.GetUtcNow();
        var end = to?.ToUniversalTime() ?? now.AddDays(1);
        var start = from?.ToUniversalTime() ?? (defaultWindow is { } w ? end - w : DateTimeOffset.UnixEpoch);

        if (start >= end) throw new RequestValidationException("from", "'from' must be earlier than 'to'.");
        return (start, end);
    }
}
