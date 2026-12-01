---
title: Package Catalog
permalink: /reference/package-catalog/
---

Use this chapter to choose the right package family first, then open the [package references]({{ '/reference/readmes/' | relative_url }}) for package-specific defaults and code samples.

## Naming convention

- Health check packages use the `DotNetDiag.HealthChecks.<Provider>` convention.
- UI packages use the `DotNetDiag.HealthChecks.UI.*` convention and are covered in the [UI manual]({{ '/reference/ui-manual/' | relative_url }}).
- Publisher packages use the `DotNetDiag.HealthChecks.Publisher.*` convention and are covered in [publishers and metrics]({{ '/reference/publishers-and-metrics/' | relative_url }}).

See [package retirements and migrations]({{ '/reference/package-retirements/' | relative_url }}) for past package names, their last published versions, and supported replacements.

## Core and platform checks

- [Application Status]({{ '/reference/readmes/src/HealthChecks-ApplicationStatus/' | relative_url }})
- [OpenID Connect Server]({{ '/reference/readmes/src/HealthChecks-OpenIdConnectServer/' | relative_url }})
- `DotNetDiag.HealthChecks.Kubernetes`
- `DotNetDiag.HealthChecks.Network`
- `DotNetDiag.HealthChecks.SignalR`
- `DotNetDiag.HealthChecks.System`
- `DotNetDiag.HealthChecks.Uris`
- [HashiCorp Vault]({{ '/reference/readmes/src/HealthChecks-Vault/' | relative_url }})

## AWS packages

- [Amazon S3]({{ '/reference/readmes/src/HealthChecks-Aws-S3/' | relative_url }})
- [AWS Secrets Manager]({{ '/reference/readmes/src/HealthChecks-Aws-SecretsManager/' | relative_url }})
- [AWS SNS]({{ '/reference/readmes/src/HealthChecks-Aws-Sns/' | relative_url }})
- [AWS SQS]({{ '/reference/readmes/src/HealthChecks-Aws-Sqs/' | relative_url }})
- [AWS Systems Manager]({{ '/reference/readmes/src/HealthChecks-Aws-SystemsManager/' | relative_url }})
- [Amazon DynamoDB]({{ '/reference/readmes/src/HealthChecks-DynamoDb/' | relative_url }})

## Azure packages

- [Azure Application Insights]({{ '/reference/readmes/src/HealthChecks-AzureApplicationInsights/' | relative_url }})
- [Azure Data Tables]({{ '/reference/readmes/src/HealthChecks-Azure-Data-Tables/' | relative_url }})
- [Azure IoT Hub]({{ '/reference/readmes/src/HealthChecks-Azure-IoTHub/' | relative_url }})
- [Azure Key Vault Secrets]({{ '/reference/readmes/src/HealthChecks-Azure-KeyVault-Secrets/' | relative_url }})
- [Azure Key Vault Certificates]({{ '/reference/readmes/src/HealthChecks-Azure-KeyVault-Certificates/' | relative_url }})
- [Azure Key Vault Keys]({{ '/reference/readmes/src/HealthChecks-Azure-KeyVault-Keys/' | relative_url }})
- [Azure Event Hubs]({{ '/reference/readmes/src/HealthChecks-Azure-Messaging-EventHubs/' | relative_url }})
- [Azure Blob Storage]({{ '/reference/readmes/src/HealthChecks-Azure-Storage-Blobs/' | relative_url }})
- [Azure File Shares]({{ '/reference/readmes/src/HealthChecks-Azure-Storage-Files-Shares/' | relative_url }})
- [Azure Queue Storage]({{ '/reference/readmes/src/HealthChecks-Azure-Storage-Queues/' | relative_url }})
- [Azure Digital Twin]({{ '/reference/readmes/src/HealthChecks-AzureDigitalTwin/' | relative_url }})
- [Azure Key Vault]({{ '/reference/readmes/src/HealthChecks-AzureKeyVault/' | relative_url }})
- [Azure Service Bus]({{ '/reference/readmes/src/HealthChecks-AzureServiceBus/' | relative_url }})
- `DotNetDiag.HealthChecks.AzureSearch`

## Databases, search, and messaging systems

- [ActiveMQ]({{ '/reference/readmes/src/HealthChecks-ActiveMQ/' | relative_url }})
- [ArangoDb]({{ '/reference/readmes/src/HealthChecks-ArangoDb/' | relative_url }})
- [Artemis]({{ '/reference/readmes/src/HealthChecks-Artemis/' | relative_url }})
- [ClickHouse]({{ '/reference/readmes/src/HealthChecks-ClickHouse/' | relative_url }})
- [CockroachDB]({{ '/reference/readmes/src/HealthChecks-CockroachDb/' | relative_url }})
- [Couchbase]({{ '/reference/readmes/src/HealthChecks-Couchbase/' | relative_url }})
- [Cosmos DB]({{ '/reference/readmes/src/HealthChecks-CosmosDb/' | relative_url }})
- `DotNetDiag.HealthChecks.Dapr`
- [DuckDB]({{ '/reference/readmes/src/HealthChecks-DuckDb/' | relative_url }})
- [etcd]({{ '/reference/readmes/src/HealthChecks-Etcd/' | relative_url }})
- `DotNetDiag.HealthChecks.Elasticsearch`
- `DotNetDiag.HealthChecks.KurrentDB`
- [Firebird]({{ '/reference/readmes/src/HealthChecks-Firebird/' | relative_url }})
- `DotNetDiag.HealthChecks.Gcp.CloudFirestore`
- [Google Cloud Storage]({{ '/reference/readmes/src/HealthChecks-Gcp-CloudStorage/' | relative_url }})
- [Grafana]({{ '/reference/readmes/src/HealthChecks-Grafana/' | relative_url }})
- `DotNetDiag.HealthChecks.Gremlin`
- `DotNetDiag.HealthChecks.Hangfire`
- [Hazelcast]({{ '/reference/readmes/src/HealthChecks-Hazelcast/' | relative_url }})
- [IbmMQ]({{ '/reference/readmes/src/HealthChecks-IbmMQ/' | relative_url }})
- [InfluxDB]({{ '/reference/readmes/src/HealthChecks-InfluxDB/' | relative_url }})
- `DotNetDiag.HealthChecks.Kafka`
- [Apache Pulsar]({{ '/reference/readmes/src/HealthChecks-Apache-Pulsar/' | relative_url }})
- [Memcached]({{ '/reference/readmes/src/HealthChecks-Memcached/' | relative_url }})
- `DotNetDiag.HealthChecks.Milvus` (preview)
- [MinIO]({{ '/reference/readmes/src/HealthChecks-Minio/' | relative_url }})
- [MongoDB]({{ '/reference/readmes/src/HealthChecks-MongoDb/' | relative_url }})
- [MySQL]({{ '/reference/readmes/src/HealthChecks-MySql/' | relative_url }})
- [NATS]({{ '/reference/readmes/src/HealthChecks-Nats/' | relative_url }})
- [Neo4j]({{ '/reference/readmes/src/HealthChecks-Neo4j/' | relative_url }})
- [PostgreSQL]({{ '/reference/readmes/src/HealthChecks-NpgSql/' | relative_url }})
- [OpenSearch]({{ '/reference/readmes/src/HealthChecks-OpenSearch/' | relative_url }})
- `DotNetDiag.HealthChecks.Oracle`
- `DotNetDiag.HealthChecks.Qdrant`
- [RabbitMQ]({{ '/reference/readmes/src/HealthChecks-Rabbitmq/' | relative_url }})
- [RabbitMQ v6]({{ '/reference/readmes/src/HealthChecks-Rabbitmq-v6/' | relative_url }})
- `DotNetDiag.HealthChecks.RavenDB`
- `DotNetDiag.HealthChecks.Redis`
- [Valkey]({{ '/reference/readmes/src/HealthChecks-Valkey/' | relative_url }})
- `DotNetDiag.HealthChecks.SendGrid`
- `DotNetDiag.HealthChecks.Solr`
- `DotNetDiag.HealthChecks.Sqlite`
- `DotNetDiag.HealthChecks.SqlServer`
- [SurrealDB]({{ '/reference/readmes/src/HealthChecks-SurrealDb/' | relative_url }})
- [ZooKeeper]({{ '/reference/readmes/src/HealthChecks-ZooKeeper/' | relative_url }})

## How to use this catalog effectively

- Start with this chapter when you are selecting a provider package.
- Open the [package references]({{ '/reference/readmes/' | relative_url }}) when you need overload-specific behavior such as credentials, region selection, or connection pooling.
- Use the [getting started]({{ '/reference/getting-started/' | relative_url }}) chapter for common registration patterns that apply across packages.
- Use the [UI manual]({{ '/reference/ui-manual/' | relative_url }}) and [publishers and metrics]({{ '/reference/publishers-and-metrics/' | relative_url }}) chapters for dashboard and observability components.
