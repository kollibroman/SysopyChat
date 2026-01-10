using System.Text;
using Spectre.Console;

namespace Client.Managers;

public class ConsoleManager
{
    private readonly object _lock = new();
    private readonly StringBuilder _inputBuffer = new();

    public async Task<string> ReadInputAsync(CancellationToken ct)
    {
        while (true)
        {
            if (!Console.KeyAvailable)
            {
                await Task.Delay(50, ct); // Poll to avoid pinning CPU
                continue;
            }
            
            var key = Console.ReadKey(intercept: true);

            lock (_lock)
            {
                switch (key.Key)
                {
                    case ConsoleKey.Enter:
                    {
                        var result = _inputBuffer.ToString();
                        _inputBuffer.Clear();
                        ClearLine(); 
                        PrintPrompt();
                        return result;
                    }
                    case ConsoleKey.Backspace when _inputBuffer.Length > 0:
                        _inputBuffer.Length--;
                        Console.Write("\b \b");
                        break;
                    default:
                    {
                        if (!char.IsControl(key.KeyChar))
                        {
                            _inputBuffer.Append(key.KeyChar);
                            Console.Write(key.KeyChar);
                        }

                        break;
                    }
                }
            }
        }
    }

    public void PrintServer(string text) => SafePrint(text, "Server", Color.Blue);
    public void PrintMe(string text) => SafePrint(text, "Me", Color.Green);
    public void PrintSystem(string text) => SafePrint(text, "System", Color.Grey);
    public void PrintError(string text) => SafePrint(text, "Error", Color.Red);

    private void SafePrint(string text, string header, Color color)
    {
        lock (_lock)
        {
            ClearLine();

            var panel = new Panel($"[{color.ToMarkup()}]{text}[/]")
                .Header(header)
                .BorderColor(color)
                .Expand();

            AnsiConsole.Write(panel);
            
            PrintPrompt();
            Console.Write(_inputBuffer.ToString());
        }
    }

    private void ClearLine()
    {
        Console.SetCursorPosition(0, Console.CursorTop);
        Console.Write(new string(' ', Console.WindowWidth));
        Console.SetCursorPosition(0, Console.CursorTop);
    }

    private void PrintPrompt() => AnsiConsole.Markup("Type message [yellow]>[/] ");
}