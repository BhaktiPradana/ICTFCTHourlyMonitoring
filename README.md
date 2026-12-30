<div align="center">

# ICT & FCT Hourly Monitoring

**Real-Time Test Station Telemetry, Yield Analytics & Root Cause Tracking Platform**

[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-Dapper-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](https://github.com/DapperLib/Dapper)
[![CI](https://github.com/BhaktiPradana/ICTFCTHourlyMonitoring/actions/workflows/ci.yml/badge.svg)](https://github.com/BhaktiPradana/ICTFCTHourlyMonitoring/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-10b981?style=for-the-badge)](LICENSE)

</div>

---

## Overview

**ICT & FCT Hourly Monitoring** is a dedicated real-time shop-floor telemetry web application built with **ASP.NET Core 9 MVC** and **Dapper**. It monitors In-Circuit Test (ICT) and Functional Circuit Test (FCT / Post EOL Test) stations with live hourly charts, First Pass Yield (FPY), Final Yield, PPM calculations, annual utilization trends, and serial-level root-cause analysis.

## System Architecture

```mermaid
flowchart LR
    A["ICT & FCT Test Stations"] --> B[("ICTFCT_DB<br/>SQL Server")]
    B --> C["HomeController<br/>(Dapper CTE Analytics)"]
    C --> D["Live Hourly Charts<br/>(Chart.js)"]
    C --> E["FPY / Final Yield / PPM<br/>Summary & Drill-Down"]
    C --> F["Root Cause Remarks &<br/>Model Registry"]
    C --> G["Multi-Sheet Excel Export<br/>(SheetJS)"]
```

## Key Features

| Module | Capabilities |
| :--- | :--- |
| **Live Hourly Telemetry** | Auto-refreshing ICT & FCT hourly output line charts and tables with per-RWO filtering. |
| **Yield & Quality KPIs** | Live KPI strip plus automated FPY %, Final Yield %, PPM, and 12-month utilization bar chart. |
| **Serial Traceability** | Click any RWO to inspect 1st/2nd/3rd test attempt history and register product models on the fly. |
| **Root Cause Analysis** | Drill into true-fail serial numbers and persist operator root-cause remarks directly to SQL Server. |
| **Excel Reporting** | One-click multi-sheet `.xlsx` export per RWO with hourly output, pass/fail breakdown, and remarks. |
| **Modern Adaptive UI** | Theme-aware charts with Dark/Light mode toggle, live clock, instant table search, and toast feedback. |

## Project Structure

```text
ICTFCTHourlyMonitoring/
├── Controllers/
│   └── HomeController.cs          # Tracking, RWO details, failure remarks & export APIs
├── Models/
│   └── IctFctViewModels.cs        # Strongly-typed telemetry & export DTOs
├── Views/
│   ├── Home/Index.cshtml          # Interactive telemetry dashboard
│   └── Shared/                    # Adaptive layout & error view
├── wwwroot/                       # Theme-aware CSS, JS helpers, static assets
└── Program.cs
```

## Getting Started

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- Microsoft SQL Server (`ICTFCT_DB`)

### 1. Clone & Configure Secrets

```bash
git clone https://github.com/BhaktiPradana/ICTFCTHourlyMonitoring.git
cd ICTFCTHourlyMonitoring

dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:ICTFCTConnection" "Server=YOUR_SERVER;Database=ICTFCT_DB;User ID=YOUR_USER;Password=YOUR_PASS;MultipleActiveResultSets=true;Encrypt=True;TrustServerCertificate=True;"
```

### 2. Run Locally

```bash
dotnet restore
dotnet run
```

## Security

See [SECURITY.md](SECURITY.md) for security practices and vulnerability reporting guidelines.

## License

Distributed under the **MIT License**. See [LICENSE](LICENSE) for more information.

---

<div align="center">
Developed by <strong>Bhakti Pradana</strong> &bull; Automotive Division Improvement Team
</div>
