using System.Text.Json.Nodes;
namespace PoliticalAI.OpenAI;

// Translate the existing planner/evidence representation into Responses input items.
// Call IDs are preserved; synthesis evidence uses distinct local IDs and has NO tools.
internal static class ResponseMessages
{
    public static JsonArray Convert(IEnumerable<JsonObject> messages) {
        var input=new JsonArray(); var calls=new Queue<string>(); int index=0;
        foreach(var m in messages) {
            string role=m["role"]!.GetValue<string>();
            string text=m["content"]?.GetValue<string>()??"";
            if(role=="tool") {
                if(calls.Count==0)throw new System.Text.Json.JsonException("Unpaired tool evidence.");
                input.Add(new JsonObject {["type"]="function_call_output",["call_id"]=calls.Dequeue(),["output"]=text});
            } else {
                if(text.Length>0)input.Add(new JsonObject {["role"]=role,["content"]=text});
                if(m["tool_calls"] is JsonArray batch)foreach(var c in batch) {
                    string id=c?["id"]?.GetValue<string>()??"evidence_"+(index++);
                    calls.Enqueue(id);
                    input.Add(new JsonObject {["type"]="function_call",["call_id"]=id,["name"]=c!["function"]!["name"]!.GetValue<string>(),
                        ["arguments"]=c["function"]!["arguments"]!.ToJsonString()});
                }
            }
        }
        if(calls.Count>0)throw new System.Text.Json.JsonException("Missing tool evidence.");
        return input;
    }
}
