namespace LoadTester.Models;

public class RunConfig
{
    public required string Host { get; init; } 
    public required int Port { get; init; } 
    public required int Clients { get; init; } 
    public required int DurationSeconds { get; init; }
    public required int PingIntervalMs { get; init; }
    public required double LoadMsgsPerSecPerClient { get; init; }
    public required string RunId { get; init; }
    public required string CsvPath { get; init; }
    
    public required string RoutedCsvPath { get; init; }
    public required int BasePort { get; init; }
}