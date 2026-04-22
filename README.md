# Kubernetes Probes + .NET

Demo project for the article **"Kubernetes Probes + .NET: Liveness, Readiness and Startup in Production"**.

> Read the full article on [adrianbailador.github.io](https://adrianbailador.github.io)

## What this project demonstrates

- Why a single `/health` endpoint is not enough for Kubernetes
- How to configure **Liveness**, **Readiness**, and **Startup** probes separately using ASP.NET Core Health Checks
- Tag-based routing to expose three independent probe endpoints
- Production Kubernetes YAML with tuned probe parameters

## Project structure

```
├── HealthChecks/
│   ├── SelfHealthCheck.cs          # Liveness: process health (memory)
│   ├── StartupHealthCheck.cs       # Startup: initialisation complete flag
│   ├── DiskSpaceHealthCheck.cs     # Liveness + Readiness: disk space
│   └── ExternalApiHealthCheck.cs   # Readiness: external HTTP dependency
├── k8s/
│   └── deployment.yaml             # Kubernetes Deployment + Service with all 3 probes
└── Program.cs                      # Health check registration and endpoint mapping
```

## Probe endpoints

| Endpoint | Probe | Tags | Action on failure |
|---|---|---|---|
| `/health/live` | Liveness | `live` | Container restart |
| `/health/ready` | Readiness | `ready` | Removed from load balancer |
| `/health/startup` | Startup | `startup` | Container killed (before liveness takes over) |

## Running locally

```bash
dotnet run
```

Then test the three endpoints:

```bash
curl http://localhost:5000/health/live
curl http://localhost:5000/health/ready
curl http://localhost:5000/health/startup
```

## Enabling SQL Server and Redis checks

The SQL Server and Redis checks are commented out in `Program.cs`. To enable them:

1. Install the packages (already in the project):
   ```bash
   dotnet add package AspNetCore.HealthChecks.SqlServer
   dotnet add package AspNetCore.HealthChecks.Redis
   ```

2. Add connection strings to `appsettings.json` or environment variables:
   ```json
   {
     "ConnectionStrings": {
       "SqlServer": "Server=...;Database=...;",
       "Redis": "localhost:6379"
     }
   }
   ```

3. Uncomment the relevant blocks in `Program.cs`.

## Kubernetes deployment

```bash
kubectl apply -f k8s/deployment.yaml
```

Update the image name in `deployment.yaml` and configure the Kubernetes secrets before deploying.

## Key parameters explained

| Parameter | Liveness | Readiness | Startup |
|---|---|---|---|
| `periodSeconds` | 15 | 10 | 5 |
| `failureThreshold` | 3 | 3 | 30 |
| `successThreshold` | 1 | 2 | 1 |
| `timeoutSeconds` | 5 | 5 | 3 |

- **Liveness `failureThreshold: 3`** — require 3 consecutive failures before restarting. Transient slowness shouldn't kill pods.
- **Readiness `successThreshold: 2`** — require 2 consecutive successes before re-adding to rotation. Prevents flapping.
- **Startup `failureThreshold: 30`** — allows up to 150 seconds (30 × 5s) for the app to initialise.

## License

MIT
