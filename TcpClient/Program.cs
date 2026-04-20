using System;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

class Program
{
    static async Task Main()
    {
        TcpClient client = new TcpClient();
        await client.ConnectAsync("127.0.0.1", 5000);

        var stream = client.GetStream();

        Console.WriteLine("Connected to server.");

        while (true)
        {
            Console.Write("\nEnter input (or 'exit'): ");
            string input = Console.ReadLine();

            if (input.ToLower() == "exit")
                break;

            await SendMessage(stream, input);

            string countStr = await ReadMessage(stream);

            if (countStr == "EMPTY")
            {
                Console.WriteLine("Server: EMPTY");
                continue;
            }

            int count = int.Parse(countStr);

            for (int i = 0; i < count; i++)
            {
                string response = await ReadMessage(stream);
                Console.WriteLine("Server: " + response);
            }
        }

        client.Close();
    }

    private static async Task SendMessage(NetworkStream stream, string message)
    {
        string encrypted = CryptoHelper.Encrypt(message);
        byte[] data = Encoding.UTF8.GetBytes(encrypted);

        byte[] lengthBytes = BitConverter.GetBytes(data.Length);

        await stream.WriteAsync(lengthBytes, 0, lengthBytes.Length);
        await stream.WriteAsync(data, 0, data.Length);
        await stream.FlushAsync();
    }

    private static async Task<string> ReadMessage(NetworkStream stream)
    {
        byte[] lengthBuffer = new byte[4];
        int read = await stream.ReadAsync(lengthBuffer, 0, 4);

        if (read == 0)
            throw new Exception("Disconnected");

        int messageLength = BitConverter.ToInt32(lengthBuffer, 0);

        byte[] buffer = new byte[messageLength];
        int totalRead = 0;

        while (totalRead < messageLength)
        {
            int bytesRead = await stream.ReadAsync(buffer, totalRead, messageLength - totalRead);

            if (bytesRead == 0)
                throw new Exception("Disconnected");

            totalRead += bytesRead;
        }

        string encrypted = Encoding.UTF8.GetString(buffer);
        return CryptoHelper.Decrypt(encrypted);
    }
}