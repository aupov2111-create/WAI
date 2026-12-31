namespace GlassOS.Core.Integrations;

public sealed class InstallPlanFactory
{
    public InstallPlan Create(
        IntegrationDescriptor integration,
        CompatibilityResult compatibility)
    {
        var status = compatibility.IsCompatible
            ? InstallPlanStatus.DryRunOnly
            : InstallPlanStatus.Blocked;

        var preconditions = new List<string>
        {
            "Confirm the exact Windows build and architecture.",
            "Verify the release is published by the official upstream repository.",
            "Verify the release signature or published checksum when available.",
            "Review the license and upstream installation/uninstallation instructions.",
            "Create and verify a restorable system and GlassOS settings backup."
        };

        var steps = new List<string>
        {
            "Download nothing: this plan is a preview only.",
            "No DLL registration, process injection, service creation or system setting changes will be performed.",
            "If later approved and implemented, install only the verified official release.",
            "Run a post-install health check and provide a tested rollback path."
        };

        var safety = new List<string>
        {
            integration.InstallRisk,
            integration.RecoveryNote,
            "GlassOS does not execute this plan. CanExecute is permanently false in this development stage."
        };

        return new InstallPlan(integration.Id, status, preconditions, steps, safety);
    }
}
