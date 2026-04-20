using System;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

public class ServerHandler
{
    public async Task HandleClient(TcpClient client)
    {
        try
        {
            var stream = client.GetStream();

            while (true)
            {
                string message;

                try
                {
                    message = await ReadMessage(stream);
                }
                catch
                {
                    break;
                }

                var parts = message.Split('-');

                if (parts.Length != 2)
                {
                    await SendMessage(stream, "EMPTY");
                    continue;
                }

                if (DataStore.Data.ContainsKey(parts[0]) &&
                    DataStore.Data[parts[0]].ContainsKey(parts[1]))
                {
                    int count = DataStore.Data[parts[0]][parts[1]];

                    // send count first
                    await SendMessage(stream, count.ToString());

                    for (int i = 0; i < count; i++)
                    {
                        string time = DateTime.Now.ToString("dd-MM-yyyy HH:mm:ss");
                        await SendMessage(stream, time);
                        await Task.Delay(1000);
                    }
                }
                else
                {
                    await SendMessage(stream, "EMPTY");
                }
            }
        }
        finally
        {
            client.Close();
        }
    }

    private async Task<string> ReadMessage(NetworkStream stream)
    {
        byte[] lengthBuffer = new byte[4];
        await stream.ReadAsync(lengthBuffer, 0, 4);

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

    private async Task SendMessage(NetworkStream stream, string message)
    {
        string encrypted = CryptoHelper.Encrypt(message);
        byte[] data = Encoding.UTF8.GetBytes(encrypted);

        byte[] lengthBytes = BitConverter.GetBytes(data.Length);

        await stream.WriteAsync(lengthBytes, 0, lengthBytes.Length);
        await stream.WriteAsync(data, 0, data.Length);
        await stream.FlushAsync();
    }
}