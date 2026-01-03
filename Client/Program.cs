using System.Net;
using System.Net.Sockets;
using System.Text;

internal class Program
{
    static void Main()
    {
        TcpClient client = new TcpClient();
        client.Connect("127.0.0.1", 3000);
        
        Console.WriteLine("Connected to server " + client.Client.RemoteEndPoint);
        NetworkStream stream = client.GetStream();
        
        string message = "Hello, server!";
        byte[] buffer = Encoding.ASCII.GetBytes(message);
        
        stream.Write(buffer, 0, buffer.Length);
        Console.WriteLine("Sent message: " + message);
        
        buffer = new byte[1024];
        int bytesRead = stream.Read(buffer, 0, buffer.Length);
        string response = Encoding.ASCII.GetString(buffer, 0, bytesRead);
        
        Console.WriteLine("Received response: " + response);
        
        
        stream.Close();
        client.Close();
    }
}