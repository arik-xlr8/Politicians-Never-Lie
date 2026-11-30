using PoliticalAI.Speech;
using PoliticalAI.Retrieval;
using Xunit;

namespace PoliticalAI.Tests;
public sealed class M5Tests
{
    static SpeechRequest Request(int speech, int segment, bool final=false, int length=10) =>
        new(new string('x',length),true,null,new(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),4,speech,1,2,"Counterpropagandist",segment,final));
    [Fact] public void SixSegmentsAndFullFinalAreAccepted()
    {
        for(int slot=0;slot<2;slot++) for(int segment=0;segment<6;segment++) SpeechEvaluator.ValidateRequest(Request(slot,segment));
        SpeechEvaluator.ValidateRequest(Request(1,-1,true,12293));
        Assert.Throws<SpeechException>(()=>SpeechEvaluator.ValidateRequest(Request(2,0)));
        Assert.Throws<SpeechException>(()=>SpeechEvaluator.ValidateRequest(Request(1,6)));
        Assert.Throws<SpeechException>(()=>SpeechEvaluator.ValidateRequest(Request(1,-1,true,12294)));
        Assert.Equal(120,SpeechEvaluator.CriticalTimeoutSeconds);
    }
    [Fact] public void ApprovedRagDescribesCurrentCampaignAndEconomy()
    {
        string root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../KnowledgeBase"));
        var index=new KnowledgeIndex(root,["Approved/campaign-v1.md","Approved/economy-v1.md"],true);
        var campaign=index.Search("kampanya konuşma hazırlık").Passages.First(p=>p.Document.EndsWith("campaign-v1.md"));
        Assert.Contains("90 saniye",campaign.Text); Assert.Contains("toplam iki",campaign.Text);
        Assert.DoesNotContain("altı konuşma",campaign.Text);
        var economy=index.Search("PartyCredits bağış").Passages.First(p=>p.Document.EndsWith("economy-v1.md"));
        Assert.Contains("5000",economy.Text); Assert.DoesNotContain("15000",economy.Text);
        Assert.StartsWith("chunk-",campaign.ChunkId);
    }
}
