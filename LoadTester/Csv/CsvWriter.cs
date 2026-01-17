using System.Collections.Concurrent;

namespace LoadTester.Csv;

public sealed class CsvWriter : IAsyncDisposable
{
    private readonly ConcurrentQueue<string> _queue = new();
    private readonly CancellationTokenSource _cts = new();
    private readonly Task _writerTask;
    private readonly StreamWriter _writer;

    public CsvWriter(string path, string header)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        _writer = new StreamWriter(File.Open(path, FileMode.Create, FileAccess.Write, FileShare.Read))
        {
            AutoFlush = false
        };
        _writer.WriteLine(header);

        _writerTask = Task.Run(async () =>
        {
            while (!_cts.IsCancellationRequested)
            {
                await Task.Delay(100, _cts.Token);

                while (_queue.TryDequeue(out var line))
                    await _writer.WriteLineAsync(line);

                await _writer.FlushAsync();
            }

            while (_queue.TryDequeue(out var line2))
                await _writer.WriteLineAsync(line2);

            await _writer.FlushAsync();
        });
    }

    public void Enqueue(params string?[] cols)
    {
        var line = string.Join(",", cols.Select(Csv.Escape));
        _queue.Enqueue(line);
    }

    public async ValueTask DisposeAsync()
    {
        _cts.Cancel();
        try { await _writerTask; } catch { /* best-effort shutdown */ }
        await _writer.DisposeAsync();
        _cts.Dispose();
    }
}