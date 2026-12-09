namespace ConsoleApp;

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
