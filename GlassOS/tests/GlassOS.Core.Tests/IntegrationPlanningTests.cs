using GlassOS.Core.Integrations;
using Xunit;

namespace GlassOS.Core.Tests;

public sealed class IntegrationPlanningTests
{
    private readonly IntegrationCompatibilityService _compatibility = new();

    [Fact]
    public void ExplorerBlurMica_RequiresAdminAndSupportedWindowsBuild()
    {
        var integration = IntegrationCatalog.Find(IntegrationId.ExplorerBlurMica)!;
        var host = new HostEnvironment(22631, HostArchitecture.X64, true, false);

        var result = _compatibility.Assess(integration, host);

        Assert.False(result.IsCompatible);
        Assert.Contains(result.Warnings, warning => warning.Contains("Administrator"));
    }

    [Fact]
    public void ExplorerBlurMica_AllowsPreliminaryX64Windows11Match()
    {
        var integration = IntegrationCatalog.Find(IntegrationId.ExplorerBlurMica)!;
        var host = new HostEnvironment(22631, HostArchitecture.X64, true, true);

        var result = _compatibility.Assess(integration, host);

        Assert.True(result.IsCompatible);
        Assert.Contains("Preliminary", result.Summary);
    }

    [Fact]
    public void UnsupportedArchitecture_IsBlocked()
    {
        var integration = IntegrationCatalog.Find(IntegrationId.TranslucentTb)!;
        var host = new HostEnvironment(26100, HostArchitecture.Arm64, true, false);

        var result = _compatibility.Assess(integration, host);

        Assert.False(result.IsCompatible);
        Assert.Contains(result.Warnings, warning => warning.Contains("not listed as supported"));
    }

    [Fact]
    public void InstallPlan_IsAlwaysDryRunAndNeverExecutable()
    {
        var integration = IntegrationCatalog.Find(IntegrationId.ExplorerBlurMica)!;
        var compatibility = new CompatibilityResult(true, "Preliminary match", []);
        var plan = new InstallPlanFactory().Create(integration, compatibility);

        Assert.Equal(InstallPlanStatus.DryRunOnly, plan.Status);
        Assert.False(plan.CanExecute);
        Assert.Contains(plan.PlannedSteps, step => step.Contains("No DLL registration"));
    }
}
