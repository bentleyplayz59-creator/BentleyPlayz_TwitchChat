using System.Net.Http.Headers;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using StardewModdingAPI;

namespace BentleyPlayz.TwitchChat;

internal sealed class TwitchEventSubClient
{
    private const string EventSubUrl = "wss://eventsub.wss.twitch.tv/ws";
    private const string HelixBase = "https://api.twitch.tv/helix/";
    private readonly ModConfig config;
    private readonly Action<string> publish;
    private readonly IMonitor monitor;
    private readonly HttpClient http = new();
    private string broadcasterId = "";

    public TwitchEventSubClient(ModConfig config, Action<string> publish, IMonitor monitor)
    {
        this.config = config;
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
                if (string.IsNullOrWhiteSpace(broadcasterId))
                    broadcasterId = await ResolveBroadcasterIdAsync(cancellationToken);

                using var socket = new ClientWebSocket();
                socket.Options.KeepAliveInterval = TimeSpan.FromSeconds(30);
                monitor.Log($"Connecting to Twitch EventSub for channel '{config.ChannelName}'...", LogLevel.Info);
                await socket.ConnectAsync(new Uri(EventSubUrl), cancellationToken);
                await ReceiveLoopAsync(socket, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                monitor.Log($"Twitch connection error: {ex.GetBaseException().Message}", LogLevel.Warn);
            }

            if (!cancellationToken.IsCancellationRequested)
            {
                monitor.Log($"Twitch connection ended. Reconnecting in {delay} seconds.", LogLevel.Info);
                try { await Task.Delay(TimeSpan.FromSeconds(delay), cancellationToken); }
                catch (OperationCanceledException) { break; }
            }
        }
    }

    private async Task<string> ResolveBroadcasterIdAsync(CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{HelixBase}users?login={Uri.EscapeDataString(config.ChannelName.Trim().TrimStart('@'))}");
        AddAuthHeaders(request);
        using HttpResponseMessage response = await http.SendAsync(request, ct);
        string body = await response.Content.ReadAsStringAsync(ct);
        response.EnsureSuccessStatusCode();

        using JsonDocument doc = JsonDocument.Parse(body);
        JsonElement data = doc.RootElement.GetProperty("data");
        if (data.GetArrayLength() == 0)
            throw new InvalidOperationException($"Twitch channel '{config.ChannelName}' was not found.");
        return data[0].GetProperty("id").GetString()!;
    }

    private async Task ReceiveLoopAsync(ClientWebSocket socket, CancellationToken ct)
    {
        byte[] buffer = new byte[16 * 1024];
        while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
        {
            using var stream = new MemoryStream();
            WebSocketReceiveResult result;
            do
            {
                result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), ct);
                if (result.MessageType == WebSocketMessageType.Close)
                    return;
                stream.Write(buffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            if (result.MessageType != WebSocketMessageType.Text)
                continue;

            using JsonDocument doc = JsonDocument.Parse(stream.ToArray());
            JsonElement root = doc.RootElement;
            JsonElement metadata = root.GetProperty("metadata");
            string messageType = metadata.GetProperty("message_type").GetString() ?? "";

            if (messageType == "session_welcome")
            {
                string sessionId = root.GetProperty("payload").GetProperty("session").GetProperty("id").GetString()!;
                await CreateSubscriptionsAsync(sessionId, ct);
                monitor.Log("Connected to Twitch EventSub.", LogLevel.Info);
            }
            else if (messageType == "notification")
            {
                HandleNotification(metadata, root.GetProperty("payload"));
            }
            else if (messageType == "session_reconnect")
            {
                monitor.Log("Twitch requested a WebSocket reconnect; reconnecting cleanly.", LogLevel.Info);
                return;
            }
            else if (messageType == "revocation")
            {
                monitor.Log("A Twitch EventSub subscription was revoked. Check token scopes and channel permissions.", LogLevel.Warn);
            }
        }
    }

    private async Task CreateSubscriptionsAsync(string sessionId, CancellationToken ct)
    {
        if (config.ShowChatMessages)
            await CreateSubscriptionAsync("channel.chat.message", "1",
                new { broadcaster_user_id = broadcasterId, user_id = broadcasterId }, sessionId, ct);

        if (config.ShowFollows)
            await CreateSubscriptionAsync("channel.follow", "2",
                new { broadcaster_user_id = broadcasterId, moderator_user_id = broadcasterId }, sessionId, ct);

        if (config.ShowChannelPointRedemptions)
        {
            await CreateSubscriptionAsync("channel.channel_points_custom_reward_redemption.add", "1",
                new { broadcaster_user_id = broadcasterId }, sessionId, ct);
            await CreateSubscriptionAsync("channel.channel_points_automatic_reward_redemption.add", "1",
                new { broadcaster_user_id = broadcasterId }, sessionId, ct);
        }
    }

    private async Task CreateSubscriptionAsync(string type, string version, object condition, string sessionId, CancellationToken ct)
    {
        var payload = new
        {
            type,
            version,
            condition,
            transport = new { method = "websocket", session_id = sessionId }
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{HelixBase}eventsub/subscriptions");
        AddAuthHeaders(request);
        request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

        using HttpResponseMessage response = await http.SendAsync(request, ct);
        string body = await response.Content.ReadAsStringAsync(ct);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException($"Twitch rejected the '{type}' subscription ({(int)response.StatusCode}): {body}");

        monitor.Log($"Subscribed to {type}.", LogLevel.Trace);
    }

    private void HandleNotification(JsonElement metadata, JsonElement payload)
    {
        string type = metadata.GetProperty("subscription_type").GetString() ?? "";
        if (!payload.TryGetProperty("event", out JsonElement ev))
            return;

        switch (type)
        {
            case "channel.chat.message" when config.ShowChatMessages:
            {
                string user = GetString(ev, "chatter_user_name", "someone");
                string text = ev.TryGetProperty("message", out JsonElement msg) ? GetString(msg, "text", "") : "";
                if (!string.IsNullOrWhiteSpace(text))
                    PublishFormatted(config.ChatFormat, ("user", user), ("message", text));
                break;
            }
            case "channel.follow" when config.ShowFollows:
            {
                string user = GetString(ev, "user_name", "someone");
                PublishFormatted(config.FollowFormat, ("user", user));
                break;
            }
            case "channel.channel_points_custom_reward_redemption.add"
                when config.ShowChannelPointRedemptions:
            case "channel.channel_points_automatic_reward_redemption.add"
                when config.ShowChannelPointRedemptions:
            {
                string user = GetString(ev, "user_name", "someone");
                string reward = ev.TryGetProperty("reward", out JsonElement rewardData)
                    ? GetString(rewardData, "title", "a reward")
                    : "a reward";
                string message = GetString(ev, "user_input", "");
                PublishFormatted(config.RedemptionFormat, ("user", user), ("reward", reward), ("message", message));
                break;
            }
        }
    }

    private void PublishFormatted(string format, params (string Key, string Value)[] values)
    {
        string result = format;
        foreach ((string key, string value) in values)
            result = result.Replace("{" + key + "}", CleanForChat(value), StringComparison.OrdinalIgnoreCase);
        publish(result);
    }

    private static string GetString(JsonElement element, string name, string fallback)
    {
        return element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? fallback
            : fallback;
    }

    private static string CleanForChat(string value)
    {
        return value.Replace("\r", " ").Replace("\n", " ").Trim();
    }

    private void AddAuthHeaders(HttpRequestMessage request)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", config.AccessToken.Trim().Replace("oauth:", "", StringComparison.OrdinalIgnoreCase));
        request.Headers.Add("Client-Id", config.ClientId.Trim());
    }
}
