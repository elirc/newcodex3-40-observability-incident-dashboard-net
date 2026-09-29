var builder = WebApplication.CreateBuilder(args);
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));
var app = builder.Build();
app.UseCors();

var incidents = new List<Incident>
{
    new("inc-1", "API", "Elevated error rate", "SEV2", IncidentStatus.Investigating),
    new("inc-2", "Billing", "Webhook delays", "SEV3", IncidentStatus.Monitoring)
};
var timeline = new List<TimelineEvent> { new("inc-1", "system", "Error budget burn exceeded threshold.", false, DateTimeOffset.UtcNow) };
var fingerprints = new HashSet<string> { "API:error_rate:SEV2" };

app.MapGet("/api/incidents", () => Results.Ok(incidents));
app.MapPost("/api/alerts", (Alert input) =>
{
    var fingerprint = $"{input.Service}:{input.Metric}:{input.Severity}";
    if (!fingerprints.Add(fingerprint)) return Results.Ok(new { deduped = true, fingerprint });
    var incident = new Incident($"inc-{incidents.Count + 1}", input.Service, input.Title, input.Severity, IncidentStatus.Investigating);
    incidents.Add(incident);
    return Results.Created($"/api/incidents/{incident.Id}", incident);
});

app.MapPost("/api/incidents/{incidentId}/timeline", (string incidentId, AddTimeline input) =>
{
    if (!incidents.Any(item => item.Id == incidentId)) return Results.NotFound();
    var entry = new TimelineEvent(incidentId, input.AuthorId, input.Message, input.Public, DateTimeOffset.UtcNow);
    timeline.Add(entry);
    return Results.Created($"/api/incidents/{incidentId}/timeline", entry);
});

app.MapPatch("/api/incidents/{incidentId}/status", (string incidentId, ChangeIncidentStatus input) =>
{
    var incident = incidents.FirstOrDefault(item => item.Id == incidentId);
    if (incident is null) return Results.NotFound();
    incident.Status = input.Status;
    return Results.Ok(incident);
});

app.MapGet("/api/incidents/{incidentId}/timeline", (string incidentId, bool publicOnly) =>
    Results.Ok(timeline.Where(item => item.IncidentId == incidentId && (!publicOnly || item.Public))));

app.Run();

class Incident(string id, string service, string title, string severity, IncidentStatus status)
{
    public string Id { get; } = id;
    public string Service { get; } = service;
    public string Title { get; } = title;
    public string Severity { get; } = severity;
    public IncidentStatus Status { get; set; } = status;
}
record TimelineEvent(string IncidentId, string AuthorId, string Message, bool Public, DateTimeOffset CreatedAt);
record Alert(string Service, string Metric, string Severity, string Title);
record AddTimeline(string AuthorId, string Message, bool Public);
record ChangeIncidentStatus(IncidentStatus Status);
enum IncidentStatus { Investigating, Identified, Monitoring, Resolved }
