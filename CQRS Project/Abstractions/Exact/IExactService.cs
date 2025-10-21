using Nodi.Shared.Abstractions.Exact.Dto;

namespace Nodi.Shared.Abstractions.Exact;

public interface IExactService
{
    Task CreateSubscription(CreateSubscriptionRequest subscriptionRequest);
    Task CreateInvoice(CreateInvoiceRequest invoiceRequest);
    Task<string?> CreateAccount(CreateAccountRequest createAccountRequest);
    Task<Guid> CreateBankAccount(Guid exactId, string? bankAccountNumber, string personFullName);
    Task CreateDirectDebitMandate(Guid exactId, Guid bankAccountNumberId, DateOnly orderDate, string personFullName);
}