# VELUX Supplier Evaluation Tool (SEP7)

Compares aluminium suppliers on CO₂e, cost and technical requirements.
Blazor WebAssembly (client) + ASP.NET Core API + SQLite, .NET 10.

## Run

1. Open `Velux.sln` in Rider.
2. Start **Velux.Api** and **Velux.Client** (https), e.g. as one Compound configuration.
3. Open https://localhost:7002

The database `Velux.Api/velux5.db` is created from `Velux.Api/Data/csv/` on first start.
Delete the file to start over.

## Log in

Password for all users: `Velux123!`

| Email | Role |
|---|---|
| procurement@velux.example | Procurement Employee |
| sustainability@velux.example | Sustainability Employee |
| admin@velux.example | System Administrator |
| rep@hydro.example | Supplier Representative (Hydro) |
| rep@alcoa.example | Supplier Representative (Alcoa) |

## Test

```
dotnet test
```

## CSV-filer til seed

CSV-filerne i `Velux.Api/Data/csv` laves fra masterarket `Aluminium_data_foundation.xlsx` med scriptet i `tools`:

```
pip install openpyxl
python tools/export_csv.py Aluminium_data_foundation.xlsx Velux.Api/Data/csv
```

Slet derefter `velux5.db`, så databasen seedes igen ved næste start.
