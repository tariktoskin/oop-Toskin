using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using SeaBattle.Model;

namespace SeaBattle.Network;

public class Connection : IDisposable
{
    public const int Port = 5050;
    private readonly TcpClient client;
    private readonly StreamReader reader;
    private readonly StreamWriter writer;

    private Connection(TcpClient client)
    {
        this.client = client;
        var stream = client.GetStream();
        reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true) { AutoFlush = true };
    }

    public static async Task<Connection> HostAsync(CancellationToken token)
    {
        var listener = new TcpListener(IPAddress.Any, Port);
        listener.Start();
        try { return new Connection(await listener.AcceptTcpClientAsync(token)); }
        finally { listener.Stop(); }
    }

    public static async Task<Connection> JoinAsync(string address, CancellationToken token)
    {
        var client = new TcpClient();
        try
        {
            await client.ConnectAsync(address, Port, token);
            return new Connection(client);
        }
        catch { client.Dispose(); throw; }
    }

    public Task SendShotAsync(int x, int y) => writer.WriteLineAsync($"SHOT {x} {y}");

    public Task SendResultAsync(ShotInfo info)
    {
        string line = $"RESULT {info.Result} {(info.AllSunk ? 1 : 0)} {info.SunkCells.Count}";
        foreach (var p in info.SunkCells) line += $" {p.X} {p.Y}";
        return writer.WriteLineAsync(line);
    }

    public async Task<string[]> ReceiveAsync(CancellationToken token)
    {
        string? line = await reader.ReadLineAsync(token);
        if (line == null) throw new IOException("Соперник отключился");
        return line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    public static (int X, int Y) ReadShot(string[] parts)
    {
        if (parts.Length != 3 || parts[0] != "SHOT" ||
            !int.TryParse(parts[1], out int x) || !int.TryParse(parts[2], out int y))
            throw new RuleException("Неверное сообщение SHOT");
        return (x, y);
    }

    public static ShotInfo ReadResult(string[] parts)
    {
        if (parts.Length < 4 || parts[0] != "RESULT" ||
            !Enum.TryParse<ShotResult>(parts[1], out var result) || !Enum.IsDefined(result) ||
            (parts[2] != "0" && parts[2] != "1") ||
            !int.TryParse(parts[3], out int count) || count < 0 || count > 4 || parts.Length != 4 + count * 2)
            throw new RuleException("Неверное сообщение RESULT");
        var cells = new List<(int X, int Y)>();
        for (int i = 0; i < count; i++)
        {
            if (!int.TryParse(parts[4 + 2 * i], out int x) || !int.TryParse(parts[5 + 2 * i], out int y))
                throw new RuleException("Неверные координаты корабля");
            cells.Add((x, y));
        }
        return new ShotInfo(result, parts[2] == "1", cells);
    }

    public void Dispose() => client.Dispose();
}
