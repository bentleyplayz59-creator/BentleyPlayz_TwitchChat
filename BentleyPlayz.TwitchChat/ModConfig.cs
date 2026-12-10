namespace BentleyPlayz.TwitchChat;

internal sealed class ModConfig
{
    public bool Enabled { get; set; } = true;
    public string ChannelName { get; set; } = "";
    public string ClientId { get; set; } = "";
    public string AccessToken { get; set; } = "";
    public string RefreshToken { get; set; } = "";

    public bool ShowChatMessages { get; set; } = true;
    public bool ShowChannelPointRedemptions { get; set; } = true;
    public bool ShowFollows { get; set; } = true;

    public string ChatFormat { get; set; } = "[Twitch] {user}: {message}";
    public string RedemptionFormat { get; set; } = "[Twitch Redeem] {user} redeemed {reward}: {message}";
    public string FollowFormat { get; set; } = "[Twitch Follow] {user} followed the channel!";
    public int MessageDurationMilliseconds { get; set; } = 6000;
    public int ReconnectDelaySeconds { get; set; } = 10;
}
