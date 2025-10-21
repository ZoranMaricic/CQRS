using Nodi.Shared.Abstractions.Events;

namespace Nodi.Shared.Events.Customers;

public record CreateB2CCustomerEvent(Guid Id,
    string Initials,
    string? Infix,
    string? FirstName,
    string LastName,
    int Sex,
    DateOnly DateOfBirth,
    string BankAccountNumber,
    string StreetName,
    int HouseNumber,
    string? HouseNumberExtension,
    string PostalCode,
    string City,
    int Country,
    string EmailAddress,
    int? PhoneNumberFixed,
    int? PhoneNumberMobile,
    bool OptInNewsletter,
    bool OptInSurvey,
    bool OptInCommercial) : IEvent;