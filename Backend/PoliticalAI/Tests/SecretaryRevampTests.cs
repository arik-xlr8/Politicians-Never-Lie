using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ModelContextProtocol.Client;
using PoliticalAI.Live;
using Xunit;
namespace PoliticalAI.Tests;
public sealed partial class LiveMcpTests
{
    int secretaryInferenceCalls;string secretaryModelInput="";bool delaySecretaryModel;
    sealed class SecretaryModel(LiveMcpTests owner):HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct)
        {
            Interlocked.Increment(ref owner.secretaryInferenceCalls);owner.secretaryModelInput=await req.Content!.ReadAsStringAsync(ct);
            if(owner.delaySecretaryModel)await Task.Delay(10000,ct);
            return new(HttpStatusCode.OK){Content=JsonContent.Create(new{status="completed",output=new[]{new{type="message",content=new[]{new{type="output_text",text="{\"explanation\":\"Başkanım, bu seçenek desteği artırabilir; zafer garanti değildir.\"}"}}}},usage=new{input_tokens=10,output_tokens=10}})};
        }
    }
    SecretaryContext Context(int actor=1)=>new(session,Guid.NewGuid().ToString("N"),actor,0,150000,60000,90000,1000,0,4,1200,2000,0);
    async Task SetElection()=>Assert.Equal(HttpStatusCode.OK,(await Post("publish",Snapshot(2) with {Phase=new("PhoneSpendingPending",0,0,0,1)})).StatusCode);
    async Task<HttpResponseMessage> Explain(string id,string cap,bool host=true)
    {
        using var req=new HttpRequestMessage(HttpMethod.Post,"/api/commander/secretary-explain"){Content=JsonContent.Create(new{preparationId=id})};
        req.Headers.Authorization=new("Bearer",cap);if(host)req.Headers.Add("X-PNL-Host-Key",secret);return await http.SendAsync(req);
    }
    [Fact] public async Task SecretaryActualMcpOwnResourcesThenOneBoundedInference()
    {
        await SetElection();var c=Context();Assert.Equal(HttpStatusCode.OK,(await Post("secretary-context",c)).StatusCode);
        using var scoped=Authorized(caps.One,2);scoped.DefaultRequestHeaders.Add("X-PNL-Secretary-Preparation",c.PreparationId);
        await using var transport=new HttpClientTransport(new(){Endpoint=new Uri(http.BaseAddress!,"/mcp")},scoped);
        await using var mcp=await McpClient.CreateAsync(transport);
        var evidence=Parse(await mcp.CallToolAsync(SecretaryTools.Name));Assert.Equal(1000,evidence.GetProperty("ownBalance").GetInt32());
        Assert.Equal(60000,evidence.GetProperty("ownReportedVotes").GetInt32());Assert.Equal(2000,evidence.GetProperty("cumulativeCapBasisPoints").GetInt32());
        using var result=await Explain(c.PreparationId,caps.One);Assert.Equal(HttpStatusCode.OK,result.StatusCode);
        Assert.Contains("get_election_advice_context",await result.Content.ReadAsStringAsync());Assert.Equal(1,secretaryInferenceCalls);
        Assert.Contains("ownReportedVotes",secretaryModelInput);Assert.DoesNotContain(caps.One,secretaryModelInput);Assert.DoesNotContain(secret,secretaryModelInput);
        Assert.DoesNotContain("opponentBalance",secretaryModelInput);Assert.DoesNotContain("npc",secretaryModelInput,StringComparison.OrdinalIgnoreCase);
        Assert.Equal(HttpStatusCode.Conflict,(await Explain(c.PreparationId,caps.One)).StatusCode);Assert.Equal(1,secretaryInferenceCalls);
    }
    [Fact] public async Task SecretaryForeignActorAndUnscopedToolNeverDiscloseOwnBudget()
    {
        await SetElection();var c=Context();await Post("secretary-context",c);
        using var wrong=Authorized(caps.Two,2);wrong.DefaultRequestHeaders.Add("X-PNL-Secretary-Preparation",c.PreparationId);
        await using var transport=new HttpClientTransport(new(){Endpoint=new Uri(http.BaseAddress!,"/mcp")},wrong);await using var mcp=await McpClient.CreateAsync(transport);
        Assert.True((await mcp.CallToolAsync(SecretaryTools.Name)).IsError);
        Assert.Equal(HttpStatusCode.Conflict,(await Explain(c.PreparationId,caps.Two)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await Explain(c.PreparationId,caps.One,false)).StatusCode);Assert.Equal(0,secretaryInferenceCalls);
    }
    [Fact] public async Task SecretaryRejectsStalePhaseReplayAndUnknownPrivateFields()
    {
        await SetElection();var c=Context();await Post("secretary-context",c);
        Assert.Equal(HttpStatusCode.Conflict,(await Post("secretary-context",c)).StatusCode);
        await Post("publish",Snapshot(3) with {Phase=new("PhoneSpending",0,0,15,1)});
        Assert.Equal(HttpStatusCode.Conflict,(await Explain(c.PreparationId,caps.One)).StatusCode);Assert.Equal(0,secretaryInferenceCalls);
        var json=JsonSerializer.Serialize(c,Json).TrimEnd('}')+",\"opponentBalance\":987654}";
        using var req=new HttpRequestMessage(HttpMethod.Post,"/api/live/secretary-context"){Content=new StringContent(json,Encoding.UTF8,"application/json")};req.Headers.Add("X-PNL-Host-Key",secret);
        Assert.Equal(HttpStatusCode.BadRequest,(await http.SendAsync(req)).StatusCode);
    }
    [Fact] public async Task SecretaryRejectsNonTrailingPartialIllegalAndForgedContext()
    {
        await SetElection();var c=Context();
        foreach(var bad in new[]{c with{Actor=2},c with{Actor=99},c with{SecondVotes=1},c with{FirstVotes=75000,SecondVotes=75000},c with{Balance=0},c with{MaxBasisPoints=2001},c with{SessionId=Guid.NewGuid().ToString("N")}})
            Assert.NotEqual(HttpStatusCode.OK,(await Post("secretary-context",bad)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,(await Post("secretary-context",c,hostKey:new string('x',64))).StatusCode);
        Assert.Equal(0,secretaryInferenceCalls);
    }
    [Fact] public async Task SecretaryDeadlineProducesExplicitFailureAndNoDuplicateInference()
    {
        await SetElection();var c=Context();await Post("secretary-context",c);delaySecretaryModel=true;
        var watch=System.Diagnostics.Stopwatch.StartNew();Assert.Equal(HttpStatusCode.GatewayTimeout,(await Explain(c.PreparationId,caps.One)).StatusCode);
        Assert.True(watch.Elapsed.TotalSeconds<6);Assert.Equal(1,secretaryInferenceCalls);
        Assert.Equal(HttpStatusCode.Conflict,(await Explain(c.PreparationId,caps.One)).StatusCode);Assert.Equal(1,secretaryInferenceCalls);
    }
}
