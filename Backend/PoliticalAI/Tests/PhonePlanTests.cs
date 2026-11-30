using System.Text.Json;
using System.Text.Json.Nodes;
using PoliticalAI.Commander;
using Xunit;

namespace PoliticalAI.Tests;
public sealed class PhonePlanTests
{
    public const string Source="Approved/phone-v1.md#chunk-0001-ade507299f95";
    public static string Valid=>JsonSerializer.Serialize(new {summary="Düşük maliyetli seçeneği değerlendirin.",confidence=.7,actions=new[]{new{type="phone_purchase",parameters=new{option=0},reason="En düşük kamusal maliyet; bakiye bilinmiyor."}},sources=new[]{Source}});
    [Fact] public void StrictValidPlanHasOneWhitelistedAction()=>Assert.Equal(0,PhonePlanContract.Parse(Valid,[Source]).Actions.Single().Parameters.Option);
    [Theory]
    [InlineData("unknown")][InlineData("extra")][InlineData("missing")][InlineData("negative")][InlineData("large")]
    [InlineData("confidence")][InlineData("target")][InlineData("identity")][InlineData("source")][InlineData("duplicate")]
    [InlineData("fraction")][InlineData("null")][InlineData("many")][InlineData("text")]
    public void RejectsInvalidModelPlans(string problem)
    {
        var j=JsonNode.Parse(Valid)!;
        switch(problem)
        {
            case "unknown":j["actions"]![0]!["type"]="grant_votes";break;
            case "extra":j["unsupported"]=true;break;
            case "missing":j.AsObject().Remove("confidence");break;
            case "negative":j["actions"]![0]!["parameters"]!["option"]=-1;break;
            case "large":j["actions"]![0]!["parameters"]!["option"]=5;break;
            case "confidence":j["confidence"]=1.1;break;
            case "target":j["actions"]![0]!["parameters"]!["playerId"]=2;break;
            case "identity":j["sessionId"]="forged";break;
            case "source":j["sources"]![0]="invented#chunk";break;
            case "fraction":j["actions"]![0]!["parameters"]!["option"]=.5;break;
            case "null":j["actions"]=null;break;
            case "many":j["actions"]!.AsArray().Add(j["actions"]![0]!.DeepClone());break;
            case "text":j["summary"]=new string('x',241);break;
        }
        var raw=problem=="duplicate"?Valid.Replace("\"confidence\":0.7","\"confidence\":0.7,\"confidence\":0.1"):j.ToJsonString();
        Assert.ThrowsAny<JsonException>(()=>PhonePlanContract.Parse(raw,[Source]));
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory,"m3-invalid-"+problem+".json"),raw);
    }
    [Fact] public void OversizedAndProseAreNotCommands()
    {Assert.Throws<JsonException>(()=>PhonePlanContract.Parse(new string('x',6001),[Source]));Assert.ThrowsAny<JsonException>(()=>PhonePlanContract.Parse("Buy now",[Source]));}
}
