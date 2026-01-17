using LoadTester.Models;

namespace LoadTester.Services;

public class ArgHelper
{
    public static RunConfig ParseArgs(string[] args)
    {
        // Minimal parsing; you can expand as needed.
        // Usage example:
        // dotnet run --project LoadTester -- --clients 200 --duration 60 --pingMs 1000 --load 2 --csv ./out/rtt.csv

        int GetInt(string name, int def)
        {
            var i = Array.IndexOf(args, name);
            return (i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out var v)) ? v : def;
        }

        double GetDouble(string name, double def)
        {
            var i = Array.IndexOf(args, name);
            return (i >= 0 && i + 1 < args.Length && double.TryParse(args[i + 1], System.Globalization.CultureInfo.InvariantCulture, out var v)) ? v : def;
        }

        string GetString(string name, string def)
        {
            var i = Array.IndexOf(args, name);
            return (i >= 0 && i + 1 < args.Length) ? args[i + 1] : def;
        }

        return new RunConfig
        {
            Host = GetString("--host", "127.0.0.1"),
            Port = GetInt("--port", 3000),
            Clients = GetInt("--clients", 50),
            DurationSeconds = GetInt("--duration", 30),
            PingIntervalMs = GetInt("--pingMs", 1000),
            LoadMsgsPerSecPerClient = GetDouble("--load", 1.0),
            RunId = GetString("--runId", $"run-{DateTime.UtcNow:yyyyMMddHHmmss}"),
            CsvPath = GetString("--csv", "./out/rtt_samples.csv"),
            RoutedCsvPath = GetString("--routedCsv", "./out/routed_latency.csv"),
            BasePort = GetInt("--basePort", 3000),
        };
    }
}