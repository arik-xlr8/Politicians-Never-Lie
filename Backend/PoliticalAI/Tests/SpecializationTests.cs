using Xunit;
namespace PoliticalAI.Tests;

// Compile the exact production Unity pure-math source, not a duplicated formula.
public class SpecializationTests
{
    static double Bonus(double[] x,int[]? city=null)=>RallySpecialization.BonusPercentagePoints(x,city??[100,0,0,0,0,0]);
    [Theory]
    [InlineData(1,3)] [InlineData(2,2.4)] [InlineData(3,1.8)] [InlineData(6,0)]
    public void SmoothEffectiveAxisConcentration(int axes,double expected)
    {
        double[] x=Enumerable.Range(0,6).Select(i=>i<axes?100d:0).ToArray();
        Assert.Equal(expected,Bonus(x),10);
    }
    [Fact] public void AbsoluteStrengthAndAlignmentSquared()
    {
        Assert.Equal(0,Bonus([0,0,0,0,0,0]));
        Assert.Equal(.0003,Bonus([1,0,0,0,0,0]),10);
        Assert.Equal(.0075,Bonus([5,0,0,0,0,0]),10);
        Assert.Equal(.75,Bonus([50,0,0,0,0,0]),10);
        Assert.Equal(0,Bonus([100,0,0,0,0,0],[0,100,0,0,0,0]));
        Assert.Equal(.0075,Bonus([100,0,0,0,0,0],[5,95,0,0,0,0]),10);
        Assert.Equal(1.47,Bonus([100,0,0,0,0,0],[70,30,0,0,0,0]),10);
    }
    [Theory] [InlineData(75000)] [InlineData(120000)] [InlineData(150000)]
    public void EqualSupportSpecialistTransferAndSymmetry(int population)
    {
        double specialist=Bonus([100,0,0,0,0,0]), broad=Bonus([80,80,80,80,80,80]);
        int forward=RallySpecialization.TransferVotes(population,population/2,specialist,broad);
        int reverse=RallySpecialization.TransferVotes(population,population/2,broad,specialist);
        Assert.Equal(population*3/100,forward);Assert.Equal(-forward,reverse);
        Assert.Equal(0,RallySpecialization.TransferVotes(population,population/2,specialist,specialist));
    }
    [Fact] public void RandomizedCapConservationSymmetryAndAxisPermutation()
    {
        var random=new Random(441);
        for(int i=0;i<10000;i++)
        {
            double[] a=Enumerable.Range(0,6).Select(_=>(double)random.Next(101)).ToArray();
            double[] b=Enumerable.Range(0,6).Select(_=>(double)random.Next(101)).ToArray();
            int[] city=new int[6];for(int n=0;n<100;n++)city[random.Next(6)]++;
            double x=Bonus(a,city),y=Bonus(b,city);Assert.InRange(x,0,3);Assert.InRange(y,0,3);
            Assert.Equal(x,Bonus(a.Reverse().ToArray(),city.Reverse().ToArray()),10);
            int population=new[]{75000,120000,150000}[i%3], first=random.Next(population+1);
            int delta=RallySpecialization.TransferVotes(population,first,x,y);
            Assert.InRange(delta,-population*3/100,population*3/100);Assert.InRange(first+delta,0,population);
            Assert.Equal(population,(first+delta)+(population-first-delta));
            Assert.Equal(-delta,RallySpecialization.TransferVotes(population,population-first,y,x));
        }
    }
    [Fact] public void DonorBoundsRoundingAndNoThresholdCliff()
    {
        Assert.Equal(0,RallySpecialization.TransferVotes(75000,75000,3,0));
        Assert.Equal(1,RallySpecialization.TransferVotes(75000,74999,3,0));
        Assert.Equal(-1,RallySpecialization.TransferVotes(75000,1,0,3));
        Assert.Equal(1,RallySpecialization.TransferVotes(100,50,.5,0));
        Assert.Equal(-1,RallySpecialization.TransferVotes(100,50,0,.5));
        Assert.True(Math.Abs(Bonus([70,69.999,0,0,0,0])-Bonus([70,70.001,0,0,0,0]))<.001);
    }
    [Theory] [InlineData(double.NaN)] [InlineData(double.PositiveInfinity)] [InlineData(-1)] [InlineData(101)]
    public void InvalidProfileRejected(double bad)=>Assert.Throws<ArgumentException>(()=>Bonus([bad,0,0,0,0,0]));
    [Fact] public void MalformedCityAndTransferRejected()
    {
        Assert.Throws<ArgumentException>(()=>Bonus([100,0,0,0,0,0],[99,0,0,0,0,0]));
        Assert.Throws<ArgumentException>(()=>Bonus([100,0,0,0,0,0],[101,-1,0,0,0,0]));
        Assert.Throws<ArgumentException>(()=>RallySpecialization.TransferVotes(0,0,0,0));
        Assert.Throws<ArgumentException>(()=>RallySpecialization.TransferVotes(100,50,double.NaN,0));
        Assert.Throws<ArgumentException>(()=>RallySpecialization.TransferVotes(100,50,3.001,0));
    }
}
