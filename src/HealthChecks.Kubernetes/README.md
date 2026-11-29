# Kubernetes API checks

Checks configured resources through the Kubernetes API.

## Install

```bash
dotnet add package DotNetDiag.HealthChecks.Kubernetes
```

## Use

Register `AddKubernetes` and configure the resources to check in its `KubernetesHealthCheckBuilder` callback. Give the application identity access to those resources.

[Source and API](https://github.com/DotNetDiag/HealthChecks/tree/master/src/HealthChecks.Kubernetes)
