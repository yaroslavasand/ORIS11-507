using System.Net.Sockets;

Console.Write("Введите свое имя: ");
string? userName = Console.ReadLine();

if (string.IsNullOrWhiteSpace(userName))
{
    Console.WriteLine("Имя не может быть пустым.");
    return;
}

var client = new TcpClient();

try
{
    await client.ConnectAsync("127.0.0.1", 8888);
    Console.WriteLine($"Добро пожаловать, {userName}");

    NetworkStream stream = client.GetStream();
    var reader = new StreamReader(stream);
    var writer = new StreamWriter(stream) { AutoFlush = true };

    await writer.WriteLineAsync(userName);

    _ = Task.Run(() => ReceiveMessagesAsync(reader));

    await SendMessagesAsync(writer);
}
catch (Exception ex)
{
    Console.WriteLine($"Ошибка подключения: {ex.Message}");
}
finally
{
    client.Close();
}

static async Task ReceiveMessagesAsync(StreamReader reader)
{
    while (true)
    {
        try
        {
            string? message = await reader.ReadLineAsync();

            if (string.IsNullOrEmpty(message))
            {
                continue;
            }

            Console.WriteLine(message);
        }
        catch
        {
            Console.WriteLine("Подключение прервано!");
            Environment.Exit(0);
        }
    }
}

static async Task SendMessagesAsync(StreamWriter writer)
{
    Console.WriteLine("Введите сообщение и нажмите Enter:");

    while (true)
    {
        string? message = Console.ReadLine();
        await writer.WriteLineAsync(message);
    }
}
