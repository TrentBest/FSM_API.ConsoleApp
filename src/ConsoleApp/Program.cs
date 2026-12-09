using TheSingularityWorkshop.FSM_API;

namespace ConsoleApp;

internal static class Program
{
    private static int Main(string[] args)
    {
        if (!ConsoleHostOptions.TryParse(args, out var options, out var mode, out var error))
        {
            Console.Error.WriteLine(error);
            Console.Error.WriteLine("Use --help for supported options.");
            return 2;
        }

        if (mode == RunMode.Help)
        {
            ConsoleHostOptions.PrintHelp(Console.Out);
            return 0;
        }

        if (mode == RunMode.ListExecutors)
        {
            ConsoleExecutorCatalog.PrintAvailable(Console.Out);
            return 0;
        }

        if (mode == RunMode.Verify)
            return RunVerification(options);

        if (mode == RunMode.Demo)
        {
            using var demoInput = new StringReader("status\nactivate\nstatus\ndeactivate\nstatus\nquit\n");
            return RunInteractive(options with { ShowBanner = true }, demoInput);
        }

        return RunInteractive(options, Console.In);
    }

    private static int RunInteractive(ConsoleHostOptions options, TextReader input)
    {
        try
        {
            var executor = ConsoleExecutorCatalog.Create(options);
            return new ConsoleHost().Run(input, Console.Out, Console.Error, executor, options);
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"HOST STARTUP ERROR  {exception.Message}");
            return 2;
        }
    }

    private static int RunVerification(ConsoleHostOptions options)
    {
        try
        {
            if (!ConsoleHostOptions.TryParse(
                    ["--executor", "operator-light", "--processing-group", "Verification"],
                    out var parsedOptions, out var parsedMode, out var parseError) ||
                parsedOptions.ExecutorId != "operator-light" ||
                parsedOptions.ProcessingGroup != "Verification" ||
                parsedMode != RunMode.Interactive)
                throw new InvalidOperationException($"Executor CLI configuration did not parse correctly: {parseError}");

            var executorList = new StringWriter();
            ConsoleExecutorCatalog.PrintAvailable(executorList);
            if (!executorList.ToString().Contains("operator-light", StringComparison.Ordinal))
                throw new InvalidOperationException("The executor catalog did not list the operator-light registration.");

            try
            {
                ConsoleExecutorCatalog.Create(options with { ExecutorId = "not-registered" });
                throw new InvalidOperationException("The executor catalog accepted an unknown executor ID.");
            }
            catch (ArgumentException exception) when (exception.Message.Contains("operator-light", StringComparison.Ordinal))
            {
                // Unknown selections fail closed and report the available registration.
            }

            var executor = ConsoleExecutorCatalog.Create(options);
            if (executor is not OperatorLightExecutor light)
                throw new InvalidOperationException("The operator-light registration did not create its expected executor type.");

            using (executor)
            {
                if (executor.CurrentState != "Off" || light.IsEnergized)
                    throw new InvalidOperationException("The executor did not initialize in the expected Off state.");

                if (executor.Execute("activate", TextWriter.Null) != CommandResult.Continue ||
                    executor.CurrentState != "On" || !light.IsEnergized)
                    throw new InvalidOperationException("Activation did not reach the expected On state.");

                if (executor.Execute("deactivate", TextWriter.Null) != CommandResult.Continue ||
                    executor.CurrentState != "Off" || light.IsEnergized)
                    throw new InvalidOperationException("Deactivation did not return to the expected Off state.");
            }

            // Exercise the actual host loop with injected streams: invalid input, status,
            // explicit quit, and EOF are independent of the process-wide Console singleton.
            var transcript = new StringWriter();
            using var input = new StringReader("nonsense\nstatus\nquit\n");
            var hostExit = new ConsoleHost().Run(input, transcript, TextWriter.Null,
                ConsoleExecutorCatalog.Create(options with { DefinitionName = options.DefinitionName + ".HostCheck" }),
                options with { ShowBanner = false, Prompt = "test> " });

            if (hostExit != 0 ||
                !transcript.ToString().Contains("UNKNOWN COMMAND", StringComparison.Ordinal) ||
                !transcript.ToString().Contains("SESSION CLOSED", StringComparison.Ordinal))
                throw new InvalidOperationException("The injected-stream host session did not complete its command/cleanup path.");

            var eofTranscript = new StringWriter();
            using var eofInput = new StringReader(string.Empty);
            new ConsoleHost().Run(eofInput, eofTranscript, TextWriter.Null,
                ConsoleExecutorCatalog.Create(options with { DefinitionName = options.DefinitionName + ".EofCheck" }),
                options with { ShowBanner = false, Prompt = "eof> " });

            if (!eofTranscript.ToString().Contains("SESSION CLOSED", StringComparison.Ordinal))
                throw new InvalidOperationException("EOF did not close the executor session.");

            Console.WriteLine("PASS  executor catalog resolves the configured operator-light executor");
            Console.WriteLine("PASS  configurable executor initialized in Off");
            Console.WriteLine("PASS  executor activated and deactivated through FSM_API");
            Console.WriteLine("PASS  injected host streams handled unknown input and status");
            Console.WriteLine("PASS  explicit quit disposed the executor");
            Console.WriteLine("PASS  EOF disposed the executor");
            Console.WriteLine("VERIFIED  configurable console host and FSM_API 1.0.13 operator-light executor");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"FAIL  {exception.Message}");
            return 1;
        }
    }
}

internal enum RunMode { Interactive, Demo, Verify, Help, ListExecutors }
internal enum CommandResult { Continue, Exit, Unknown }

internal sealed record ConsoleHostOptions(
    string ExecutorId = "operator-light",
    string ProcessingGroup = "ConsoleApp",
    string DefinitionName = "ConsoleApp.OperatorLight",
    string Prompt = "operator> ",
    bool ShowBanner = true)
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
        output.WriteLine("  --help                     Show this help");
    }
}

/// <summary>
/// Central registration point for hostable executors. The host consumes only the
/// IConsoleExecutor contract; registrations own construction and domain composition.
/// </summary>
internal static class ConsoleExecutorCatalog
{
    private sealed record Registration(string Id, string Description,
        Func<ConsoleHostOptions, IConsoleExecutor> Create);

    private static readonly IReadOnlyDictionary<string, Registration> Registrations =
        new Dictionary<string, Registration>(StringComparer.OrdinalIgnoreCase)
        {
            ["operator-light"] = new(
                "operator-light",
                "FSM_API-backed Off/On operator light demonstration",
                options => new OperatorLightExecutor(options))
        };

    public static IConsoleExecutor Create(ConsoleHostOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!Registrations.TryGetValue(options.ExecutorId, out var registration))
        {
            var available = string.Join(", ", Registrations.Values
                .OrderBy(item => item.Id, StringComparer.Ordinal)
                .Select(item => item.Id));
            throw new ArgumentException(
                $"Unknown executor '{options.ExecutorId}'. Registered executors: {available}. Use --list-executors to inspect them.",
                nameof(options));
        }

        return registration.Create(options);
    }

    public static void PrintAvailable(TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        output.WriteLine("REGISTERED EXECUTORS");
        foreach (var registration in Registrations.Values.OrderBy(item => item.Id, StringComparer.Ordinal))
            output.WriteLine($"  {registration.Id,-20} {registration.Description}");
    }
}

/// <summary>
/// Owns the terminal session boundary: input, output, prompts, dispatch, and executor disposal.
/// It deliberately knows nothing about FSM_API definitions or state-transition mechanics.
/// </summary>
internal sealed class ConsoleHost
{
    public int Run(TextReader input, TextWriter output, TextWriter error,
        IConsoleExecutor executor, ConsoleHostOptions options)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(executor);
        ArgumentNullException.ThrowIfNull(options);

        try
        {
            if (options.ShowBanner)
            {
                output.WriteLine("THE SINGULARITY WORKSHOP // CONSOLE FLIGHT DECK");
                output.WriteLine("A configurable console host for FSM-backed executors.");
                output.WriteLine("Type help for commands. Type quit to leave.");
                output.WriteLine();
            }

            executor.Start(output);
            output.WriteLine($"SESSION READY  executor={executor.Name}");
            output.WriteLine($"STATE          {executor.CurrentState}");

            while (true)
            {
                output.Write(options.Prompt);
                var line = input.ReadLine();
                if (line is null)
                    break;

                var command = line.Trim();
                if (command.Equals("quit", StringComparison.OrdinalIgnoreCase))
                    break;

                if (command.Equals("help", StringComparison.OrdinalIgnoreCase))
                {
                    executor.WriteHelp(output);
                    continue;
                }

                var result = executor.Execute(command, output);
                if (result == CommandResult.Exit)
                    break;
                if (result == CommandResult.Unknown)
                    output.WriteLine("UNKNOWN COMMAND  Type 'help' to inspect this executor's command surface.");
            }

            return 0;
        }
        catch (Exception exception)
        {
            error.WriteLine($"HOST ERROR  {exception.Message}");
            return 1;
        }
        finally
        {
            executor.Dispose();
            output.WriteLine("SESSION CLOSED  executor disposed.");
        }
    }
}

/// <summary>
/// Executor contract: a host can operate different domain-specific executors without
/// taking ownership of their implementation or duplicating their runtime.
/// </summary>
internal interface IConsoleExecutor : IDisposable
{
    string Name { get; }
    string CurrentState { get; }
    void Start(TextWriter output);
    void WriteHelp(TextWriter output);
    CommandResult Execute(string command, TextWriter output);
}

internal sealed class OperatorLightExecutor : IConsoleExecutor
{
    private readonly ConsoleHostOptions _options;
    private readonly OperatorContext _context = new();
    private readonly FSMHandle _handle;
    private bool _disposed;

    public OperatorLightExecutor(ConsoleHostOptions options)
    {
        _options = options;
        FSM_API.Create.CreateFiniteStateMachine(
                options.DefinitionName,
                processRate: -1,
                processingGroup: options.ProcessingGroup)
            .State("Off", onEnter: state =>
            {
                if (state is OperatorContext context) context.IsOn = false;
            }, onUpdate: null, onExit: null)
            .State("On", onEnter: state =>
            {
                if (state is OperatorContext context) context.IsOn = true;
            }, onUpdate: null, onExit: null)
            .WithInitialState("Off")
            .Transition("Off", "On", state =>
                state is OperatorContext context && context.RequestedOn)
            .Transition("On", "Off", state =>
                state is OperatorContext context && !context.RequestedOn)
            .BuildDefinition();

        _handle = FSM_API.Create.CreateInstance(options.DefinitionName, _context, options.ProcessingGroup);
        FSM_API.Interaction.Update(options.ProcessingGroup);
    }

    public string Name => _options.DefinitionName;
    public string CurrentState => _handle.CurrentState;
    public bool IsEnergized => _context.IsOn;

    public void Start(TextWriter output) => output.WriteLine($"EXECUTOR READY  definition={Name}");

    public CommandResult Execute(string command, TextWriter output)
    {
        if (command.Equals("activate", StringComparison.OrdinalIgnoreCase))
        {
            _context.RequestedOn = true;
            TickTransition();
            PrintStatus(output);
            return CommandResult.Continue;
        }

        if (command.Equals("deactivate", StringComparison.OrdinalIgnoreCase))
        {
            _context.RequestedOn = false;
            TickTransition();
            PrintStatus(output);
            return CommandResult.Continue;
        }

        if (command.Equals("status", StringComparison.OrdinalIgnoreCase))
        {
            PrintStatus(output);
            return CommandResult.Continue;
        }

        return CommandResult.Unknown;
    }

    public void WriteHelp(TextWriter output)
    {
        output.WriteLine("EXECUTOR COMMANDS");
        output.WriteLine("  activate    Request the FSM to enter On");
        output.WriteLine("  deactivate  Request the FSM to enter Off");
        output.WriteLine("  status      Inspect current state and output");
        output.WriteLine("  help        Show this command reference");
        output.WriteLine("  quit        End the host session and dispose the executor");
        output.WriteLine();
        output.WriteLine("HOST CONTRACT");
        output.WriteLine("  Host owns streams, prompt, dispatch, and session lifetime.");
        output.WriteLine("  Executor owns its domain-specific commands and FSM_API composition.");
        output.WriteLine("  FSM_API owns state definitions, transitions, handles, and processing.");
    }

    private void TickTransition()
    {
        // Published FSM_API 1.0.13 selects a transition on one processing-group tick,
        // then enters the destination and runs OnEnter on the following tick.
        FSM_API.Interaction.Update(_options.ProcessingGroup);
        FSM_API.Interaction.Update(_options.ProcessingGroup);
    }

    private void PrintStatus(TextWriter output)
    {
        output.WriteLine($"STATE          {CurrentState}");
        output.WriteLine($"OUTPUT         {(_context.IsOn ? "ENERGIZED" : "DE-ENERGIZED")}");
        output.WriteLine($"CONTEXT        {_context.Name}");
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        FSM_API.Interaction.DestroyInstance(_handle);
    }

    private sealed class OperatorContext : IStateContext
    {
        public string Name { get; set; } = "ConsoleOperatorLight";
        public bool IsValid { get; set; } = true;
        public bool RequestedOn { get; set; }
        public bool IsOn { get; set; }
    }
}
