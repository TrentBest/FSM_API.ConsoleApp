#if WORKSHOP_USE_REPOSITORY_SOURCES
using System.Text.Json;
using TheSingularityWorkshop.Experiences.Contracts;

namespace ConsoleApp;

/// <summary>
/// Read-only tooling adapter for the canonical Experiences manifest. It validates authored
/// identity and semantic requirements without loading code, resolving repository bytes, or activating a runtime.
/// </summary>
internal static class ExperienceManifestInspector
{
    public static int Run(string? path, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        if (string.IsNullOrWhiteSpace(path))
        {
            error.WriteLine("INVALID EXPERIENCE MANIFEST  A manifest path is required.");
            return 2;
        }

        try
        {
            var manifest = ExperienceManifest.Parse(File.ReadAllText(path));
            output.WriteLine("EXPERIENCE MANIFEST VALID");
            output.WriteLine($"SCHEMA       {manifest.SchemaVersion}");
            output.WriteLine($"EXPERIENCE   {manifest.ExperienceId} / {manifest.ExperienceKey}");
            output.WriteLine($"VERSION      {manifest.Version}");
            output.WriteLine($"TITLE        {manifest.Title}");
            output.WriteLine("ARTIFACT ROOTS");
            foreach (var artifact in manifest.Artifacts.OrderBy(item => item.StableKey, StringComparer.Ordinal))
                output.WriteLine($"  {artifact.BundleId}@{artifact.Version} sha256={artifact.Sha256}");
            output.WriteLine("SEMANTIC REQUIREMENTS");
            foreach (var requirement in manifest.Requirements.OrderBy(item => item.CapabilityId, StringComparer.Ordinal))
            {
                var range = requirement.ContractVersions.MaximumExclusive is { } maximum
                    ? $">={requirement.ContractVersions.MinimumInclusive} <{maximum}"
                    : $">={requirement.ContractVersions.MinimumInclusive}";
                output.WriteLine($"  {requirement.CapabilityId} {range} {(requirement.Required ? "required" : "optional")}");
            }
            return 0;
        }
        catch (Exception exception) when (
            exception is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException)
        {
            error.WriteLine($"INVALID EXPERIENCE MANIFEST  {exception.Message}");
            return 2;
        }
    }
}
#endif
