using Spectre.Console;

namespace Client.UI;

public class ConsoleUtil
{
    public static void ShowPanelWithMessage(string? text)
    {
        var panel = new Panel(text ?? string.Empty)
            .SquareBorder();
        
        AnsiConsole.Write(panel);
    }
}