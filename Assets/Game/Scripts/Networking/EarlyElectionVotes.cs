using System;
// Host-only aggregate ballots for unplayed/unfinished cities. No synthetic NPC or speech history.
public static class EarlyElectionVotes
{
    static double[] Scores(RallyPublicOverall p)=>new[]{(double)p.Communist,p.Capitalist,p.Liberal,p.Socialist,p.Democrat,p.Fascist};
    static bool Established(RallyPublicOverall p,double[] s)=>p.Established&&Array.Exists(s,x=>x>0);
    public static RallyCityVoteSnapshot Generate(MatchCityData city,RallyPublicOverall first,RallyPublicOverall second,string session)
    {
        if(!Guid.TryParseExact(session,"N",out _)||city.Voters!=MatchCityGenerator.Population(city.CityId)||city.TotalPercent!=100)throw new ArgumentException("Invalid skipped city.");
        int[] weights={city.Communism,city.Capitalism,city.Liberalism,city.Socialism,city.Democrat,city.Fascist};
        var a=Scores(first);var b=Scores(second);
        foreach(var x in a)if(double.IsNaN(x)||double.IsInfinity(x)||x<0||x>100)throw new ArgumentException("Invalid Overall.");
        foreach(var x in b)if(double.IsNaN(x)||double.IsInfinity(x)||x<0||x>100)throw new ArgumentException("Invalid Overall.");
        foreach(int w in weights)if(w<0||w>100)throw new ArgumentException("Invalid demographics.");
        bool ea=Established(first,a),eb=Established(second,b);int votes;
        if(!ea&&!eb)
        {
            uint seed=2166136261;foreach(char c in session)seed=unchecked((seed^c)*16777619);seed=unchecked((seed^(uint)city.CityId)*16777619);
            var random=new Random(unchecked((int)seed));int heads=0;
            for(int i=0;i<100;i++)heads+=random.Next(2);
            votes=(int)((long)city.Voters*heads/100);
        }
        else
        {
            // Missing/all-zero profiles use the same neutral 50/axis prior for either seat.
            double ca=0,cb=0;
            for(int i=0;i<6;i++){ca+=weights[i]*(ea?a[i]:50);cb+=weights[i]*(eb?b[i]:50);}
            votes=(int)Math.Round(city.Voters*(ca+cb==0?.5:ca/(ca+cb)),MidpointRounding.AwayFromZero);
        }
        double ba=ea?RallySpecialization.BonusPercentagePoints(a,weights):0,bb=eb?RallySpecialization.BonusPercentagePoints(b,weights):0;
        int transfer=RallySpecialization.TransferVotes(city.Voters,votes,ba,bb);
        return RallyCityVoteSnapshot.FromSkippedCity(city.CityId,city.Voters,votes+transfer,transfer);
    }
}
