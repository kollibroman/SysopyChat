using Spectre.Console;

namespace Client.UI;

public class LayoutBuilder
{
    public static void BuildStarterPanel()
    {
        var figlet = new FigletText("Chat")
        {
            Color = Color.Aqua,
            Justification = Justify.Center
        };
  
        AnsiConsole.Write(figlet);
    }
}