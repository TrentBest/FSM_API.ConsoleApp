namespace ConsoleApp;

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
