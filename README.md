# 40. Observability Incident Dashboard (.NET + React)

An ASP.NET Core (`net8.0`) and React TypeScript learning app for incidents, alert deduplication, lifecycle status, and timelines with public and internal updates. It is the .NET twin of `newcodex3-40-observability-incident-dashboard`.

## What is inside

| Path | What it is |
| --- | --- |
| `server/Program.cs` | The whole minimal API in 57 lines: incidents, alert ingestion with fingerprint dedupe, timeline write and read (with a `publicOnly` filter), status changes |
| `server/ObservabilityIncident.Api.csproj` | Web SDK, `net8.0`, no package references |
| `client/` | A hardcoded incident dashboard mock; it does not call the API |
| `docs/upskill.md` | Trace, findings, cross-stack comparison, exercises |

**Worth knowing first:** alert fingerprints are never released, so once an incident is resolved the same alert can never open a new one. Severity is part of the fingerprint. Status transitions are unrestricted. Not implemented: authentication, services and alert rules, incident timestamps, and postmortems.

Inferred and not run: `dotnet run --project server` with a .NET 8 SDK.

Start with [docs/upskill.md](docs/upskill.md).
