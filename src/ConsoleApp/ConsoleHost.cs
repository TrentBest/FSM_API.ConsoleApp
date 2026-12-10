namespace ConsoleApp;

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

        var exitCode = 0;
        try
        {
            if (options.ShowBanner)
            {
                output.WriteLine("THE SINGULARITY WORKSHOP // CONSOLE FLIGHT DECK");
                output.WriteLine("A configurable console host for domain-specific executors.");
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
        }
        catch (Exception exception)
        {
            error.WriteLine($"HOST ERROR  {exception.Message}");
            exitCode = 1;
        }
        finally
        {
            try
            {
                executor.Dispose();
            }
            catch (Exception exception)
            {
                error.WriteLine($"EXECUTOR DISPOSAL ERROR  {exception.Message}");
                exitCode = 1;
            }

            output.WriteLine("SESSION CLOSED  executor disposal attempted.");
        }

        return exitCode;
    }
}
