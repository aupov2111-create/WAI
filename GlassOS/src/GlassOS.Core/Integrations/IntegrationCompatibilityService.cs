namespace GlassOS.Core.Integrations;

public sealed class IntegrationCompatibilityService
{
    public CompatibilityResult Assess(
        IntegrationDescriptor integration,
        HostEnvironment host)
    {
        var warnings = new List<string>();

        if (!host.IsWindows11)
            warnings.Add("The detected operating system is not identified as Windows 11.");

        if (host.WindowsBuild < integration.MinimumWindowsBuild)
            warnings.Add($"Requires Windows build {integration.MinimumWindowsBuild} or newer.");

        if (integration.MaximumWindowsBuild is int max && host.WindowsBuild > max)
            warnings.Add($"This integration has not declared support beyond build {max}.");

        if (!integration.SupportedArchitectures.Contains(host.Architecture))
            warnings.Add($"Architecture {host.Architecture} is not listed as supported.");

        if (integration.RequiresAdministrator && !host.IsAdministrator)
            warnings.Add("Administrator rights are required for the documented installation.");

        warnings.Add(integration.InstallRisk);
        if (integration.IsBlockedByKnownIssue && !string.IsNullOrWhiteSpace(integration.KnownIssueNote))
            warnings.Add(integration.KnownIssueNote);
        warnings.Add("Compatibility is a preliminary check against declared metadata, not a guarantee of safe operation.");

        var blocking = !host.IsWindows11
            || host.WindowsBuild < integration.MinimumWindowsBuild
            || (integration.MaximumWindowsBuild is int maximum && host.WindowsBuild > maximum)
            || !integration.SupportedArchitectures.Contains(host.Architecture)
            || (integration.RequiresAdministrator && !host.IsAdministrator)
            || integration.IsBlockedByKnownIssue;

        return new CompatibilityResult(
            !blocking,
            blocking
                ? integration.IsBlockedByKnownIssue
                    ? "Blocked: a known upstream stability issue has not been resolved."
                    : "Blocked: one or more prerequisites are not met."
                : "Preliminary match: manual verification is still required.",
            warnings);
    }
}
