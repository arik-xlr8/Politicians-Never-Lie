using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using PoliticalAI.OpenAI;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace PoliticalAI.Tests;
// Adapts historical scripted fixture messages ONLY. Production only speaks Responses.
internal sealed class ResponseFixtures(HttpMessageHandler inner):DelegatingHandler(inner)
{
    internal static OpenAiResponses Api(IHttpClientFactory factory)=>new(factory,new(),()=>"test-only-not-a-key");
    internal static void Register(WebApplicationBuilder b) {
        b.Services.AddSingleton(new OpenAiOptions());
        b.Services.AddSingleton<OpenAiResponses>(sp=>Api(sp.GetRequiredService<IHttpClientFactory>()));
    }
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken ct) {
        var raw=JsonNode.Parse(await request.Content!.ReadAsStringAsync(ct))!.AsObject();
        var messages=new JsonArray(); var names=new Dictionary<string,string>();
        foreach(var item in raw["input"]!.AsArray()) {
            string? type=item?["type"]?.GetValue<string>();
            if(type=="function_call") {
                string name=item!["name"]!.GetValue<string>();names[item["call_id"]!.GetValue<string>()]=name;
                messages.Add(new JsonObject {["role"]="assistant",["content"]="",["tool_calls"]=new JsonArray(new JsonObject {["function"]=new JsonObject {["name"]=name,["arguments"]=JsonNode.Parse(item["arguments"]!.GetValue<string>())}})});
            } else if(type=="function_call_output")messages.Add(new JsonObject {["role"]="tool",["tool_name"]=names[item!["call_id"]!.GetValue<string>()],["content"]=item["output"]!.DeepClone()});
            else messages.Add(item!.DeepClone());
        }
        raw["messages"]=messages;
        raw["tools"]=new JsonArray((raw["tools"]?.AsArray()??[]).Select(t=>(JsonNode)new JsonObject {["type"]="function",["function"]=t!.DeepClone()}).ToArray());
        if(raw["text"]?["format"]?["schema"] is {} schema)raw["format"]=schema.DeepClone();
        request.Content=JsonContent.Create(raw);
        using var response=await base.SendAsync(request,ct);
        var old=JsonNode.Parse(await response.Content.ReadAsStringAsync(ct))!;
        var m=old["message"];
        if(m==null)return new(response.StatusCode){Content=JsonContent.Create(new {status="completed",output=new object[0]})};
        var output=new JsonArray();int i=0;
        if(m["tool_calls"] is JsonArray calls)foreach(var call in calls)output.Add(new JsonObject {
            ["type"]="function_call",["call_id"]="fixture_"+(i++),["name"]=call!["function"]!["name"]!.DeepClone(),["arguments"]=call["function"]!["arguments"]!.ToJsonString()});
        else if(m["tool_calls"]!=null)output.Add(new JsonObject {["type"]="function_call",["call_id"]="bad",["name"]="bad",["arguments"]="42"});
        if(m["content"]?.GetValue<string>() is {Length:>0} text)output.Add(new JsonObject {["type"]="message",["role"]="assistant",["content"]=new JsonArray(new JsonObject {["type"]="output_text",["text"]=text})});
        return new(response.StatusCode){Content=JsonContent.Create(new {status="completed",output,usage=new{input_tokens=1,output_tokens=1}})};
    }
}
