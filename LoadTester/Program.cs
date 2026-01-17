using LoadTester.Csv;
using LoadTester.Services;

var cfg = ArgHelper.ParseArgs(args);

await using var rttCsv = new CsvWriter(
    cfg.CsvPath,
    "timestampUtc,runId,clientId,clientsTotal,loadMsgsPerSecPerClient,pingIntervalMs,rttMs,ok,details"
);

await using var routedCsv = new CsvWriter(
    cfg.RoutedCsvPath,
    "timestampUtc,runId,srcClientId,dstClientId,srcPort,dstPort,msgId,latencyMs,ok,details"
);

using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(cfg.DurationSeconds));
var ct = cts.Token;

// Deterministic identity ports (must be unique per client)
var ports = Enumerable.Range(0, cfg.Clients).Select(i => cfg.BasePort + i).ToArray();

var clients = ports.Select((p, i) => new LoadClient(cfg, i, p)).ToArray();

foreach (var c in clients)
    await c.ConnectAsync(ct);

var tasks = new List<Task>(cfg.Clients * 3);
foreach (var c in clients)
{
    tasks.Add(c.RunReceiverAsync(rttCsv, routedCsv, ct));
    tasks.Add(c.RunPingLoopAsync(ct));
    tasks.Add(c.RunLoadLoopAsync(ports, ct));
}

try
{
    await Task.WhenAll(tasks);
}
catch (OperationCanceledException)
{
    /* normal */
}

foreach (var c in clients)
    await c.DisposeAsync();