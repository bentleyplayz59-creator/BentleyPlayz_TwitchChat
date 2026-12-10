using System.Collections.Concurrent;
using System.Reflection;
using StardewModdingAPI;
using StardewValley;

namespace BentleyPlayz.TwitchChat;

public sealed class ModEntry : Mod
{
    private const string TwitchChannel = "bentleyforgothispassword";

    private readonly ConcurrentQueue<string> pendingMessages = new();
    private ModConfig config = new();
    private CancellationTokenSource? lifetime;
    private TwitchIrcClient? twitch;

    public override void Entry(IModHelper helper)
    {
        config = helper.ReadConfig<ModConfig>();
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.GameLaunched += OnGameLaunched;
        Monitor.Log($"Twitch Chat Integration loaded for #{TwitchChannel}. No Twitch login or API credentials are needed.", LogLevel.Info);
    }

    private void OnGameLaunched(object? sender, StardewModdingAPI.Events.GameLaunchedEventArgs e)
    {
        if (!config.Enabled)
        {
            Monitor.Log("Twitch chat is disabled in config.json.", LogLevel.Info);
            return;
        }

        if (!config.ShowChatMessages)
        {
            Monitor.Log("Twitch chat message display is disabled in config.json.", LogLevel.Info);
            return;
        }

        lifetime = new CancellationTokenSource();
        twitch = new TwitchIrcClient(
            config,
            TwitchChannel,
            message => pendingMessages.Enqueue(message),
            Monitor);
        _ = Task.Run(() => twitch.RunAsync(lifetime.Token));
    }

    private void OnUpdateTicked(object? sender, StardewModdingAPI.Events.UpdateTickedEventArgs e)
    {
        if (!Context.IsWorldReady)
            return;

        while (pendingMessages.TryDequeue(out string? message))
            AddInGameChatMessage(message);
    }

    private void AddInGameChatMessage(string message)
    {
        try
        {
            object? chatBox = Game1.chatBox;
            if (chatBox is null)
                return;

            MethodInfo? method = chatBox.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(m =>
                {
                    if (m.Name != "addMessage")
                        return false;
                    ParameterInfo[] p = m.GetParameters();
                    return p.Length == 2 &&
                           p[0].ParameterType == typeof(string) &&
                           p[1].ParameterType == typeof(int);
                });

            if (method is not null)
            {
                method.Invoke(chatBox, new object[] { message, Math.Clamp(config.MessageDurationMilliseconds, 1000, 30000) });
                return;
            }

            Monitor.Log("Could not find the expected Stardew chat-box addMessage method.", LogLevel.Warn);
        }
        catch (Exception ex)
        {
            Monitor.Log($"Couldn't display a Twitch chat message in game: {ex.GetBaseException().Message}", LogLevel.Warn);
        }
    }
}
