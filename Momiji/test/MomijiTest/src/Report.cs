using System.Diagnostics;

namespace MomijiTest;

/// <summary>Résultats, une ligne par vérification : PASS/FAIL/INFO. Capte aussi les erreurs écrites par le jeu.</summary>
public static class Report
{
    private static readonly Stopwatch Clock = Stopwatch.StartNew();
    private static readonly List<string> Errors = [];
    private static StreamWriter? _out;

    public static int Passed { get; private set; }
    public static int Failed { get; private set; }
    public static double Elapsed => Clock.Elapsed.TotalSeconds;

    public static void Open()
    {
        _out = new StreamWriter(System.Environment.GetEnvironmentVariable("MOMIJI_TEST_OUT")!) { AutoFlush = true };
        Log.LogCallback += (level, text, _) =>
        {
            if (level == LogLevel.Error)
            {
                lock (Errors)
                {
                    Errors.Add(text);
                }
            }
        };
    }

    /// <summary>Erreurs du jeu depuis le dernier appel.</summary>
    public static List<string> TakeErrors()
    {
        lock (Errors)
        {
            List<string> copy = [.. Errors];
            Errors.Clear();
            return copy;
        }
    }

    public static void Info(string text) => Write("INFO", text);

    public static bool Check(string name, bool ok, string detail = "")
    {
        if (ok) Passed++; else Failed++;
        Write(ok ? "PASS" : "FAIL", detail == "" ? name : $"{name} | {detail}");
        return ok;
    }

    public static bool Equal<T>(string name, T expected, T actual) =>
        Check(name, EqualityComparer<T>.Default.Equals(expected, actual), $"expected {expected}, got {actual}");

    public static void Close() => Write("DONE", $"{Passed} passed, {Failed} failed, {Elapsed:0.0}s");

    private static void Write(string kind, string text)
    {
        lock (Clock)
        {
            _out?.WriteLine($"{kind} {text.Replace("\n", " \\n ")}");
        }
    }
}
