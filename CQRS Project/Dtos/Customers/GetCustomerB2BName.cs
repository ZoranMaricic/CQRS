using Nodi.Modules.Services.Core.Enums;
using Nodi.Shared.Abstractions.Queries;

namespace Nodi.Shared.Dtos.Customers;

public record GetCustomerB2BName(Guid UserId) : IQuery<GetCustomerB2BNameResult>;
public record GetCustomerB2BNameResult(string CustomerName, string ExactCostCenterCode);
public record GetCustomerExactInvoiceId(Guid UserId, CommercialChannel CommercialChannel) : IQuery<GetCustomerExactInvoiceIdResponse>;
public record GetCustomerExactInvoiceIdResponse(Guid? CustomerExactInvoiceId);
public record GetCustomerIdResponse(Guid CustomerId);