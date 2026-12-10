# BentleyPlayz Twitch Chat Integration

A SMAPI mod that displays live public Twitch chat messages in Stardew Valley's in-game chat.

## Features

- Reads public Twitch chat using an anonymous IRC connection.
- Requires only the channel's Twitch username.
- No Twitch login, OAuth token, refresh token, Client ID, or API key.
- Reconnects automatically if the chat connection drops.
- Configurable message format and in-game display duration.

This is a chat-only integration. It does not read follows, subscriptions, Channel Point redemptions, or send messages to Twitch.

## Install

1. Install SMAPI.
2. Download the installable ZIP from the GitHub Releases page.
3. Extract the ZIP into the game's Mods folder. The archive contains the `BentleyPlayz.TwitchChat` root folder.
4. Run the game once to generate `config.json`.
5. Set `ChannelName` to the Twitch channel username (without the @ symbol).
6. Launch the game and enter a save.

## Configuration

The generated config contains only these settings:

- `Enabled`: turns the integration on or off.
- `ChannelName`: the public Twitch channel to read.
- `ShowChatMessages`: displays or hides incoming messages.
- `ChatFormat`: supports `{user}` and `{message}`.
- `MessageDurationMilliseconds`: in-game message duration.
- `ReconnectDelaySeconds`: delay before reconnecting after a disconnect.

Example:

```json
{
  "Enabled": true,
  "ChannelName": "yourchannel",
  "ShowChatMessages": true,
  "ChatFormat": "[Twitch] {user}: {message}",
  "MessageDurationMilliseconds": 6000,
  "ReconnectDelaySeconds": 10
}
```

## Connection details

The mod connects to Twitch's public IRC-over-WebSocket chat endpoint as an anonymous `justinfan` viewer and joins the configured public channel. It does not authenticate as your Twitch account and cannot send messages or access account-specific events.
