using System.Text;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Runs;

namespace RelicTrade.Diagnostics;

/// <summary>
/// Release-safe, short error file writer. No upload, no network.
/// Writes through ModStorage (workshop rule 6) and only reports exceptions that visibly come from RelicTrade.
/// </summary>
internal static class ErrorReport
{
    public const string ModVersion = "0.1.0";
    private const int MaxStackChars = 4000;

    private static ModStorage? _storage;

    private static ModStorage? Storage
    {
        get
        {
            if (_storage != null) return _storage;
            try
            {
                _storage = ModStorage.For(Entry.ModId);
            }
            catch
            {
                // Reporting must never throw.
            }

            return _storage;
        }
    }

    public static void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception ex && IsOurs(ex))
                Write("AppDomain.UnhandledException", ex);
        };

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            if (IsOurs(args.Exception))
                Write("TaskScheduler.UnobservedTaskException", args.Exception);
        };
    }

    public static void Write(string phase, Exception exception)
    {
        try
        {
            var time = DateTime.Now;
            var text = BuildText(phase, exception);
            Storage?.WriteText($"errors/RelicTradeError_{time:yyyyMMdd_HHmmss}.txt", text);
        }
        catch
        {
            // Reporting must never throw.
        }
    }

    private static string BuildText(string phase, Exception exception)
    {
        var sb = new StringBuilder();
        sb.AppendLine("RelicTrade error report");
        sb.AppendLine($"time: {DateTimeOffset.Now:O}");
        sb.AppendLine($"mod: {ModVersion}");
        sb.AppendLine($"game: {GameVersion()}");
        sb.AppendLine($"role: {RunManager.Instance?.NetService?.Type.ToString() ?? "unknown"}");
        sb.AppendLine($"players: {RunManager.Instance?.DebugOnlyGetState()?.Players.Count ?? 0}");
        sb.AppendLine($"phase: {phase}");
        sb.AppendLine($"type: {exception.GetType().FullName}");
        sb.AppendLine($"message: {exception.Message}");
        sb.AppendLine("stack:");
        var stack = exception.ToString();
        sb.AppendLine(stack.Length <= MaxStackChars ? stack : stack[..MaxStackChars]);
        return sb.ToString();
    }

    private static string GameVersion()
    {
        try
        {
            return ModHelper.GetGameVersion() ?? "unknown";
        }
        catch
        {
            return "unknown";
        }
    }

    private static bool IsOurs(Exception exception)
    {
        if (exception is AggregateException aggregate)
            return aggregate.Flatten().InnerExceptions.Any(IsOurs);

        var text = exception.ToString();
        return text.Contains("RelicTrade", StringComparison.OrdinalIgnoreCase)
               || text.Contains("TradeManager", StringComparison.OrdinalIgnoreCase);
    }
}
