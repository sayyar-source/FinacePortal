using YuiFinance.Application.Abstractions;
using YuiFinance.Application.Contracts;
using YuiFinance.Application.Exceptions;
using YuiFinance.Domain.Entities;

namespace YuiFinance.Application.Services;

public sealed class CustomerService(ICustomerRepository customers, IUnitOfWork uow, TimeProvider clock) : ICustomerService
{
    public async Task<CustomerDto> CreateAsync(CustomerRequest request, CancellationToken ct)
    {
        var email = Customer.NormalizeEmail(request.Email);
        if (await customers.EmailExistsAsync(email, null, ct)) throw EmailTaken();

        var customer = Customer.Create(request.FirstName, request.LastName, email, request.Phone, clock.GetUtcNow());
        customers.Add(customer);
        await SaveAsync(ct);
        return customer.ToDto();
    }

    public async Task<CustomerDto> UpdateAsync(Guid id, CustomerRequest request, CancellationToken ct)
    {
        var customer = await customers.GetByIdAsync(id, asNoTracking: false, ct) ?? throw new NotFoundException("Customer", id);

        var email = Customer.NormalizeEmail(request.Email);
        if (await customers.EmailExistsAsync(email, id, ct)) throw EmailTaken();

        customer.Update(request.FirstName, request.LastName, email, request.Phone, clock.GetUtcNow());
        await SaveAsync(ct);
        return customer.ToDto();
    }

    public async Task<CustomerDto> GetAsync(Guid id, CancellationToken ct)
    {
        var customer = await customers.GetByIdAsync(id, asNoTracking: true, ct) ?? throw new NotFoundException("Customer", id);
        return customer.ToDto();
    }

    public async Task<PagedResult<CustomerDto>> ListAsync(PageQuery query, CancellationToken ct) =>
        (await customers.ListAsync(query.Page, query.PageSize, ct)).Map(c => c.ToDto());

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await uow.SaveChangesAsync(ct);
        }
        catch (UniqueConstraintViolationException ex) when (ex.ConstraintName == ConstraintNames.CustomerEmail)
        {
            throw EmailTaken(); // lost a race with a concurrent request; the unique index is the real guard
        }
    }

    private static ConflictException EmailTaken() =>
        new("EMAIL_ALREADY_EXISTS", "A customer with this email already exists.");
}
