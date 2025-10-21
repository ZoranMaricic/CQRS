namespace Nodi.Shared.Abstractions.Exact.Dto;

public class CreateSubscriptionRequest
{
    public Guid? OrderedBy { get; set; }  // Maps to Customer.ExactInvoiceID entity
    public Guid SubscriptionType { get; set; }
    public DateTime StartDate { get; set; }  // Maps to ServiceOrder.OrderDate
    public Guid? InvoiceTo { get; set; }  // Maps to Customer.ExactInvoiceID entity
    public string Currency { get; set; } = "EUR";
    public string Description { get; set; }  // Maps to ServiceOffer.Name + "Maandabbonement"
    public List<SubscriptionLine> SubscriptionLines { get; set; } 
}

public class SubscriptionLine
{
    public Guid Item { get; set; }  // Maps to ServiceOffer.ServiceCharacteristics.ItemID
    public double NetPrice { get; set; }  // Maps to OfferPriceRecurring
    public string VATCode { get; set; }
    public string Description { get; set; }  // Maps to Client.Person.Intials + Client.Person.Infix + Client.Person.LastName + " - " + Client.Person.DateOfBirth.ToString("dd-MM-yyyy")
    public int Quantity { get; set; } = 1;
    public string Costcenter { get; set; } = string.Empty;
}