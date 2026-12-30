# ICT & FCT Hourly Monitoring

![.NET](https://img.shields.io/badge/.NET-9.0-512BD4?style=flat-square&logo=dotnet)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?style=flat-square)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Dapper-CC2927?style=flat-square&logo=microsoftsqlserver)

Real-time **ICT & FCT Test Station Hourly Monitoring** web dashboard built with ASP.NET Core 9 MVC and Dapper. Tracks hourly throughput, First Pass Yield (FPY), Final Yield, PPM, annual utilization trends, and failure root-cause remarks.

## Features
- **Live Hourly Telemetry:** Auto-refreshing ICT & FCT hourly output charts and tables filterable by RWO.
- **Yield & Quality Analytics:** Real-time FPY %, Final Yield %, PPM, and 12-month utilization trend.
- **Drill-Down Traceability:** Click any RWO to inspect 1st/2nd/3rd test history and register project models.
- **Root Cause Tracking:** Inspect true-fail units and save operator remarks directly to SQL Server.
- **Excel Export:** Multi-sheet `.xlsx` export per RWO with hourly breakdown and failure remarks.
- **Modern Adaptive UI:** Dark/Light theme toggle, live clock, KPI summary strip, and toast notifications.

## Setup
Configure `ConnectionStrings:ICTFCTConnection` via `dotnet user-secrets` or `appsettings.json`:

```bash
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:ICTFCTConnection" "Server=YOUR_SERVER;Database=ICTFCT_DB;User ID=YOUR_USER;Password=YOUR_PASS;Encrypt=True;TrustServerCertificate=True;"
dotnet run
```
