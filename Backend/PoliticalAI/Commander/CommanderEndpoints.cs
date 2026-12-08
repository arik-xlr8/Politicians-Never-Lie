using System.Net;

namespace PoliticalAI.Commander;

public static class CommanderEndpoints
{
    public static void AddLocalCommander(this WebApplicationBuilder builder)
    {
        var options = builder.Configuration.GetSection("Commander").Get<CommanderOptions>() ?? new();
        if (!CommanderOptions.IsLoopbackUrl(options.LocalServerUrl) ||
            options.RequestTimeoutSeconds is < 1 or > 600 ||
            options.ToolTimeoutSeconds is < 1 or > 60)
            throw new InvalidOperationException("Commander requires an HTTP loopback URL, a 1-600 second request timeout and a 1-60 second tool timeout.");
        if (builder.Configuration.GetSection("Kestrel:Endpoints").GetChildren().Any())
            throw new InvalidOperationException("Configure Commander:LocalServerUrl instead of Kestrel endpoints. Phase 1 must remain on loopback.");

        // Override wildcard / LAN launch URLs. Never derive the internal MCP URL
        // from an untrusted request Host header. No proxy/session secrets are used.
        builder.WebHost.UseUrls(options.LocalServerUrl);
        builder.Services.AddSingleton(options);
        builder.Services.AddScoped<CommanderService>();
        builder.Services.AddScoped<PhonePlanService>();
        builder.Services.AddScoped<TacticalPlanService>();
        builder.Services.AddSingleton<AssistantAdmission>();
        builder.Services.AddHttpClient("CommanderMcp", c => c.Timeout = Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { UseProxy = false, AllowAutoRedirect = false });

    }

    public static void MapLocalCommander(this WebApplication app)
    {
        app.MapPhonePlans();
        app.MapTacticalPlans();
        app.Use(async (context, next) =>
        {
            if (context.Request.Path.StartsWithSegments("/mcp") || context.Request.Path.StartsWithSegments("/api/commander"))
            {
                var remote = context.Connection.RemoteIpAddress;
                bool hostIsLocal = context.Request.Host.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
                    (IPAddress.TryParse(context.Request.Host.Host.Trim('[', ']'), out var host) && IPAddress.IsLoopback(host));
                var origin = context.Request.Headers.Origin.ToString();
                bool originIsLocal = origin.Length == 0 ||
                    (Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.IsLoopback && uri.Scheme is "http" or "https");
                bool forwarded = context.Request.Headers.ContainsKey("Forwarded") ||
                    context.Request.Headers.Keys.Any(k => k.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase));
                if (remote is null || !IPAddress.IsLoopback(remote) || !hostIsLocal || !originIsLocal || forwarded)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    await context.Response.WriteAsJsonAsync(new { error = "local_only", message = "MCP and Commander are available only to local development clients." });
                    return;
                }
            }
            await next(context);
        });

        app.MapPost("/api/commander/ask", async (CommanderRequest request, CommanderService service, HttpContext context) =>
        {
            if (string.IsNullOrWhiteSpace(request.Question) || request.Question.Length > 2000)
                return Results.BadRequest(new { error = "invalid_question", message = "Question must contain 1-2000 characters." });
            try
            {
                var caller = context.Items[typeof(PoliticalAI.Live.LiveCaller)] as PoliticalAI.Live.LiveCaller
                    ?? throw new PoliticalAI.Live.LiveException(401, "unauthorized");
                var views = context.RequestServices.GetRequiredService<PoliticalAI.Live.AssistantViews>();
                using var deadline = CancellationTokenSource.CreateLinkedTokenSource(context.RequestAborted);
                deadline.CancelAfter(TimeSpan.FromSeconds(90));
                using var admitted = context.RequestServices.GetRequiredService<AssistantAdmission>().Begin(deadline);
                var store = context.RequestServices.GetRequiredService<PoliticalAI.Live.LiveStateStore>();
                if ((request.ExpectedRevision != null || request.Feedback != null) &&
                    !store.HostAuthorized(context.Request.Headers["X-PNL-Host-Key"].ToString()))
                    throw new PoliticalAI.Live.LiveException(401, "unauthorized_host_context");
                if (request.ExpectedRevision is {} expected) store.Read(caller, expected);
                string view = views.Open(caller);
                context.Items[typeof(PoliticalAI.Live.AssistantViews)] = view;
                await using var heartbeat = new Timer(_ => { try { views.Read(view, caller); } catch (PoliticalAI.Live.LiveException) { deadline.Cancel(); } }, null, 250, 250);
                try
                {
                    context.Items[typeof(AdvisorContext)] = AdvisorContext.Create(views.Read(view, caller), caller, request.Feedback);
                    var result = await service.AskAsync(request.Question, deadline.Token);
                    var snapshot = views.Read(view, caller);
                    deadline.Token.ThrowIfCancellationRequested();
                    return Results.Ok(result with { EvidenceRevision = snapshot.Revision, EvidencePhase = snapshot.Phase.Name });
                }
                catch (OperationCanceledException) when (!context.RequestAborted.IsCancellationRequested)
                { return Results.Json(new { error = "assistant_interrupted" }, statusCode: 409); }
                finally { views.Close(view); }
            }
            catch (CommanderException ex)
            {
                return Results.Json(new { error = ex.Code, message = ex.Message }, statusCode: ex.StatusCode);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                return Results.StatusCode(499);
            }
        });
    }
}
