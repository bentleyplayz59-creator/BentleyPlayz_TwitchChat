namespace BentleyPlayz.TwitchChat;

internal sealed class ModConfig
{
    public bool Enabled { get; set; } = true;
    public string ChannelName { get; set; } = "";

    public bool ShowChatMessages { get; set; } = true;
    public string ChatFormat { get; set; } = "[Twitch] {user}: {message}";
    public int MessageDurationMilliseconds { get; set; } = 6000;
    public int ReconnectDelaySeconds { get; set; } = 10;
}
