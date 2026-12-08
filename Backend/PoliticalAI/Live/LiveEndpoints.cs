using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using PoliticalAI.Commander;
using PoliticalAI.Mcp;

namespace PoliticalAI.Live;

public sealed class LiveToolContext(LiveStateStore store, IHttpContextAccessor http, AssistantViews views)
{
    public SafeSnapshot Read()
    {
        var ctx = http.HttpContext ?? throw new LiveException(401, "unauthorized");
        var caller = ctx.Items[typeof(LiveCaller)] as LiveCaller ?? throw new LiveException(401, "unauthorized");
        if (ctx.Request.Headers.TryGetValue("X-PNL-Assistant-View", out var view)) return views.Read(view.ToString(), caller);
        if (!long.TryParse(ctx.Request.Headers["X-PNL-Revision"], out long revision)) throw new LiveException(409, "revision_required");
        return store.Read(caller, revision);
    }
}

public static class LiveEndpoints
{
    public static readonly string[] Tools = ["get_current_city_public", "get_public_overall_profiles", "get_match_phase", "get_public_recent_events", "get_tactical_operations_status", "search_game_knowledge"];
    static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow, MaxDepth = 12 };
    public static void AddLiveMcp(this WebApplicationBuilder builder)
    {
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton<LiveStateStore>();
        builder.Services.AddSingleton<AssistantViews>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<LiveToolContext>();
        builder.Services.AddMcpServer().WithHttpTransport(o => o.SessionMode = ModelContextProtocol.AspNetCore.HttpServerSessionMode.Stateless)
            .WithTools<GameTools>().WithTools<KnowledgeTools>()
            .WithRequestFilters(f => f.AddCallToolFilter(next => async (ctx, ct) =>
            {
                var p = ctx.Params!;
                if (!Tools.Contains(p.Name) || (p.Name == "search_game_knowledge"
                    ? p.Arguments is null || p.Arguments.Count != 1 || !p.Arguments.TryGetValue("query", out var q) || q.ValueKind != JsonValueKind.String || string.IsNullOrWhiteSpace(q.GetString()) || q.GetString()!.Length > 500
                    : p.Arguments is not null && p.Arguments.Count != 0))
                    throw new McpException("Invalid tool arguments; identity and session selectors are prohibited.");
                return await next(ctx, ct);
            }));
    }
    public static void MapLiveMcp(this WebApplication app)
    {
        app.Use(async (ctx, next) =>
        {
            bool bridge = ctx.Request.Path.StartsWithSegments("/api/live");
            bool mcp = ctx.Request.Path.StartsWithSegments("/mcp");
            bool commander = ctx.Request.Path.StartsWithSegments("/api/commander");
            bool speech = ctx.Request.Path.StartsWithSegments("/api/speech");
            if (!bridge && !mcp && !commander && !speech) { await next(ctx); return; }
            try
            {
                if (ctx.Connection.RemoteIpAddress is not {} ip || !IPAddress.IsLoopback(ip) ||
                    !(ctx.Request.Host.Host == "localhost" || IPAddress.TryParse(ctx.Request.Host.Host.Trim('[', ']'), out var h) && IPAddress.IsLoopback(h)) ||
                    ctx.Request.Headers.ContainsKey("Origin") || ctx.Request.Headers.ContainsKey("Forwarded") ||
                    ctx.Request.Headers.Keys.Any(k => k.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase))) throw new LiveException(403, "local_gateway_only");
                var store = ctx.RequestServices.GetRequiredService<LiveStateStore>();
                if (speech || bridge && ctx.Request.Path != "/api/live/query")
                {
                    if (!store.HostAuthorized(ctx.Request.Headers["X-PNL-Host-Key"].ToString())) throw new LiveException(401, "unauthorized_host");
                }
                else
                {
                    string auth = ctx.Request.Headers.Authorization.ToString();
                    var caller = store.Authorize(auth.StartsWith("Bearer ", StringComparison.Ordinal) ? auth[7..] : "");
                    store.Read(caller);
                    ctx.Items[typeof(LiveCaller)] = caller;
                }
                ctx.Response.Headers.CacheControl = "no-store";
                await next(ctx);
            }
            catch (LiveException ex) { ctx.Response.StatusCode = ex.Status; await ctx.Response.WriteAsJsonAsync(new { error = ex.Code }); }
            catch (JsonException) { ctx.Response.StatusCode = 400; await ctx.Response.WriteAsJsonAsync(new { error = "invalid_contract" }); }
        });
        // Authenticated, read-only deployment compatibility check; exposes no session or player data.
        app.MapGet("/api/live/health", (PoliticalAI.OpenAI.OpenAiResponses api) => new { service = "PoliticalAI", game = "Politicians Never Lie", provider = api.Provider, model = api.ActiveSpeechModel, advisorModel = api.ActiveAdvisorModel, configured = api.Configured, deploymentContract = "Phase5D.Unified.1" });
        app.MapPost("/api/live/provider", async (HttpContext ctx, PoliticalAI.OpenAI.OpenAiResponses api) =>
        {
            var req = await Body<ProviderConfigRequest>(ctx);
            try { api.ConfigureRuntime(req.Provider, req.ApiKey); }
            catch (PoliticalAI.OpenAI.OpenAiException ex) { throw new LiveException(ex.Status, ex.Code); }
            return Results.Ok(new { configured = api.Configured, provider = api.Provider, model = api.ActiveSpeechModel, advisorModel = api.ActiveAdvisorModel });
        });
        app.MapPost("/api/live/open", async (HttpContext ctx, LiveStateStore store) => Results.Ok(store.Open(await Body<OpenSession>(ctx))));
        app.MapPost("/api/live/publish", async (HttpContext ctx, LiveStateStore store) => { store.Publish(await Body<SafeSnapshot>(ctx)); return Results.Ok(new { accepted = true }); });
        app.MapPost("/api/live/close", async (HttpContext ctx, LiveStateStore store) => { store.Close((await Body<CloseSession>(ctx)).SessionId); return Results.Ok(new { closed = true }); });
        app.MapPost("/api/live/query", async (HttpContext ctx, LiveStateStore store, IHttpClientFactory factory, CommanderOptions options) =>
        {
            var query = await Body<ToolQuery>(ctx);
            var caller = (LiveCaller)ctx.Items[typeof(LiveCaller)]!;
            store.Read(caller, query.Revision);
            if (!Tools.Contains(query.Tool) || (query.Tool == "search_game_knowledge" ? string.IsNullOrWhiteSpace(query.Query) || query.Query.Length > 500 : !string.IsNullOrEmpty(query.Query)))
                throw new LiveException(400, "invalid_tool");
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ctx.RequestAborted);
            deadline.CancelAfter(TimeSpan.FromSeconds(3));
            using var http = factory.CreateClient("CommanderMcp");
            http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", caller.Token);
            http.DefaultRequestHeaders.Add("X-PNL-Revision", query.Revision.ToString(System.Globalization.CultureInfo.InvariantCulture));
            await using var transport = new HttpClientTransport(new() { Endpoint = new Uri(new Uri(options.LocalServerUrl), "/mcp"), TransportMode = HttpTransportMode.StreamableHttp }, http);
            try
            {
                await using var client = await McpClient.CreateAsync(transport, cancellationToken: deadline.Token);
                var result = await client.CallToolAsync(query.Tool, query.Tool == "search_game_knowledge" ? new Dictionary<string, object?> { ["query"] = query.Query } : null, cancellationToken: deadline.Token);
                store.Read(caller, query.Revision);
                if (result.IsError == true) throw new LiveException(409, "tool_rejected");
                var data = result.StructuredContent is not null ? JsonSerializer.SerializeToElement(result.StructuredContent) : JsonSerializer.Deserialize<JsonElement>(string.Join("\n", result.Content.OfType<TextContentBlock>().Select(t => t.Text)));
                return Results.Json(data);
            }
            catch (OperationCanceledException) { throw new LiveException(504, "tool_deadline"); }
            catch (McpException) { throw new LiveException(409, "tool_rejected"); }
            catch (HttpRequestException) { throw new LiveException(503, "tool_unavailable"); }
        });
        app.MapMcp("/mcp");
    }
    static async Task<T> Body<T>(HttpContext ctx)
    {
        if (ctx.Request.ContentLength is null or > 16384) throw new LiveException(413, "body_limit");
        return await JsonSerializer.DeserializeAsync<T>(ctx.Request.Body, Json, ctx.RequestAborted) ?? throw new LiveException(400, "invalid_contract");
    }
    sealed record ProviderConfigRequest(string Provider, string ApiKey);
}
