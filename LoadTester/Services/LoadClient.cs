using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using LoadTester.Csv;
using LoadTester.Models;
using Shared.Models;

namespace LoadTester.Services;

public sealed class LoadClient : IAsyncDisposable
{
    private readonly RunConfig _cfg;
    private readonly int _clientIndex;
    private int SourcePort { get; }

    private readonly TcpClient _tcp = new();
    private NetworkStream? _stream;
    private StreamReader? _reader;

    private long _pingId;
    private long _routeId;

    private readonly ConcurrentDictionary<long, long> _pending = new();

    public LoadClient(RunConfig cfg, int clientIndex, int sourcePort)
    {
        _cfg = cfg;
        _clientIndex = clientIndex;
        SourcePort = sourcePort;
    }

    public async Task ConnectAsync(CancellationToken ct)
    {
        await _tcp.ConnectAsync(_cfg.Host, _cfg.Port, ct);
        _stream = _tcp.GetStream();
        _reader = new StreamReader(_stream, Encoding.UTF8, leaveOpen: true);

        // Register/announce to server (server ties identity to SourcePort)
        await SendMessageAsync(destinationPort: 0, text: "LOADTEST_HELLO", ct);
    }

    private async Task SendMessageAsync(int destinationPort, string text, CancellationToken ct)
    {
        var msg = new MessageModel
        {
            SourcePort = SourcePort,
            DestinationPort = destinationPort,
            Text = text
        };

        var json = JsonSerializer.Serialize(msg);
        var bytes = Encoding.UTF8.GetBytes(json + "\n");
        await _stream!.WriteAsync(bytes, ct);
    }

    private int PortToClientId(int port) => port - _cfg.BasePort;

    public async Task RunReceiverAsync(CsvWriter rttCsv, CsvWriter routedCsv, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested)
            {
                var line = await _reader!.ReadLineAsync(ct);
                if (line is null) break;

                MessageModel? msg;
                try { msg = JsonSerializer.Deserialize<MessageModel>(line); }
                catch { continue; }

                var text = msg?.Text ?? "";

                if (text.StartsWith("PING|", StringComparison.Ordinal))
                {
                    // Format: PING|<pingId>|<sentTicks>
                    var parts = text.Split('|');
                    if (parts.Length < 3) continue;
                    if (!long.TryParse(parts[1], out var pingId)) continue;

                    if (!_pending.TryRemove(pingId, out var sentTicks))
                        continue;

                    var rttMs = (Stopwatch.GetTimestamp() - sentTicks) * 1000.0 / Stopwatch.Frequency;

                    rttCsv.Enqueue(
                        DateTime.UtcNow.ToString("O"),
                        _cfg.RunId,
                        _clientIndex.ToString(),
                        _cfg.Clients.ToString(),
                        _cfg.LoadMsgsPerSecPerClient.ToString(System.Globalization.CultureInfo.InvariantCulture),
                        _cfg.PingIntervalMs.ToString(),
                        rttMs.ToString("F3", System.Globalization.CultureInfo.InvariantCulture),
                        "true",
                        ""
                    );

                    continue;
                }

                if (text.StartsWith("ROUTE|", StringComparison.Ordinal))
                {
                    // Format: ROUTE|<msgId>|<sendTicks>|<srcPort>|<dstPort>
                    var parts = text.Split('|');
                    if (parts.Length < 5) continue;

                    if (!long.TryParse(parts[1], out var msgId)) continue;
                    if (!long.TryParse(parts[2], out var sendTicks)) continue;
                    if (!int.TryParse(parts[3], out var srcPort)) continue;
                    if (!int.TryParse(parts[4], out var dstPort)) continue;

                    var recvTicks = Stopwatch.GetTimestamp();
                    var latencyMs = (recvTicks - sendTicks) * 1000.0 / Stopwatch.Frequency;

                    routedCsv.Enqueue(
                        DateTime.UtcNow.ToString("O"),
                        _cfg.RunId,
                        PortToClientId(srcPort).ToString(),
                        PortToClientId(dstPort).ToString(),
                        srcPort.ToString(),
                        dstPort.ToString(),
                        msgId.ToString(),
                        latencyMs.ToString("F3", System.Globalization.CultureInfo.InvariantCulture),
                        "true",
                        ""
                    );

                    continue;
                }

                // ignore other messages (server banners, device lists, etc.)
            }
        }
        catch (Exception ex)
        {
            // Log receiver errors into both files so you can correlate failures.
            var now = DateTime.UtcNow.ToString("O");
            var err = ex.GetType().Name;

            rttCsv.Enqueue(
                now, _cfg.RunId, _clientIndex.ToString(), _cfg.Clients.ToString(),
                _cfg.LoadMsgsPerSecPerClient.ToString(System.Globalization.CultureInfo.InvariantCulture),
                _cfg.PingIntervalMs.ToString(),
                "", "false", err
            );

            routedCsv.Enqueue(
                now, _cfg.RunId,
                "", "", "", "", "", "",
                "false", err
            );
        }
    }

    public async Task RunPingLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var id = Interlocked.Increment(ref _pingId);
            var sent = Stopwatch.GetTimestamp();
            _pending[id] = sent;

            // Self-route RTT probe
            await SendMessageAsync(SourcePort, $"PING|{id}|{sent}", ct);

            await Task.Delay(_cfg.PingIntervalMs, ct);
        }
    }

    public async Task RunLoadLoopAsync(int[] allPorts, CancellationToken ct)
    {
        if (_cfg.LoadMsgsPerSecPerClient <= 0) return;

        var rng = new Random(unchecked(Environment.TickCount * 31 + _clientIndex));
        var delayMs = (int)Math.Max(1, 1000.0 / _cfg.LoadMsgsPerSecPerClient);

        while (!ct.IsCancellationRequested)
        {
            var dst = allPorts[rng.Next(allPorts.Length)];
            if (dst == SourcePort)
                dst = allPorts[(Array.IndexOf(allPorts, dst) + 1) % allPorts.Length];

            var msgId = Interlocked.Increment(ref _routeId);
            var sendTicks = Stopwatch.GetTimestamp();

            // Routed latency probe + load generator in one message
            await SendMessageAsync(dst, $"ROUTE|{msgId}|{sendTicks}|{SourcePort}|{dst}", ct);

            await Task.Delay(delayMs, ct);
        }
    }

    public async ValueTask DisposeAsync()
    {
        try { _stream?.Dispose(); } catch { }
        try { _tcp.Dispose(); } catch { }
        await Task.CompletedTask;
    }
}