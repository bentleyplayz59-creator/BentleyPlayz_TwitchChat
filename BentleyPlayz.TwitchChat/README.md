# BentleyPlayz Twitch Chat Integration

A SMAPI mod that displays Twitch activity in Stardew Valley's in-game chat.

## Features

- Live Twitch chat messages
- Channel Point custom reward redemptions, including the viewer's optional input
- New follower notifications
- Independent config switches and message templates
- Background EventSub WebSocket connection with automatic reconnect

## Install

1. Install SMAPI.
2. Download the built mod ZIP from GitHub Actions.
3. Extract the ZIP into the game's Mods folder. The archive contains the `BentleyPlayz.TwitchChat` root folder.
4. Run the game once to generate `config.json`.
5. Close the game, edit `Mods/BentleyPlayz.TwitchChat/config.json`, then launch again.

## Twitch configuration

Set these fields in the generated config:

- `ChannelName`: the broadcaster's Twitch login.
- `ClientId`: the Twitch application's client ID.
- `AccessToken`: a user access token for the broadcaster account.

Required scopes for the enabled features:

- Chat: `user:read:chat`
- Follows: `moderator:read:followers`
- Channel Point redemptions: `channel:read:redemptions`

The authenticated user must be the broadcaster for these subscriptions. The Twitch app's Client ID must match the app that issued the token.

**Keep config.json private.** It contains OAuth credentials. Never commit it, post it publicly, or include it in bug reports. This repository intentionally contains no personal credentials.

## Message templates

Supported placeholders:

- Chat: `{user}`, `{message}`
- Redemption: `{user}`, `{reward}`, `{message}`
- Follow: `{user}`

## Notes

This is an early implementation. It reads Twitch EventSub events and posts them to the local Stardew chat; it does not send messages back to Twitch. Twitch access tokens must remain valid and include the required scopes. If Twitch rejects a subscription, the SMAPI log records the failing event type and response.
