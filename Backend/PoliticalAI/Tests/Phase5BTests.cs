using PoliticalAI.Speech;
using PoliticalAI.Live;
using Xunit;
namespace PoliticalAI.Tests;
public sealed class Phase5BTests {
 [Theory] [InlineData("Speaker")] [InlineData("Counterpropagandist")]
 public void FortySecondIdentityAndEntireFinal(string role){
  for(int city=0;city<3;city++)for(int speech=0;speech<2;speech++){
   var id=new EvaluationIdentity(Guid.NewGuid().ToString("N"),Guid.NewGuid().ToString("N"),city,speech,100,1,role,2,false);
   SpeechEvaluator.ValidateRequest(new("Otuzuncu saniyeden sonra son sözüm.",true,null,id));
   SpeechEvaluator.ValidateRequest(new(new string('x',6146),true,null,id with {Segment=-1,Final=true}));
   Assert.Throws<SpeechException>(()=>SpeechEvaluator.ValidateRequest(new("fazladan",true,null,id with {Segment=3})));
   Assert.Throws<SpeechException>(()=>SpeechEvaluator.ValidateRequest(new(new string('x',6147),true,null,id with {Segment=-1,Final=true})));
  }
  Assert.Equal(120,SpeechEvaluator.CriticalTimeoutSeconds);
 }
 [Fact]public void PreparationIsPublicButDoesNotAdmitAdvisor(){
  Assert.Contains("SpeechPreparation",LiveStateStore.Phases);
  Assert.False(AssistantViews.Allowed("SpeechPreparation"));
 }
}
