using System.Net.WebSockets;
using System.Text;
using StardewModdingAPI;

namespace BentleyPlayz.TwitchChat;

internal sealed class TwitchIrcClient
{
    private static readonly Uri IrcWebSocketUri = new("wss://irc-ws.chat.twitch.tv:443");
    private readonly ModConfig config;
    private readonly string channel;
    private readonly Action<string> publish;
    private readonly IMonitor monitor;

    public TwitchIrcClient(ModConfig config, string channel, Action<string> publish, IMonitor monitor)
    {
        this.config = config;
        this.channel = channel.Trim().TrimStart('@').ToLowerInvariant();
        this.publish = publish;
        this.monitor = monitor;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        int delay = Math.Clamp(config.ReconnectDelaySeconds, 3, 120);

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                using var socket = new ClientWebSocket();
                socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
                monitor.Log($"Connecting anonymously to Twitch chat for #{channel}...", LogLevel.Info);
                await socket.ConnectAsync(IrcWebSocketUri, cancellationToken);

                string anonymousName = "justinfan" + Random.Shared.Next(10000, 99999999);
                await SendLineAsync(socket, $"NICK {anonymousName}", cancellationToken);
                await SendLineAsync(socket, $"USER {anonymousName} 8 * :{anonymousName}", cancellationToken);
                await SendLineAsync(socket, $"JOIN #{channel}", cancellationToken);

                monitor.Log($"Connected to Twitch chat as an anonymous viewer in #{channel}.", LogLevel.Info);
                await ReceiveLoopAsync(socket, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                monitor.Log($"Twitch chat connection error: {ex.GetBaseException().Message}", LogLevel.Warn);
            }

            if (!cancellationToken.IsCancellationRequested)
            {
                monitor.Log($"Twitch chat connection ended. Reconnecting in {delay} seconds.", LogLevel.Info);
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(delay), cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private async Task ReceiveLoopAsync(ClientWebSocket socket, CancellationToken ct)
    {
        byte[] buffer = new byte[8192];
        var pending = new StringBuilder();

        while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            WebSocketReceiveResult result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
            if (result.MessageType == WebSocketMessageType.Close)
                return;
            if (result.MessageType != WebSocketMessageType.Text)
                continue;

            pending.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
            string accumulated = pending.ToString();
            int newline;

            while ((newline = accumulated.IndexOf('\n')) >= 0)
            {
                string line = accumulated[..newline].TrimEnd('\r');
                accumulated = accumulated[(newline + 1)..];
                await ProcessLineAsync(socket, line, ct);
            }

            pending.Clear();
            pending.Append(accumulated);
        }
    }

    private async Task ProcessLineAsync(ClientWebSocket socket, string line, CancellationToken ct)
    {
        if (line.Length == 0)
            return;

        if (line.StartsWith("PING ", StringComparison.OrdinalIgnoreCase))
        {
            await SendLineAsync(socket, "PONG " + line[5..], ct);
            return;
        }

        int commandStart = line.IndexOf(" PRIVMSG ", StringComparison.Ordinal);
        if (commandStart < 0)
            return;

        int messageStart = line.IndexOf(" :", commandStart, StringComparison.Ordinal);
        if (messageStart < 0 || messageStart + 2 >= line.Length)
            return;

        string prefix = line.StartsWith(':') ? line[1..commandStart] : "";
        int bang = prefix.IndexOf('!');
        string username = bang >= 0 ? prefix[..bang] : prefix;
        string message = line[(messageStart + 2)..];

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(message))
            return;

        string formatted = config.ChatFormat
            .Replace("{user}", CleanForChat(username), StringComparison.OrdinalIgnoreCase)
            .Replace("{message}", CleanForChat(message), StringComparison.OrdinalIgnoreCase);

        publish(formatted);
    }

    private static async Task SendLineAsync(ClientWebSocket socket, string line, CancellationToken ct)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(line + "\r\n");
        await socket.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, ct);
    }

    private static string CleanForChat(string value)
    {
        return value.Replace("\r", " ").Replace("\n", " ").Trim();
    }
}
