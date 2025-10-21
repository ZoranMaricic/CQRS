namespace Nodi.Shared.Abstractions.Exact.Dto;

public class CreateInvoiceRequest
{
    public Guid? OrderedBy { get; set; }
    public string Journal { get; set; }
    public DateTime OrderDate { get; set; }
    public Guid? InvoiceTo { get; set; }
    public string Currency { get; set; } = "EUR";
    public string Description { get; set; }
    public List<SalesInvoiceLine> SalesInvoiceLines { get; set; }
    public string PaymentCondition { get; set; }
    public string PaymentReference { get; set; }
    public double AmountDiscount { get; set; }
}
public class SalesInvoiceLine
{
    public Guid Item { get; set; }
    public string VATCode { get; set; }
    public double? NetPrice { get; set; }
    public string Notes { get; set; }
    public int Quantity { get; set; } = 1;
    public string CostCenter { get; set; } = string.Empty;
}