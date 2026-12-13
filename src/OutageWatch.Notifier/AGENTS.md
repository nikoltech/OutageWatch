# Notifier (composition root)

Console app that runs one check and exits. `Program.cs` only wires things up; logic lives in Core and adapters.

- Host: `Host.CreateApplicationBuilder`; run one check through `CheckRunner`, exit. Never call `host.RunAsync()`.
- Logging: no personal data; the log holds only exception types, failure codes, the message kind and the date string a parser rejected; never the address, house or tokens.
