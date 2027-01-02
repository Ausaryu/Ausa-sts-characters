using System;
using MegaCrit.Sts2.Core.Logging;

namespace KoishiKomeiji.Core;

/// <summary>
/// Logger that writes to the game log (godot.log, under %APPDATA%\SlayTheSpire2\logs),
/// every line prefixed with the mod name, for example "[Koishi] loaded".
/// </summary>
public sealed class ModLogger
{
    private readonly string _prefix;

    // Where lines go. The game logger needs the running engine: the smoke test swaps it out.
    internal static Action<LogLevel, string> Writer { get; set; } = WriteToGameLog;

    private ModLogger(string modName)
    {
        ModName = modName;
        _prefix = $"[{modName}] ";
    }

    /// <summary>Name shown in the prefix of every line.</summary>
    public string ModName { get; }

    /// <summary>Creates a logger for the given mod name.</summary>
    public static ModLogger For(string modName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(modName);
        return new ModLogger(modName);
    }

    /// <summary>Verbose information, hidden at the default log level.</summary>
    public void Debug(string message) => Writer(LogLevel.Debug, _prefix + message);

    /// <summary>General information.</summary>
    public void Info(string message) => Writer(LogLevel.Info, _prefix + message);

    /// <summary>Non critical problem.</summary>
    public void Warn(string message) => Writer(LogLevel.Warn, _prefix + message);

    /// <summary>Critical problem that does not stop the game (printed with a stack trace).</summary>
    public void Error(string message) => Writer(LogLevel.Error, _prefix + message);

    private static void WriteToGameLog(LogLevel level, string line)
    {
        switch (level)
        {
            case LogLevel.Error:
                Log.Error(line, 4);
                break;
            case LogLevel.Warn:
                Log.Warn(line, 4);
                break;
            case LogLevel.Debug:
                Log.Debug(line, 4);
                break;
            default:
                Log.Info(line, 4);
                break;
        }
    }
}
