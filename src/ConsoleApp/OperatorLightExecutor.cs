using TheSingularityWorkshop.FSM_API;

namespace ConsoleApp;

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
