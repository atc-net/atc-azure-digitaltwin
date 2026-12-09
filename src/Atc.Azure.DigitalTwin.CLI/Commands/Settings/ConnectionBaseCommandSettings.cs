namespace Atc.Azure.DigitalTwin.CLI.Commands.Settings;

public class ConnectionBaseCommandSettings : BaseCommandSettings
{
    [CommandOption("--tenantId <TENANTID>")]
    [Description("Azure Tenant Id")]
    public string? TenantId { get; init; }

    [CommandOption("-a|--adtInstanceUrl <ADTINSTANCEURL>")]
    [Description("Azure Digital Twin Instance Url")]
    public string? AdtInstanceUrl { get; init; }

    public override ValidationResult Validate()
    {
        var baseResult = base.Validate();
        if (!baseResult.Successful)
        {
            return baseResult;
        }

        if (string.IsNullOrWhiteSpace(TenantId))
        {
            return ValidationResult.Error("--tenantId is not set.");
        }

        if (string.IsNullOrWhiteSpace(AdtInstanceUrl))
        {
            return ValidationResult.Error("--adtInstanceUrl is not set.");
        }

        return ValidationResult.Success();
    }
}