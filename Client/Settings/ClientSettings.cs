namespace Client.Settings;

public record ClientSettings
{
    public int Port { get; set; }

    public ClientSettings()
    {
        var rand = new Random();

        Port = rand.Next(3001, 4000);
    }
}