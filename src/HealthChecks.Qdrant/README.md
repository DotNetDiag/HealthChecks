# Qdrant

Checks Qdrant using the .NET Qdrant client.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Qdrant
```

## Use

```csharp
builder.Services.AddHealthChecks()
    .AddQdrant(_ => new Qdrant.Client.QdrantClient("localhost"));
```

Use a client with the gRPC endpoint and authentication settings for your deployment.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Qdrant)
