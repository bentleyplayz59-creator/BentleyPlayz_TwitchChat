# BentleyPlayz Twitch Chat Integration

<p align="center">
  <img src="https://img.shields.io/badge/BentleyPlayz-Creator-8B5CF6?style=for-the-badge" alt="BentleyPlayz Creator" />
  <img src="https://img.shields.io/badge/Stardew%20Valley-1.6-2EA44F?style=for-the-badge" alt="Stardew Valley 1.6" />
  <img src="https://img.shields.io/badge/SMAPI-4.x-2563EB?style=for-the-badge" alt="SMAPI 4.x" />
  <img src="https://img.shields.io/github/actions/workflow/status/bentleyplayz59-creator/BentleyPlayz_TwitchChat/build.yml?branch=main&style=for-the-badge&label=build" alt="Build status" />
</p>

<p align="center">
  <a href="https://nightly.link/bentleyplayz59-creator/BentleyPlayz_TwitchChat/workflows/build/main/BentleyPlayz-TwitchChat.zip"><img src="https://img.shields.io/badge/DOWNLOAD-Latest%20Build-16A34A?style=for-the-badge&logo=githubactions" alt="Download latest successful build artifact" /></a>
  <a href="https://github.com/bentleyplayz59-creator/BentleyPlayz_TwitchChat/releases"><img src="https://img.shields.io/badge/DOWNLOAD-GitHub%20Releases-7C3AED?style=for-the-badge&logo=github" alt="Download releases" /></a>
  &nbsp; <a href="https://discord.gg/g88sJZpdq9">Discord Support</a>
</p>

A lightweight SMAPI mod that displays public Twitch chat messages inside Stardew Valley.

## Features
- Connects to public Twitch chat using anonymous IRC-over-WebSocket access.
- Displays incoming chat messages in the in-game chat.
- Reconnects automatically after a connection drop.
- Configurable message format, visibility, and display duration.
- Does not require Twitch login credentials, OAuth tokens, or API keys.

**Scope:** This build is chat-only. It does not read follows, subscriptions, Channel Point redemptions, or send messages to Twitch.

## Requirements
- Stardew Valley 1.6+
- SMAPI 4.0.0+

## Install
1. Open the [GitHub Releases page](https://github.com/bentleyplayz59-creator/BentleyPlayz_TwitchChat/releases).
2. Download `BentleyPlayz.TwitchChat.zip`.
3. Extract the ZIP into the game's `Mods` folder. Keep the `BentleyPlayz.TwitchChat/` folder at the archive root.
4. Launch Stardew Valley through SMAPI.
5. Run the game once to generate the configuration file.

## Configuration
The mod creates `config.json` in its mod folder. Available settings include:
- `Enabled`: enable or disable the integration.
- `ShowChatMessages`: show or hide incoming messages.
- `ChatFormat`: supports `{user}` and `{message}`.
- `MessageDurationMilliseconds`: in-game message duration.
- `ReconnectDelaySeconds`: delay before reconnecting.

## Connection and privacy
The mod joins its hardcoded public Twitch channel as an anonymous `justinfan` viewer. It does not authenticate as a Twitch account and cannot access account-specific events or send chat messages.

## Support
For installation help or bug reports, join the [BentleyPlayz Discord Support Server](https://discord.gg/g88sJZpdq9). Include your Stardew Valley version, SMAPI version, and SMAPI log when reporting a problem.
