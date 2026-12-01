using Microsoft.Extensions.DependencyInjection;
using YuiFinance.Application.Abstractions;
using YuiFinance.Application.Services;

namespace YuiFinance.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IAccountService, AccountService>();
        services.AddScoped<ITransactionService, TransactionService>();
        services.AddScoped<IReportService, ReportService>();
        return services;
    }
}
