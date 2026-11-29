# Google Cloud Firestore

Checks access to Firestore and can verify required collections.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Gcp.CloudFirestore
```

## Use

```csharp
builder.Services.AddHealthChecks().AddCloudFirestore(options =>
{
    options.FirestoreDatabase = Google.Cloud.Firestore.FirestoreDb.Create(
        builder.Configuration["Firestore:ProjectId"]!);
    options.RequiredCollections = ["orders"];
});
```

Configure Google Application Default Credentials with access to the database and collections.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Gcp.CloudFirestore)
