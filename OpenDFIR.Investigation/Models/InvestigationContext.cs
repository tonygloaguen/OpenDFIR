namespace OpenDFIR.Investigation.Models;

public sealed class InvestigationContext
{
    public Guid Id { get; } = Guid.NewGuid();

    public DateTimeOffset StartedAt { get; } =
        DateTimeOffset.Now;

    public string ComputerName { get; set; } =
        string.Empty;

    public string OperatingSystem { get; set; } =
        string.Empty;

    public string CurrentUser { get; set; } =
        string.Empty;

    public string Investigator { get; set; } =
        string.Empty;

    public string EvidenceDirectory { get; set; } =
        string.Empty;

    public List<PhysicalDisk> PhysicalDisks { get; } =
        [];

    public Dictionary<string, object> Metadata { get; } =
        [];
}
