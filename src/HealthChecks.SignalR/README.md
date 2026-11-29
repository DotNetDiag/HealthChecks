# SignalR hub

Checks whether a client can open a connection to a SignalR hub.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.SignalR
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddSignalRHub("https://localhost:5001/chat");
```

Use a `HubConnection` factory for authentication or custom transport settings.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.SignalR)
