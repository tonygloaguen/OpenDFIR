namespace OpenDFIR.Investigation.Models;

public sealed class InvestigationContext
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public DateTimeOffset StartedAt { get; init; } =
        DateTimeOffset.Now;

    public DateTimeOffset? CompletedAt { get; set; }

    public string ComputerName { get; set; } =
        Environment.MachineName;

    public string OperatingSystem { get; set; } =
        Environment.OSVersion.ToString();

    public string CurrentUser { get; set; } =
        Environment.UserName;

    public string Investigator { get; set; } =
        string.Empty;

    public string EvidenceDirectory { get; set; } =
        string.Empty;

    public List<PhysicalDisk> PhysicalDisks { get; } =
        [];

    public Dictionary<string, object> Metadata { get; } =
        [];
}
