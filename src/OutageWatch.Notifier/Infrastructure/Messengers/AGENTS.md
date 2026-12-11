# Messengers

`INotifier` implementations: they turn a `Notification` into a message and deliver it. The bot is one-way: it only sends.

- Subfolders group files inside this layer and are not layers: `MessageText/` says what to say (wording, line order, past vs current; no markup, escaping or sending), `Telegram/` and `WhatsApp/` say how to mark it up (own markup and escaping; no wording).
- Wording is written once, in `MessageText`; channels only mark it up.
- `Telegram` also owns the Bot API, the button, retries and error classification; when to send is Application's call.
- `viber://` is not allowed in a button: the Bot API accepts only HTTP and `tg://`.
- The Telegram `HttpClient` has standard logging removed: the token is in the URL path, and .NET hides only the query in logs.
- Token and chat id never reach logs or messages; a log line holds the notification kind and the result only.
- `Telegram:Enabled` off: nothing is sent, failure alerts included; `LogNotifier` logs the kind.

Message layout and wording: `context/message-format.md`.
