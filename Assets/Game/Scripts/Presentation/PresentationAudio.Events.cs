using UnityEngine;

public sealed partial class PresentationAudio
{
    FusionLauncher launcher; MatchController match; MatchPhase? phase;
    bool observed;readonly bool[] phone=new bool[2];int milestone,receipt=-1,reactionCode;float pollAt,reactionAt;
    public int PublicPhoneEvents { get; private set; }
    public int LocalReceiptEvents { get; private set; }
    public static bool RallyAmbience(MatchPhase p)=>p==MatchPhase.CityPreparation||p==MatchPhase.SpeechPreparation||p==MatchPhase.RallySpeech||p==MatchPhase.AwaitingFinalEvaluation||p==MatchPhase.RoleTransition;
    public static bool Speaking(MatchPhase p)=>p==MatchPhase.RallySpeech||p==MatchPhase.RunoffSpeech||p==MatchPhase.BalconySpeech||p==MatchPhase.WarehouseInteraction;
    public static int CountMilestone(int counted,int population)=>population<=0?0:Mathf.Clamp((int)((long)counted*4/population),0,4);
    public static int CrowdChoice(int boos,int cheers)=>cheers>boos?2:boos>cheers?1:0;
    void Update()
    {
        var current=launcher.ActiveMatch;
        if(current!=match){ResetSession();match=current;}
        bool usable=match!=null&&match.IsUsable;
        var p=usable?match.Phase:MatchPhase.Lobby;
        duck=Mathf.MoveTowards(duck,Speaking(p)?.45f:1,Time.unscaledDeltaTime*2);
        Loop(ambience,usable&&RallyAmbience(p)?(Speaking(p)?.10f:.24f):0,ref ambientGain);
        Loop(celebration,usable&&p==MatchPhase.BalconySpeech?.42f:0,ref celebrationGain);

        if(!usable)return;
        if(phase!=p)
        {
            if(observed) PhaseSound(p);
            phase=p;milestone=CountMilestone(match.ReportedVotes.Counted,Population());
            if(p!=MatchPhase.RallySpeech&&p!=MatchPhase.AwaitingFinalEvaluation){reactionCode=0;reaction.Stop();}
        }
        // Baseline a late observer: do not replay old phone transitions or receipts.
        if(!observed){for(int i=0;i<2;i++)phone[i]=match.PhoneInUseFor(i==0?match.PlayerOne:match.PlayerTwo);receipt=match.OwnPhoneReceiptSequence;observed=true;}
        if(Time.unscaledTime<pollAt)return;pollAt=Time.unscaledTime+.1f;
        if(p==MatchPhase.ElectionCounting)
        {
            int next=CountMilestone(match.ReportedVotes.Counted,Population());
            if(next>milestone){if(next<4)UI(6);milestone=next;} // No backlog of missed quarter-count ticks.
        }
        for(int i=0;i<2;i++)
        {
            bool use=match.PhoneInUseFor(i==0?match.PlayerOne:match.PlayerTwo);
            if(use==phone[i])continue;phone[i]=use;PublicPhoneEvents++;
            Effect(use?15:16,RallyElectionRoom.PhonePosition(i),.7f);
        }
        if(match.OwnPhoneReceiptSequence>receipt)
        {
            receipt=match.OwnPhoneReceiptSequence;
            if(p==MatchPhase.PhoneSpending&&match.OwnPhoneStateAvailable)
            {
                var status=match.OwnPhoneStatus;
                if(status==PhonePurchaseStatus.Purchased){UI(4);LocalReceiptEvents++;}
                else if(status==PhonePurchaseStatus.InsufficientFunds||status==PhonePurchaseStatus.AlreadyPurchased||status==PhonePurchaseStatus.Unavailable){UI(5);LocalReceiptEvents++;}
            }
        }
        if(p==MatchPhase.RallySpeech||p==MatchPhase.AwaitingFinalEvaluation)
        {
            int boos=0,cheers=0;
            for(int i=0;i<100;i++){int r=match.AudienceVisuals[i]&3;if(r==1)boos++;if(r==2)cheers++;}
            int chosen=CrowdChoice(boos,cheers);
            if(chosen!=reactionCode&&Time.unscaledTime>=reactionAt)
            { reactionCode=chosen;reactionAt=Time.unscaledTime+3;reaction.Stop();
                if(chosen!=0)Play(reaction,chosen==2?11:12, .45f*duck*Mathf.Max(boos,cheers)/100f,false,Vector3.zero); }
        }
        if(p==MatchPhase.Cancelled){reaction.Stop();music.Stop();}
    }
    int Population()=>match.ElectionCityIndex>=0&&match.ElectionCityIndex<MatchCityGenerator.CityCount?match.Cities[match.ElectionCityIndex].Voters:0;
    void PhaseSound(MatchPhase p)
    {
        switch(p)
        {
            case MatchPhase.StartingCountdown:case MatchPhase.CityReadyCountdown:UI(4);break;
            case MatchPhase.ElectionCounting: UI(2);break;
            case MatchPhase.PhoneSpending: UI(4);break; // Count complete + phone window, one restrained cue.
            case MatchPhase.RunoffSpeech:UI(2);break;
            case MatchPhase.RunoffEvaluation:UI(3);break;
            case MatchPhase.CityResultDisplay:
                if(match.ElectionCityIndex>=0&&match.ElectionResults[match.ElectionCityIndex].Revealed)Stinger(7);break;
            case MatchPhase.VictoryAnnouncement:Stinger(8);break;
            case MatchPhase.MatchComplete:Stinger(8);break;
        }
    }
}
