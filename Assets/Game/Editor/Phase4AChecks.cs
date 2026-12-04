using System;
using System.Linq;
using System.Reflection;
using UnityEngine;

public static class Phase4AChecks
{
    static void Require(bool ok, string why) { if (!ok) throw new Exception("Phase4A: " + why); }
    static RallyAIResult Score(params int[] axes) => new RallyAIResult(70, axes, Enumerable.Repeat(70, 5).ToArray(),
        "CONTROLLED FORMULA FIXTURE", Enumerable.Repeat("CONTROLLED", 6).ToArray(), "SIMULATED", 0, 0);
    static void Mean(RallyAudienceState state, int count, params double[] expected)
    {
        Require(state.ValidSpeechCount(0) == count, "Valid count includes invalid/silent/counter/duplicate sample");
        for (int i = 0; i < 6; i++) Require(Math.Abs(state.Overall(0, i) - expected[i]) < 1e-10, "Independent axis mean " + i);
    }
    public static void Verify()
    {
        Phase2ReadyChecks.Verify();
        var cities = MatchCityGenerator.Generate(new System.Random(77));
        var progress = new RallyPoliticalProgress();
        int[][] scores = { new[] {100,0,20,40,60,80}, new[] {0,100,40,60,80,20}, new[] {50,50,90,20,10,80} };
        var state = new RallyAudienceState(cities[0], 2, progress, 0);
        state.CompleteStage(0, 0, Score(scores[0])); Mean(state, 1, 100,0,20,40,60,80);
        Require(state.CompleteStage(0, 0, Score(scores[2])) == null, "Duplicate committed");
        state = new RallyAudienceState(cities[1], 3, progress, 1);
        state.CompleteStage(0, 0, Score(scores[1])); Mean(state, 2, 50,50,30,50,70,50);
        state = new RallyAudienceState(cities[2], 4, progress, 2);
        state.CompleteStage(0, 0, Score(scores[2])); Mean(state, 3, 50,50,50,40,50,60);
        Debug.Log("PHASE4A MEAN EXAMPLE: [100,0,20,40,60,80];[0,100,40,60,80,20];[50,50,90,20,10,80] => [50,50,50,40,50,60]; validCount=3");

        var skipped = new RallyPoliticalProgress();
        state = new RallyAudienceState(cities[0], 2, skipped, 0); state.CompleteStage(0, 0, Score(scores[0]));
        state = new RallyAudienceState(cities[1], 3, skipped, 1);
        var preview = state.PreviewTurn(); preview.ApplySegment("failed-slot",0,true,Score(scores[1]),RallyAudienceState.Position(55));
        // Discard the uncommitted preview; no mutation of shared Overall/count.
        Mean(state,1,100,0,20,40,60,80); Require(state.Recipients(0)==0,"Discard spent counter budget");
        var silent = state.CompleteStage(0,0,null); Require(silent.Earned==0,"Silent donation"); Mean(state,1,100,0,20,40,60,80);
        state = new RallyAudienceState(cities[2],4,skipped,2); state.CompleteStage(0,0,Score(scores[2])); Mean(state,2,75,25,55,30,35,80);
        var fresh = new RallyAudienceState(cities[0],9); fresh.CompleteStage(0,0,null);
        Require(!fresh.HasOverall(0)&&fresh.ValidSpeechCount(0)==0,"Empty initialized profile");
        fresh.ApplySegment("counter",1,true,Score(scores[0]),RallyAudienceState.Position(55)); Require(fresh.ValidSpeechCount(1)==0&&!fresh.HasOverall(1),"Counter initialized profile");

        var matching = cities[0]; matching.Communism=100;matching.Capitalism=matching.Liberalism=matching.Socialism=matching.Democrat=matching.Fascist=0;
        var history = new RallyPoliticalProgress(); RallyAudienceState equal=null;
        for(int seed=0;seed<10000;seed++)
        {
            var sample=new RallyAudienceState(matching,seed,history,0);
            if(Enumerable.Range(0,100).Count(n=>sample.Choice(n)==0)==50){equal=sample;break;}
        }
        Require(equal!=null,"Equal-support fixture seed");
        equal.CompleteStage(0,0,Score(100,0,0,0,0,0));equal.CompleteStage(1,1,Score(100,100,100,100,100,100));
        var stage=(double[,])typeof(RallyAudienceState).GetField("stage",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(equal);
        for(int i=0;i<100;i++){stage[0,i]=50;stage[1,i]=50;}
        var original=Enumerable.Range(0,100).Select(n=>equal.Choice(n)).ToArray();
        int money=equal.Balance(0);var locked=equal.Lock();
        Require(locked.FirstNPCs==50&&locked.SpecializationTransfer==matching.Voters*3/100&&locked.FirstVotes==matching.Voters*53/100,"Aligned specialist not modestly ahead of equal support");
        Require(original.SequenceEqual(Enumerable.Range(0,100).Select(locked.Allegiance))&&equal.Balance(0)==money,"Bonus modified NPCs or finance");
        Require(ReferenceEquals(locked,equal.Lock())&&!equal.ApplySegment("late",0,false,Score(scores[2]),null),"Double lock or late mutation");
        int frozen=locked.FirstVotes;
        var later=new RallyAudienceState(cities[1],5,history,1);later.CompleteStage(0,0,Score(0,100,100,100,100,100));later.Lock();
        Require(locked.FirstVotes==frozen&&ReferenceEquals(locked,equal.Lock()),"Later Overall recalculated old city");
        Debug.Log("PHASE4A LOCK EXAMPLE: population="+matching.Voters+" NPC50/50 => votes53/47; original NPC allegiances and money unchanged; repeat lock immutable.");

        long samples=0;
        foreach(var city in cities)
        foreach(int npcFirst in new[]{0,1,49,50,99,100})
        foreach(int direction in new[]{-1,0,1})
        {
            int originalFirst=city.Voters*npcFirst/100;
            int delta=RallySpecialization.TransferVotes(city.Voters,originalFirst,direction>0?3:0,direction<0?3:0);
            var snapshot=new RallyCityVoteSnapshot(city.CityId,city.Voters,npcFirst,Enumerable.Range(0,100).Select(i=>i<npcFirst?0:1).ToArray(),delta);
            var plan=new ElectionCountPlan(snapshot,123);var again=new ElectionCountPlan(snapshot,123);
            var previous=default(ElectionReportedVotes);
            for(int t=0;t<=1920;t++)
            {
                var v=plan.AtTick(t,0,1920);var v2=again.AtTick(t,0,1920);
                Require(v.First>=previous.First&&v.Second>=previous.Second&&v.First+v.Second==v.Counted&&v.Counted==(long)city.Voters*t/1920,"Impossible progressive count");
                Require(v.First<=snapshot.FirstVotes&&v.Second<=snapshot.SecondVotes&&v.First==v2.First,"Invented/nondeterministic ballots");
                previous=v;samples++;
            }
            Require(previous.First==snapshot.FirstVotes&&previous.Second==snapshot.SecondVotes&&previous.Counted==city.Voters,"Final mismatch");
        }
        // A transfer smaller than one NPC block must survive exactly, not round to 1pp.
        var one=new RallyCityVoteSnapshot(cities[0].CityId,cities[0].Voters,50,Enumerable.Range(0,100).Select(i=>i<50?0:1).ToArray(),1);
        Require(new ElectionCountPlan(one,2).AtTick(1920,0,1920).First==cities[0].Voters/2+1,"One ballot lost");
        Require(new RallyAudienceState(cities[0], 9).ValidSpeechCount(0)==0,"New match retained counts");
        Debug.Log("PHASE4A CHECKS PASSED: independent exact means, invalid/empty/duplicate/counter exclusion, atomic discard, aligned 3pp lock once, immutable history, NPC/finance isolation, "+samples+" monotonic count samples; all inherited Task1-9B/voice/Ready/UI checks.");
    }
    public static void Probe(){Verify();RevisionPhase1Checks.Probe();}
    public static void Deliverables(){Verify();RevisionPhase1Checks.Deliverables();}
}
