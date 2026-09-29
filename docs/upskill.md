# Observability Incident .NET Upskill Notes

## Core patterns

- Deduplicate alerts into incidents using stable fingerprints.
- Separate internal timeline notes from public status updates.
- Make incident status transitions explicit and auditable.
- Track postmortem action items with owners and due dates.

## Production checklist

- Persist alert fingerprints and events.
- Authenticate alert ingestion with HMAC or API keys.
- Add status page publishing DTOs.
- Add on-call escalation and postmortem workflow.

## Interview prompts

- How do you prevent alert storms from creating hundreds of incidents?
- What should be public versus internal during an incident?
- How do postmortems become useful follow-up work?
