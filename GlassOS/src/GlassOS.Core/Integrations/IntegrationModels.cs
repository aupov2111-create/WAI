namespace GlassOS.Core.Integrations;

public enum IntegrationId
{
    ExplorerBlurMica,
    DwmBlurGlass,
    TranslucentTb
}

public enum HostArchitecture
{
    Unknown,
    X64,
    Arm64
}

public sealed record HostEnvironment(
    int WindowsBuild,
    HostArchitecture Architecture,
    bool IsWindows11,
    bool IsAdministrator);

public sealed record IntegrationDescriptor(
    IntegrationId Id,
    string DisplayName,
    string RepositoryUrl,
    string License,
    int MinimumWindowsBuild,
    int? MaximumWindowsBuild,
    IReadOnlySet<HostArchitecture> SupportedArchitectures,
    bool RequiresAdministrator,
    bool RequiresExplorerRestart,
    string InstallRisk,
    string RecoveryNote,
    bool IsBlockedByKnownIssue = false,
    string? KnownIssueNote = null);

public sealed record CompatibilityResult(
    bool IsCompatible,
    string Summary,
    IReadOnlyList<string> Warnings);

public enum InstallPlanStatus
{
    Blocked,
    DryRunOnly
}

public sealed record InstallPlan(
    IntegrationId Integration,
    InstallPlanStatus Status,
    IReadOnlyList<string> Preconditions,
    IReadOnlyList<string> PlannedSteps,
    IReadOnlyList<string> SafetyNotes)
{
    public bool CanExecute => false;
}
