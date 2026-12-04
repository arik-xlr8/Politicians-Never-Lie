using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using PoliticalAI.OpenAI;
using PoliticalAI.Speech;
using Xunit;

namespace PoliticalAI.Tests;
public sealed class OpenAiTests
{
    sealed class Transport(string payload,int status=200):HttpMessageHandler,IHttpClientFactory {
        public int Calls;public string? Body;public string? Uri;
        public HttpClient CreateClient(string name)=>new(this,false){Timeout=Timeout.InfiniteTimeSpan};
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct) {
            Calls++;Body=await req.Content!.ReadAsStringAsync(ct);Uri=req.RequestUri!.AbsoluteUri;
            Assert.Equal("Bearer",req.Headers.Authorization!.Scheme);
            return new((HttpStatusCode)status){Content=new StringContent(payload)};
        }
    }
    static object[] Input => [new{role="user",content="fixture"}];
    const string Success="""{"status":"completed","output":[{"type":"message","content":[{"type":"output_text","text":"ok"}]}],"usage":{"input_tokens":21,"input_tokens_details":{"cached_tokens":10},"output_tokens":3}}""";
    [Fact] public async Task FixedOfficialEndpointNoStorageNoReasoningUsageIsBoundedMetadata() {
        var transport=new Transport(Success);var api=new OpenAiResponses(transport,new(),()=>"fixture");
        var result=await api.Send(api.Options.SpeechModel,Input,100,default);
        Assert.Equal("https://api.openai.com/v1/responses",transport.Uri);
        var sent=JsonNode.Parse(transport.Body!)!;
        Assert.False(sent["store"]!.GetValue<bool>());Assert.Equal("none",sent["reasoning"]!["effort"]!.GetValue<string>());
        Assert.Equal("ok",result.Text);Assert.Equal(21,result.Usage.InputTokens);Assert.Equal(10,result.Usage.CachedInputTokens);
        Assert.Equal(3,result.Usage.OutputTokens);Assert.DoesNotContain("fixture",System.Text.Json.JsonSerializer.Serialize(api.Usage));
    }
    [Fact] public async Task MissingKeyCannotSendAnyRequest() {
        var t=new Transport(Success);var api=new OpenAiResponses(t,new(),()=>null);
        Assert.False(api.Configured);Assert.Equal("openai_key_missing",(await Assert.ThrowsAsync<OpenAiException>(()=>api.Send("model",Input,100,default))).Code);Assert.Equal(0,t.Calls);
    }
    [Theory][InlineData(401,"openai_authentication_failed")][InlineData(403,"openai_access_denied")]
    [InlineData(404,"openai_model_unavailable")][InlineData(429,"openai_rate_or_quota_limit")][InlineData(500,"openai_service_error")]
    public async Task NoRetryAndNoRawErrorDisclosure(int status,string code) {
        var t=new Transport("{\"error\":{\"message\":\"SECRET_SERVER_CANARY\"}}",status);var api=new OpenAiResponses(t,new(),()=>"fixture");
        var ex=await Assert.ThrowsAsync<OpenAiException>(()=>api.Send("model",Input,100,default));
        Assert.Equal(code,ex.Code);Assert.DoesNotContain("SECRET",ex.ToString());Assert.Equal(1,t.Calls);
    }
    [Theory]
    [InlineData("{\"status\":\"incomplete\",\"output\":[]}","openai_incomplete")]
    [InlineData("{\"status\":\"completed\",\"output\":[{\"type\":\"message\",\"content\":[{\"type\":\"refusal\",\"refusal\":\"test\"}]}]}","openai_refusal")]
    [InlineData("{\"status\":\"completed\"}","openai_invalid_response")]
    public async Task RefusalIncompleteAndMissingOutputCannotSucceed(string raw,string code) {
        var api=new OpenAiResponses(new Transport(raw),new(),()=>"fixture");
        Assert.Equal(code,(await Assert.ThrowsAsync<OpenAiException>(()=>api.Send("model",Input,100,default))).Code);
    }
    [Fact] public async Task StartupProbeIsCachedWithoutPaidPolling() {
        var t=new Transport(Success.Replace("\"ok\"","\"{\\\"ready\\\":true}\""));
        var api=new OpenAiResponses(t,new(),()=>"fixture");var evaluator=new SpeechEvaluator(t,openAi:api);
        await evaluator.WarmupAsync(default);await evaluator.WarmupAsync(default);await evaluator.WarmupAsync(default);
        Assert.Equal(2,t.Calls);
    }
    [Fact] public async Task OversizedResponseRejected() {
        var api=new OpenAiResponses(new Transport(new string('x',262145)),new(),()=>"fixture");
        Assert.Equal("openai_response_limit",(await Assert.ThrowsAsync<OpenAiException>(()=>api.Send("model",Input,100,default))).Code);
    }
    sealed class Throttled(bool always=false):HttpMessageHandler,IHttpClientFactory {
        public int Calls;
        public HttpClient CreateClient(string name)=>new(this,false);
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct) {
            Calls++;
            if(Calls==1||always){var r=new HttpResponseMessage(HttpStatusCode.TooManyRequests){Content=new StringContent("{\"error\":{\"code\":\"rate_limit_exceeded\"}}")};r.Headers.RetryAfter=new(TimeSpan.Zero);return Task.FromResult(r);}
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(Success)});
        }
    }
    [Fact] public async Task TemporaryRejectedRateLimitRetriesButNotSuccessfulCalls() {
        var t=new Throttled();var api=new OpenAiResponses(t,new(),()=>"fixture");
        var result=await api.Send("model",Input,100,default);
        Assert.Equal("ok",result.Text);Assert.Equal(2,t.Calls);Assert.Equal(1,api.RetryCount);Assert.Single(api.Usage);
    }
    [Fact] public async Task RateLimitRetriesAreBoundedAndOriginalCancellationStopsWait() {
        var t=new Throttled(true);var api=new OpenAiResponses(t,new(),()=>"fixture");
        Assert.Equal("openai_rate_limit_exceeded",(await Assert.ThrowsAsync<OpenAiException>(()=>api.Send("model",Input,100,default))).Code);
        Assert.Equal(3,t.Calls);
        var second=new Throttled(true);var cancelled=new OpenAiResponses(second,new(),()=>"fixture");
        using var deadline=new CancellationTokenSource(40);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>cancelled.Send("model",Input,100,deadline.Token));
        Assert.Equal(1,second.Calls);
    }

}
