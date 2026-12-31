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


public sealed record RecoveryEvidence(
    bool ExactRegistryFootprintKnown,
    bool FilesystemBackupVerified,
    bool RegistryBackupVerified,
    bool UnregistrationTested,
    bool ExplorerRecoveryTested,
    bool UpstreamKnownIssuesResolved);

public sealed record RecoveryReadiness(
    bool IsReady,
    IReadOnlyList<string> MissingEvidence);

public sealed class IntegrationRecoveryGate
{
    public RecoveryReadiness Evaluate(RecoveryEvidence evidence)
    {
        ArgumentNullException.ThrowIfNull(evidence);
        var missing = new List<string>();
        if (!evidence.ExactRegistryFootprintKnown)
            missing.Add("The exact registry keys and values created or modified by the DLL are not known.");
        if (!evidence.FilesystemBackupVerified)
            missing.Add("A file-level backup and hash-based restore check have not passed.");
        if (!evidence.RegistryBackupVerified)
            missing.Add("A narrowly scoped registry backup and restore check have not passed.");
        if (!evidence.UnregistrationTested)
            missing.Add("DLL unregistration has not been tested on the target Windows build.");
        if (!evidence.ExplorerRecoveryTested)
            missing.Add("Explorer recovery after a failed registration has not been tested.");
        if (!evidence.UpstreamKnownIssuesResolved)
            missing.Add("Known upstream stability issues remain unresolved.");

        return new RecoveryReadiness(missing.Count == 0, missing);
    }
}
