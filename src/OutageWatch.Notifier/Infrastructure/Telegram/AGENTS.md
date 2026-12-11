# Telegram

`INotifier` and `IMessageFormatter` for Telegram Bot API. The bot is one-way: it only sends. `INotifier` receives a `Notification` as data and renders it itself through `IMessageFormatter`, which is internal to the channel; it returns `false` on an expected send failure.

- `sendMessage` with HTML parse mode (`<s>` for past intervals, `<b>` for the current one) plus inline buttons.
- Forward buttons are links, not bot commands: WhatsApp `wa.me/?text=` and Viber `viber://forward?text=`. Their text uses WhatsApp markup (`~strike~`, `*bold*`), produced by those channels' formatters once they exist.
- No `/schedule` command and no "Refresh" button.
- Options flag `Enabled`: when off, don't send (failure alerts included).
- Bot token from Secrets only; never in logs or messages.

Message layout and wording: `context/message-format.md`.
