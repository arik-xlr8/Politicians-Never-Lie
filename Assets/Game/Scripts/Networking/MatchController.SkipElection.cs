using System.Linq;
using Fusion;
public sealed partial class MatchController
{
    [Networked] public NetworkBool FirstSkipApproval {get;private set;}
    [Networked] public NetworkBool SecondSkipApproval {get;private set;}
    [Networked] public NetworkBool CampaignSkipped {get;private set;}
    private readonly int[] skipSequences=new int[2];
    private int localSkipSequence;
    public bool CanSkipCampaign=>IsUsable&&CitiesGenerated&&!CampaignSkipped&&
        (Phase==MatchPhase.CityPreparation||Phase==MatchPhase.SpeechPreparation||Phase==MatchPhase.RallySpeech||
         Phase==MatchPhase.AwaitingFinalEvaluation||Phase==MatchPhase.RoleTransition||Phase==MatchPhase.RallyComplete);
    public bool SkipApproved(PlayerRef p)=>p==PlayerOne?FirstSkipApproval:p==PlayerTwo&&SecondSkipApproval;
    public void SetLocalSkipApproval(bool approve)
    {
        if(CanSkipCampaign)RPC_SkipElection(TranscriptSession.ToString(),CurrentCityIndex,CurrentSpeechIndex,Phase,ReadyRevision,++localSkipSequence,approve);
    }
    [Rpc(RpcSources.All,RpcTargets.StateAuthority,HostMode=RpcHostMode.SourceIsHostPlayer)]
    private void RPC_SkipElection(string session,int city,int speech,MatchPhase phase,int revision,int sequence,NetworkBool approve,RpcInfo info=default)
    {
        if(!HasStateAuthority||!CanSkipCampaign||session!=TranscriptSession.ToString()||city!=CurrentCityIndex||speech!=CurrentSpeechIndex||phase!=Phase||revision!=ReadyRevision||
            (info.Source!=PlayerOne&&info.Source!=PlayerTwo)||!Runner.ActivePlayers.Contains(info.Source)||sequence<=0)return;
        int seat=info.Source==PlayerOne?0:1;if(sequence<=skipSequences[seat])return;skipSequences[seat]=sequence;
        if(seat==0)FirstSkipApproval=approve;else SecondSkipApproval=approve;
        if(FirstSkipApproval&&SecondSkipApproval&&Runner.ActivePlayers.Count()==2)SkipCampaignOnHost();
    }
    private void SkipCampaignOnHost()
    {
        if(!HasStateAuthority||!CanSkipCampaign||!FirstSkipApproval||!SecondSkipApproval)return;
        // Abort in one simulation transaction. Valid already-committed slots stay intact.
        if(CurrentSpeechIndex>=0&&CurrentSlotOutcome==RallySlotOutcome.Pending)
            SlotOutcomes.Set(CurrentCityIndex*SpeechesPerCity+CurrentSpeechIndex,(byte)RallySlotOutcome.Invalid);
        Evaluator.RetireCity();Transcripts?.Expire(TranscriptStatus.Cancelled);Transcripts=null;DiscardAudienceTurn();
        SpeechDeadline=PhaseTimer=transcriptDeliveryTimer=TickTimer.None;
        FinalEvaluationPending=SpeechEndedEarly=false;endRequested=evaluationAcknowledged=invalidTurnRequested=false;
        for(int i=0;i<MatchCityGenerator.CityCount;i++)if(!cityVoteSnapshots.ContainsKey(i))
            cityVoteSnapshots.Add(i,EarlyElectionVotes.Generate(Cities[i],FirstOverall,SecondOverall,TranscriptSession.ToString()));
        CompletedCities=MatchCityGenerator.CityCount;CurrentCityIndex=MatchCityGenerator.CityCount-1;
        CurrentSpeaker=Counterpropagandist=PlayerRef.None;CampaignSkipped=true;
        FirstSkipApproval=SecondSkipApproval=false;ResetCityReady();Phase=MatchPhase.ElectionNightPending;
    }
    private void ResetSkipApproval(){FirstSkipApproval=SecondSkipApproval=false;}
}
