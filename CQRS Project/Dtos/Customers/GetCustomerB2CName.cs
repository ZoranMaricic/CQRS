using Nodi.Modules.Services.Core.Enums;
using Nodi.Shared.Abstractions.Queries;

namespace Nodi.Shared.Dtos.Customers;

public record GetCustomerB2CName(string Initials, string LastName, DateOnly DateOfBirth) : IQuery<GetCustomerIdResponse>;