namespace ConsoleApp;

internal enum RunMode { Interactive, Demo, Verify, Help, ListExecutors, InspectExperienceManifest }
internal enum CommandResult { Continue, Exit, Unknown }

internal sealed record ConsoleHostOptions(
    string ExecutorId = "operator-light",
    string ProcessingGroup = "ConsoleApp",
    string DefinitionName = "ConsoleApp.OperatorLight",
    string Prompt = "operator> ",
    bool ShowBanner = true,
    string? ExperienceManifestPath = null)
{
    public static bool TryParse(string[] args, out ConsoleHostOptions options, out RunMode mode, out string error)
    {
        options = new ConsoleHostOptions();
        mode = RunMode.Interactive;
        error = string.Empty;

        for (var index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--help" or "-h": mode = RunMode.Help; break;
                case "--list-executors": mode = RunMode.ListExecutors; break;
                case "--verify": mode = RunMode.Verify; break;
#if WORKSHOP_USE_REPOSITORY_SOURCES
                case "--inspect-experience":
                    if (!TryReadValue(args, ref index, out var manifestPath))
                    { error = "--inspect-experience requires a path."; return false; }
                    options = options with { ExperienceManifestPath = manifestPath };
                    mode = RunMode.InspectExperienceManifest;
                    break;
#endif
                case "--demo": mode = RunMode.Demo; break;
                case "--no-banner": options = options with { ShowBanner = false }; break;
                case "--executor":
                    if (!TryReadValue(args, ref index, out var executorId))
                    { error = "--executor requires a value."; return false; }
                    options = options with { ExecutorId = executorId };
                    break;
                case "--processing-group":
                    if (!TryReadValue(args, ref index, out var group))
                    { error = "--processing-group requires a value."; return false; }
                    options = options with { ProcessingGroup = group };
                    break;
                case "--definition-name":
                    if (!TryReadValue(args, ref index, out var definition))
                    { error = "--definition-name requires a value."; return false; }
                    options = options with { DefinitionName = definition };
                    break;
                case "--prompt":
                    if (!TryReadValue(args, ref index, out var prompt))
                    { error = "--prompt requires a value."; return false; }
                    options = options with { Prompt = prompt };
                    break;
                default:
                    error = $"Unknown option: {args[index]}";
                    return false;
            }
        }

        if (string.IsNullOrWhiteSpace(options.ExecutorId) ||
            string.IsNullOrWhiteSpace(options.ProcessingGroup) ||
            string.IsNullOrWhiteSpace(options.DefinitionName) ||
            string.IsNullOrEmpty(options.Prompt))
        {
            error = "Executor ID, processing group, and definition name must be non-empty; prompt cannot be null.";
            return false;
        }

        return true;
    }

    private static bool TryReadValue(string[] args, ref int index, out string value)
    {
        value = string.Empty;
        if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
            return false;
        value = args[++index];
        return true;
    }

    public static void PrintHelp(TextWriter output)
    {
        output.WriteLine("THE SINGULARITY WORKSHOP // CONSOLE FLIGHT DECK");
        output.WriteLine("Usage: ConsoleApp [--demo | --verify | --list-executors] [configuration]");
        output.WriteLine();
        output.WriteLine("  --executor <id>            Select a registered executor (default: operator-light)");
        output.WriteLine("  --list-executors           List registered executor IDs and descriptions");
        output.WriteLine("  --processing-group <name>  FSM_API processing group (default: ConsoleApp)");
        output.WriteLine("  --definition-name <name>   FSM definition name (default: ConsoleApp.OperatorLight)");
        output.WriteLine("  --prompt <text>            Interactive prompt (default: operator> )");
        output.WriteLine("  --no-banner                Suppress the opening banner");
        output.WriteLine("  --demo                     Run a deterministic operator-light session");
        output.WriteLine("  --verify                   Verify executor and injected-stream host behavior");
#if WORKSHOP_USE_REPOSITORY_SOURCES
        output.WriteLine("  --inspect-experience <path> Validate and inspect a canonical Experiences manifest (source mode)");
#endif
        output.WriteLine("  --help                     Show this help");
    }
}
