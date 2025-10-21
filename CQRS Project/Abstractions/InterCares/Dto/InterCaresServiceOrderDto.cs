namespace Nodi.Shared.Abstractions.InterCares.Dto;

public class InterCaresServiceOrderDto
{
    public string FIELDBUDDY__Contact__c { get; set; }
    public string FIELDBUDDY__Account__c { get; set; }
    public string FIELDBUDDY__Type__c { get; set; }
    public string FIELDBUDDY__Installed_Product__c { get; set; }
    public string FIELDBUDDY__DateTime_Opened__c { get; set; }
    public string Subtype__c { get; set; }
    public string Prioriteit__c { get; set; }
    public string Stad__c { get; set; }
    public string Straatnaam_en_huisnummer__c { get; set; }
    public string Postcode__c { get; set; }
    public string Land__c { get; set; }
    public string? Relatie_contactpersoon_tot_client__c { get; set; }
    public string? Contact_opnemen_met__c { get; set; }
    public string Naam_Cli_nt__c { get; set; }
    public string Email_Cli_nt__c { get; set; }
    public string? Telefoonnummer_Cli_nt__c { get; set; }
    public string Naam_contactpersoon__c { get; set; }
    public string Email_contactpersoon__c { get; set; }
    public string? Telefoonnummer_contactpersoon__c { get; set; }
    public string Zorgorganisaties__c { get; set; }
}

public class InterCaresLocationDto
{
    public string FIELDBUDDY__Account__c { get; set; }
    public string FIELDBUDDY__City__c { get; set; }
    public string FIELDBUDDY__Country__c { get; set; }
    public string FIELDBUDDY__House_Number__c { get; set; }
    public string FIELDBUDDY__Postal_Code__c { get; set; }
    public string FIELDBUDDY__Street__c { get; set; }
    public string Naam_Cli_nt__c { get; set; }
    public string? Telefoonnummer_Cli_nt__c { get; set; }
}

public class InterCaresInstalledProductDto
{
    public string Name { get; set; }
    public string FIELDBUDDY__Account__c { get; set; }
    public string FIELDBUDDY__Location__c { get; set; }
}