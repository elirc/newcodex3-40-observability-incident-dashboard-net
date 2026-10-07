# Observability Incident .NET Upskill Notes

The whole API is [server/Program.cs](../server/Program.cs): 57 lines of ASP.NET Core minimal APIs (`net8.0`). It mirrors the TypeScript twin (`newcodex3-40-observability-incident-dashboard`), including its most serious bug, and adds an incident check and a public filter on timelines. Nothing was built or run for this guide; framework defaults are marked **(verify)**.

## 1. Program.cs Trace

| Lines | What it does | Notes |
| --- | --- | --- |
| 1-4 | Builder, allow-any CORS | No auth, no health route |
| 6-10 | `inc-1` API SEV2 `Investigating`, `inc-2` Billing SEV3 `Monitoring` | Same seed as the TypeScript twin |
| 11 | One internal timeline note by `"system"` | |
| 12 | `fingerprints = new HashSet<string> { "API:error_rate:SEV2" }` | Pre-seeded so the first matching alert dedupes |
| 14 | `GET /api/incidents` | |
| 15-22 | `POST /api/alerts`: fingerprint `Service:Metric:Severity`; if `HashSet.Add` returns false, 200 `{deduped:true}`; else a new incident, 201 + Location | Never removed from the set |
| 24-30 | `POST .../timeline`: 404 for an unknown incident; stores `AuthorId`, `Message`, `Public`, `UtcNow` | Author comes from the body |
| 32-38 | `PATCH .../status` overwrites `Status` | Any transition; no timeline event; no `ResolvedAt` |
| 40-41 | `GET .../timeline?publicOnly=` filters `Public` when true | `bool publicOnly` is non-nullable |
| 45-57 | `Incident` class (settable `Status`), records, `IncidentStatus` enum | No timestamps on incidents |

## 2. Findings

| ID | Severity | Finding | Evidence | Fix |
| --- | --- | --- | --- | --- |
| N-F1 | High | Fingerprints never released, so a recurrence after resolve opens no incident | Line 18 adds; nothing removes | `Dictionary<string, Incident>` of **open** incidents; remove on resolve |
| N-F2 | High | Alert ingestion unauthenticated | Line 15 | Integration keys (hashed) or HMAC |
| N-F3 | Medium | Severity and exact case in the fingerprint | Line 17 | Normalised `service|metric`; escalate severity on the open incident |
| N-F4 | Medium | The public filter is opt-in on the same route that serves internal notes | Lines 40-41 | A separate `/status-updates` route that can only return public events, projected to message + time |
| N-F5 | Medium | `publicOnly` may be **required** | Non-nullable `bool` query parameter; minimal APIs treat it as required, so omitting it likely returns 400 **(verify)** | `bool? publicOnly` or separate routes |
| N-F6 | Medium | Any status transition; no `ResolvedAt`; no timeline event | Lines 32-38 | Transition table + event + timestamp |
| N-F7 | Low | `HashSet` and `List` mutated across threads | Lines 18-20, 28 | `ConcurrentDictionary`, or a lock, then a database |
| N-F8 | Low | Timeline author is whatever the body says | Line 27 | Authenticated user |

## 3. Behaviour to Expect (read, not run)

| Sequence | Expected |
| --- | --- |
| Post the seed alert | 200 `{deduped:true}` |
| Same service/metric with SEV1 | 201, a second incident |
| Resolve `inc-1`, post the seed alert again | 200 `{deduped:true}`, no incident (N-F1; the same behaviour was verified on the TypeScript twin) |
| `GET /api/incidents/inc-1/timeline` with no query | 400, missing required `publicOnly` **(verify)** |
| `...?publicOnly=true` | Only `Public == true` events |
| `...?publicOnly=false` | Everything, internal notes included |
| Status as the string `"Resolved"` | 400 unless a string enum converter is registered **(verify)** |

## 4. Cross-Stack Comparison

| Concern | .NET (this repo) | TypeScript twin |
| --- | --- | --- |
| Fingerprint and release | same key, never released | same (verified) |
| Timeline write, unknown incident | 404 | 201 (verified) |
| Timeline author | from the body | none |
| Public filter | `publicOnly` query | none (verified: internal note returned) |
| Status rules | none | none (verified) |
| Health route | none | `/health` |

## 5. Exercises

**N1. Open-incident dedupe.** Goal: replace the `HashSet` with `Dictionary<string, Incident>` keyed on `$"{service.ToLowerInvariant()}|{metric.ToLowerInvariant()}"`, escalate severity on a repeat, and remove the entry when the status becomes `Resolved`. Check: alert, resolve, alert opens two incidents in total; SEV2 then SEV1 for the same metric opens one incident, now SEV1.

**N2. Separate public route.** Goal: `GET /api/incidents/{id}/status-updates` returning `timeline.Where(e => e.Public).Select(e => new { e.Message, e.CreatedAt })`. Check: the response type has no `AuthorId` or `Public` property, so it cannot leak internal fields.

**N3. Make `publicOnly` optional.** Goal: change it to `bool? publicOnly`. Check: a request without the query returns 200 instead of 400. Then decide whether the full timeline should require authentication.

**N4. Lifecycle with timestamps.** Goal: add `CreatedAt` and `ResolvedAt` to `Incident`, a transition table with `Resolved` terminal, and a timeline event per change. Check: `Resolved -> Investigating` returns 409, and a resolved incident has `ResolvedAt` set exactly once.

**N5. Thread-safe ingestion.** Goal: protect the fingerprint check-and-create with a `lock`. Check: describe how two simultaneous identical alerts could both create incidents with N1's dictionary if there were no lock.

## 6. Production Checklist

- Persist open-incident fingerprints and raw alert events.
- Authenticate alert ingestion with HMAC or integration keys.
- Status-page publishing DTOs on a separate public route.
- On-call escalation and a postmortem workflow with action items, owners, and due dates.
- Lifecycle timestamps for time-to-acknowledge and time-to-resolve metrics.

## 7. Interview Prompts

- How do you prevent alert storms from creating hundreds of incidents, and when should dedupe *stop* applying?
- What should be public versus internal during an incident, and how do you make the boundary impossible to cross by accident?
- How do postmortems become useful follow-up work?
- Why should severity not be part of an alert fingerprint?

## Verification Notes

Refined on 2026-10-06 by reading `Program.cs` next to the TypeScript twin, whose behaviour was verified by running it. No `dotnet` commands were run. The client is a hardcoded mock, and its `tsconfig.json` extends a base file that exists only in the parent monorepo.
