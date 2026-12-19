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

#if WORKSHOP_USE_REPOSITORY_SOURCES
        if (mode == RunMode.InspectExperienceManifest)
            return ExperienceManifestInspector.Run(options.ExperienceManifestPath, Console.Out, Console.Error);
#endif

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

            var startupFailureExecutor = new LifecycleProbeExecutor(failOnStart: true);
            var startupFailureOutput = new StringWriter();
            var startupFailureErrors = new StringWriter();
            var startupFailureExit = new ConsoleHost().Run(
                new StringReader(string.Empty),
                startupFailureOutput,
                startupFailureErrors,
                startupFailureExecutor,
                options with { ShowBanner = false, Prompt = "startup-failure> " });

            if (startupFailureExit != 1 || startupFailureExecutor.DisposeCount != 1 ||
                !startupFailureErrors.ToString().Contains("HOST ERROR", StringComparison.Ordinal) ||
                !startupFailureOutput.ToString().Contains("SESSION CLOSED", StringComparison.Ordinal))
                throw new InvalidOperationException("A startup failure did not report the error and dispose the executor exactly once.");

            Console.WriteLine("PASS  startup failures are reported and the executor is disposed exactly once");

            var commandFailureExecutor = new LifecycleProbeExecutor(failOnExecute: true);
            var commandFailureOutput = new StringWriter();
            var commandFailureErrors = new StringWriter();
            var commandFailureExit = new ConsoleHost().Run(
                new StringReader("explode" + Environment.NewLine),
                commandFailureOutput,
                commandFailureErrors,
                commandFailureExecutor,
                options with { ShowBanner = false, Prompt = "command-failure> " });

            if (commandFailureExit != 1 || commandFailureExecutor.DisposeCount != 1 ||
                !commandFailureErrors.ToString().Contains("HOST ERROR", StringComparison.Ordinal) ||
                !commandFailureOutput.ToString().Contains("SESSION CLOSED", StringComparison.Ordinal))
                throw new InvalidOperationException("A command failure did not report the error and dispose the executor exactly once.");

            Console.WriteLine("PASS  command failures are reported and the executor is disposed exactly once");

            var executorExit = new LifecycleProbeExecutor(commandResult: CommandResult.Exit);
            var executorExitOutput = new StringWriter();
            var executorExitCode = new ConsoleHost().Run(
                new StringReader("finish" + Environment.NewLine),
                executorExitOutput,
                TextWriter.Null,
                executorExit,
                options with { ShowBanner = false, Prompt = "executor-exit> " });

            if (executorExitCode != 0 || executorExit.DisposeCount != 1 ||
                !executorExitOutput.ToString().Contains("SESSION CLOSED", StringComparison.Ordinal))
                throw new InvalidOperationException("An executor-requested exit did not close and dispose the session exactly once.");

            Console.WriteLine("PASS  executor-requested exit closes and disposes the session exactly once");

            var disposalTranscript = new StringWriter();
            var disposalErrors = new StringWriter();
            var disposalExit = new ConsoleHost().Run(
                new StringReader("quit\n"),
                disposalTranscript,
                disposalErrors,
                new DisposalFailureExecutor(),
                options with { ShowBanner = false, Prompt = "dispose> " });

            if (disposalExit != 1 ||
                !disposalErrors.ToString().Contains("EXECUTOR DISPOSAL ERROR", StringComparison.Ordinal) ||
                !disposalTranscript.ToString().Contains("SESSION CLOSED", StringComparison.Ordinal))
                throw new InvalidOperationException("Executor disposal failure was not reported while preserving session closure.");

            Console.WriteLine("PASS  executor disposal failures are reported without skipping session closure");
            Console.WriteLine("VERIFIED  configurable console host and FSM_API 1.0.13 operator-light executor");
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine($"FAIL  {exception.Message}");
            return 1;
        }
    }

    private sealed class LifecycleProbeExecutor(
        bool failOnStart = false,
        bool failOnExecute = false,
        CommandResult commandResult = CommandResult.Continue) : IConsoleExecutor
    {
        public string Name => "lifecycle-probe";
        public string CurrentState => "Ready";
        public int DisposeCount { get; private set; }

        public void Start(TextWriter output)
        {
            if (failOnStart)
                throw new InvalidOperationException("intentional startup fault");
        }

        public void WriteHelp(TextWriter output) { }

        public CommandResult Execute(string command, TextWriter output)
        {
            if (failOnExecute)
                throw new InvalidOperationException("intentional command fault");
            return commandResult;
        }

        public void Dispose() => DisposeCount++;
    }

    private sealed class DisposalFailureExecutor : IConsoleExecutor
    {
        public string Name => "disposal-failure-check";
        public string CurrentState => "Ready";
        public void Start(TextWriter output) { }
        public void WriteHelp(TextWriter output) { }
        public CommandResult Execute(string command, TextWriter output) => CommandResult.Continue;
        public void Dispose() => throw new InvalidOperationException("intentional verification fault");
    }
}
