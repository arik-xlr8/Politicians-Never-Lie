using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PoliticalAI.OpenAI;

public sealed class OpenAiOptions
{
    public string SpeechModel { get; init; } = "gpt-6.1-terra";
    public string AdvisorModel { get; init; } = "gpt-6-luna";
    public static OpenAiOptions FromEnvironment() => new() {
        SpeechModel = Model("OPENAI_SPEECH_MODEL", "gpt-6.1-terra"),
        AdvisorModel = Model("OPENAI_ADVISOR_MODEL", "gpt-6-luna") };
    static string Model(string key,string fallback) {
        string value=Environment.GetEnvironmentVariable(key) ?? fallback;
        if(value.Length is <1 or >100 || value.Any(c=>!char.IsAsciiLetterOrDigit(c)&&c!='-'&&c!='.'&&c!='_'))
            throw new InvalidOperationException("Invalid OpenAI model configuration.");
        return value;
    }
}

public sealed class OpenAiException(string code,int status) : Exception(code)
{ public string Code {get;}=code; public int Status {get;}=status; }
public sealed record OpenAiUsage(string Model,int InputTokens,int CachedInputTokens,int OutputTokens,double Seconds);
public sealed record OpenAiResponse(string Text,JsonArray Output,OpenAiUsage Usage);

// Only this trusted backend reads the secret. No key in configuration, RPCs, logs or packages.
public static class OpenAiCredentials
{
    public static string? Read() {
        string? key=OperatingSystem.IsWindows()?Environment.GetEnvironmentVariable("OPENAI_API_KEY",EnvironmentVariableTarget.User):null;
        if(string.IsNullOrWhiteSpace(key))key=Environment.GetEnvironmentVariable("OPENAI_API_KEY");
        return string.IsNullOrWhiteSpace(key)?HostCredentialStore.Read():key.Trim();
    }
}

public sealed class OpenAiResponses(IHttpClientFactory clients,OpenAiOptions options,Func<string?>? readKey=null)
{
    public OpenAiOptions Options {get;}=options;
    public bool Configured => (readKey??OpenAiCredentials.Read)() is {Length:>0};
    // Bounded metadata, never prompts, response text, credentials or private game data.
    private readonly ConcurrentQueue<OpenAiUsage> usage=new();
    public OpenAiUsage[] Usage => usage.ToArray();
    private readonly string? usageLog = Environment.GetEnvironmentVariable("PNL_OPENAI_USAGE_LOG");
    private readonly object usageGate = new();
    private int retries;
    public int RetryCount => retries;
    public async Task<OpenAiResponse> Send(string model,object input,int maxOutput,CancellationToken ct,
        object? schema=null,string schemaName="result",object[]? tools=null,int attempt=0)
    {
        string key=(readKey??OpenAiCredentials.Read)()??throw new OpenAiException("openai_key_missing",503);
        var payload=new Dictionary<string,object?> {
            ["model"]=model,["input"]=input,["store"]=false,["reasoning"]=new {effort="none"},
            ["max_output_tokens"]=maxOutput };
        if(schema!=null)payload["text"]=new {format=new {type="json_schema",name=schemaName,strict=true,schema}};
        if(tools is {Length:>0}){payload["tools"]=tools;payload["parallel_tool_calls"]=false;}
        using var request=new HttpRequestMessage(HttpMethod.Post,"https://api.openai.com/v1/responses") {Content=JsonContent.Create(payload)};
        request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",key);
        using var http=clients.CreateClient("OpenAI");
        var watch=Stopwatch.StartNew();
        // Only a rejected rate-limited request may retry; no retry after a successful response or transport ambiguity.
        using var response=await http.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,ct);
        if(!response.IsSuccessStatusCode) {
            string code=(int)response.StatusCode switch {401=>"openai_authentication_failed",403=>"openai_access_denied",404=>"openai_model_unavailable",429=>"openai_rate_or_quota_limit",_=>"openai_service_error"};
            // Allowlist the provider error code only. Never log raw HTTP error bodies.
            try {var error=await response.Content.ReadFromJsonAsync<JsonObject>(ct); string? detail=error?["error"]?["code"]?.GetValue<string>();
                if(detail is "insufficient_quota" or "model_not_found" or "invalid_api_key" or "rate_limit_exceeded")code="openai_"+detail;
            } catch(JsonException) { }
            if(code=="openai_rate_limit_exceeded" && attempt<2) {
                double delay=response.Headers.RetryAfter?.Delta?.TotalSeconds ?? 5*(attempt+1);
                foreach(string kind in new[]{"requests","tokens","project-tokens"})
                    if(response.Headers.TryGetValues("x-ratelimit-remaining-"+kind,out var remaining) && remaining.FirstOrDefault()=="0" &&
                       response.Headers.TryGetValues("x-ratelimit-reset-"+kind,out var reset)) delay=Math.Max(delay,ResetSeconds(reset.First()));
                // The caller's original deadline remains active across this wait and every retry.
                if(delay<=60) {
                    Interlocked.Increment(ref retries);
                    await Task.Delay(TimeSpan.FromSeconds(Math.Max(.25,delay+.25)),ct);
                    return await Send(model,input,maxOutput,ct,schema,schemaName,tools,attempt+1);
                }
            }
            throw new OpenAiException(code,(int)response.StatusCode==429?429:502);
        }
        using var stream=await response.Content.ReadAsStreamAsync(ct);
        using var bounded=new MemoryStream(); byte[] buffer=new byte[8192]; int count;
        while((count=await stream.ReadAsync(buffer,ct))>0) {
            if(bounded.Length+count>262144)throw new OpenAiException("openai_response_limit",502);
            await bounded.WriteAsync(buffer.AsMemory(0,count),ct);
        }
        var root=JsonNode.Parse(bounded.ToArray())?.AsObject()??throw new OpenAiException("openai_invalid_response",502);
        var u=root["usage"];
        var measured=new OpenAiUsage(model,u?["input_tokens"]?.GetValue<int>()??0,u?["input_tokens_details"]?["cached_tokens"]?.GetValue<int>()??0,
            u?["output_tokens"]?.GetValue<int>()??0,watch.Elapsed.TotalSeconds);
        usage.Enqueue(measured); while(usage.Count>512)usage.TryDequeue(out _);
        if(!string.IsNullOrEmpty(usageLog)) {
            try { lock(usageGate)File.AppendAllText(usageLog,JsonSerializer.Serialize(measured)+Environment.NewLine); }
            catch(IOException) { } catch(UnauthorizedAccessException) { }
        }
        if(root["status"]?.GetValue<string>()!="completed")throw new OpenAiException("openai_incomplete",502);
        var output=root["output"] as JsonArray??throw new OpenAiException("openai_invalid_response",502);
        var text=new System.Text.StringBuilder();
        foreach(var item in output) {
            if(item?["type"]?.GetValue<string>()!="message")continue;
            foreach(var part in item?["content"]?.AsArray()??[]) {
                if(part?["type"]?.GetValue<string>()=="refusal")throw new OpenAiException("openai_refusal",422);
                if(part?["type"]?.GetValue<string>()=="output_text")text.Append(part?["text"]?.GetValue<string>());
            }
        }
        ct.ThrowIfCancellationRequested();
        return new(text.ToString(),(JsonArray)output.DeepClone(),measured);
    }
    static double ResetSeconds(string value) {
        double total=0;
        foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(value,@"([0-9]+(?:\.[0-9]+)?)(ms|s|m|h)"))
            total+=double.Parse(m.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture)*(m.Groups[2].Value switch {"ms"=>.001,"m"=>60,"h"=>3600,_=>1});
        return total;
    }
    public static void Register(WebApplicationBuilder builder) {
        builder.Services.AddSingleton(OpenAiOptions.FromEnvironment());
        builder.Services.AddSingleton<OpenAiResponses>();
        builder.Services.AddHttpClient("OpenAI",c=>c.Timeout=Timeout.InfiniteTimeSpan)
            .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler {AllowAutoRedirect=false});
    }
}
