using PoliticalAI.Speech;
using PoliticalAI.Retrieval;
using Xunit;

namespace PoliticalAI.Tests;
public sealed class M5Tests
{
    static SpeechRequest Request(int speech, int segment, bool final=false, int length=10) =>
        new(new string('x',length),true,null,new(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),2,speech,1,2,"Counterpropagandist",segment,final));
    [Fact] public void ThreeSegmentsAndFullFinalAreAccepted()
    {
        for(int slot=0;slot<2;slot++) for(int segment=0;segment<3;segment++) SpeechEvaluator.ValidateRequest(Request(slot,segment));
        SpeechEvaluator.ValidateRequest(Request(1,-1,true,6146));
        Assert.Throws<SpeechException>(()=>SpeechEvaluator.ValidateRequest(Request(2,0)));
        Assert.Throws<SpeechException>(()=>SpeechEvaluator.ValidateRequest(Request(1,3)));
        Assert.Throws<SpeechException>(()=>SpeechEvaluator.ValidateRequest(Request(1,-1,true,6147)));
        Assert.Equal(120,SpeechEvaluator.CriticalTimeoutSeconds);
    }
    [Fact] public void ApprovedRagDescribesCurrentCampaignAndEconomy()
    {
        string root=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../KnowledgeBase"));
        var index=new KnowledgeIndex(root,["Approved/campaign-v1.md","Approved/economy-v1.md"],true);
        var campaign=index.Search("kampanya konuşma hazırlık").Passages.First(p=>p.Document.EndsWith("campaign-v1.md"));
        Assert.Contains("40 saniye",campaign.Text); Assert.Contains("toplam iki",campaign.Text);
        Assert.DoesNotContain("altı konuşma",campaign.Text);
        var economy=index.Search("PartyCredits bağış").Passages.First(p=>p.Document.EndsWith("economy-v1.md"));
        Assert.Contains("3000",economy.Text); Assert.DoesNotContain("15000",economy.Text);
        Assert.StartsWith("chunk-",campaign.ChunkId);
    }
    [Fact] public void RevisionBothRolesAcceptShortAndFullFinalAndRejectStaleBounds()
    {
        foreach(string role in new[]{"Speaker","Counterpropagandist"})
        foreach(int city in new[]{0,1,2}) foreach(int slot in new[]{0,1})
        {
            var r=Request(slot,-1,true,7); r=r with {Identity=r.Identity! with {Role=role,City=city}};
            SpeechEvaluator.ValidateRequest(r);
            foreach(int bad in new[]{3,4}) Assert.Throws<SpeechException>(()=>SpeechEvaluator.ValidateRequest(r with {Identity=r.Identity with {City=bad}}));
        }
        var index=new KnowledgeIndex(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../../../KnowledgeBase")),["Approved/campaign-v1.md","Approved/election-v1.md"],true);
        var campaign=index.Search("kampanya şehir").Passages.First(p=>p.Document.EndsWith("campaign-v1.md"));
        Assert.Contains("Üç şehir",campaign.Text);Assert.Contains("Erzincan 75000",campaign.Text);Assert.DoesNotContain("Silivri",campaign.Text);Assert.DoesNotContain("Merkür",campaign.Text);
        var election=index.Search("şehir kazanan seçim").Passages.First(p=>p.Document.EndsWith("election-v1.md"));
        Assert.Contains("en az iki şehir",election.Text);
    }
}
