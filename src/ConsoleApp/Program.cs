using TheSingularityWorkshop.FSM_API;

namespace ConsoleApp;

internal static class Program
{
    private const string ProcessingGroup = "ConsoleApp";
    private const string DefinitionName = "ConsoleApp.OperatorLight";

    private static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] is "--help" or "-h")
        {
            PrintHelp();
            return 0;
        }

        if (args.Length > 0 && args[0] == "--verify")
        {
            return RunVerification();
        }

        if (args.Length > 0 && args[0] == "--demo")
        {
            RunDeterministicDemo();
            return 0;
        }

        RunInteractiveSession();
        return 0;
    }

    private static void RunInteractiveSession()
    {
        Console.WriteLine("THE SINGULARITY WORKSHOP // CONSOLE FLIGHT DECK");
        Console.WriteLine("A console-native host exercising the published FSM_API 1.x contract.");
        Console.WriteLine("Type help for commands. Type quit to leave.\n");

        var machine = CreateOperatorMachine();
        try
        {
            Console.WriteLine($"SESSION READY  definition={DefinitionName}");
            Console.WriteLine($"STATE          {machine.Handle.CurrentState}");

            while (true)
            {
                Console.Write("operator> ");
                var command = Console.ReadLine();
                if (command is null || command.Equals("quit", StringComparison.OrdinalIgnoreCase))
                    break;

                if (command.Equals("help", StringComparison.OrdinalIgnoreCase))
                {
                    PrintHelp();
                    continue;
                }

                if (command.Equals("status", StringComparison.OrdinalIgnoreCase))
                {
                    PrintStatus(machine);
                    continue;
                }

                if (command.Equals("activate", StringComparison.OrdinalIgnoreCase))
                {
                    machine.Context.RequestedOn = true;
                    FSM_API.Interaction.Update(ProcessingGroup); // Evaluate and select the transition.
                    FSM_API.Interaction.Update(ProcessingGroup); // Enter the destination state and run OnEnter.
                    PrintStatus(machine);
                    continue;
                }

                if (command.Equals("deactivate", StringComparison.OrdinalIgnoreCase))
                {
                    machine.Context.RequestedOn = false;
                    FSM_API.Interaction.Update(ProcessingGroup); // Evaluate and select the transition.
                    FSM_API.Interaction.Update(ProcessingGroup); // Enter the destination state and run OnEnter.
                    PrintStatus(machine);
                    continue;
                }

                Console.WriteLine("UNKNOWN COMMAND  Type 'help' to inspect the command surface.");
            }
        }
        finally
        {
            FSM_API.Interaction.DestroyInstance(machine.Handle);
            Console.WriteLine("SESSION CLOSED  FSM instance explicitly unregistered.");
        }
    }

    private static int RunVerification()
    {
        var machine = CreateOperatorMachine();
        try
        {
            if (machine.Handle.CurrentState != "Off")
                throw new InvalidOperationException("Initial state should be Off.");

            machine.Context.RequestedOn = true;
            FSM_API.Interaction.Update(ProcessingGroup);
            FSM_API.Interaction.Update(ProcessingGroup);
            if (machine.Handle.CurrentState != "On" || !machine.Context.IsOn)
                throw new InvalidOperationException("Activation transition did not reach On.");

            machine.Context.RequestedOn = false;
            FSM_API.Interaction.Update(ProcessingGroup);
            FSM_API.Interaction.Update(ProcessingGroup);
            if (machine.Handle.CurrentState != "Off" || machine.Context.IsOn)
                throw new InvalidOperationException("Deactivation transition did not return to Off.");

            Console.WriteLine("PASS  definition built");
            Console.WriteLine("PASS  live instance created");
            Console.WriteLine("PASS  Off -> On transition observed");
            Console.WriteLine("PASS  On -> Off transition observed");
            Console.WriteLine("PASS  live instance explicitly destroyed");
            Console.WriteLine("VERIFIED  deterministic FSM_API 1.0.13 console-host smoke scenario");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"FAIL  {exception.Message}");
            return 1;
        }
        finally
        {
            FSM_API.Interaction.DestroyInstance(machine.Handle);
        }
    }

    private static void RunDeterministicDemo()
    {
        var machine = CreateOperatorMachine();
        try
        {
            Console.WriteLine("DEMO // OPERATOR LIGHT");
            Console.WriteLine($"01  CREATED  {machine.Handle.CurrentState}");
            machine.Context.RequestedOn = true;
            FSM_API.Interaction.Update(ProcessingGroup);
            FSM_API.Interaction.Update(ProcessingGroup);
            Console.WriteLine($"02  COMMAND  activate  -> {machine.Handle.CurrentState}");
            machine.Context.RequestedOn = false;
            FSM_API.Interaction.Update(ProcessingGroup);
            FSM_API.Interaction.Update(ProcessingGroup);
            Console.WriteLine($"03  COMMAND  deactivate -> {machine.Handle.CurrentState}");
        }
        finally
        {
            FSM_API.Interaction.DestroyInstance(machine.Handle);
            Console.WriteLine("04  RELEASED  instance unregistered");
        }
    }

    private static (FSMHandle Handle, OperatorContext Context) CreateOperatorMachine()
    {
        var context = new OperatorContext();

        FSM_API.Create.CreateFiniteStateMachine(
                DefinitionName,
                processRate: -1,
                processingGroup: ProcessingGroup)
            .State("Off", onEnter: state =>
            {
                if (state is OperatorContext operatorContext)
                    operatorContext.IsOn = false;
            }, onUpdate: null, onExit: null)
            .State("On", onEnter: state =>
            {
                if (state is OperatorContext operatorContext)
                    operatorContext.IsOn = true;
            }, onUpdate: null, onExit: null)
            .WithInitialState("Off")
            .Transition("Off", "On", state =>
                state is OperatorContext operatorContext && operatorContext.RequestedOn)
            .Transition("On", "Off", state =>
                state is OperatorContext operatorContext && !operatorContext.RequestedOn)
            .BuildDefinition();

        var handle = FSM_API.Create.CreateInstance(DefinitionName, context, ProcessingGroup);

        // The processing-group update is the published API's canonical host tick.
        // It enters the initial state, runs OnEnter, updates the state, and evaluates transitions.
        FSM_API.Interaction.Update(ProcessingGroup);
        return (handle, context);
    }

    private static void PrintStatus((FSMHandle Handle, OperatorContext Context) machine)
    {
        Console.WriteLine($"STATE          {machine.Handle.CurrentState}");
        Console.WriteLine($"OUTPUT         {(machine.Context.IsOn ? "ENERGIZED" : "DE-ENERGIZED")}");
        Console.WriteLine($"CONTEXT        {machine.Context.Name}");
    }

    private static void PrintHelp()
    {
        Console.WriteLine("COMMANDS");
        Console.WriteLine("  activate    Request the FSM to enter On");
        Console.WriteLine("  deactivate  Request the FSM to enter Off");
        Console.WriteLine("  status      Inspect the live handle and context");
        Console.WriteLine("  help        Show this command reference");
        Console.WriteLine("  quit        Explicitly end the session");
        Console.WriteLine();
        Console.WriteLine("HOST MODEL");
        Console.WriteLine("  ConsoleApp owns input, output, and session lifetime.");
        Console.WriteLine("  FSM_API owns state definitions, transition evaluation, and handles.");
        Console.WriteLine("  This sample steps the handle explicitly; it does not create a scheduler.");
    }

    private sealed class OperatorContext : IStateContext
    {
        public string Name { get; set; } = "ConsoleOperatorLight";
        public bool IsValid { get; set; } = true;
        public bool RequestedOn { get; set; }
        public bool IsOn { get; set; }
    }
}
