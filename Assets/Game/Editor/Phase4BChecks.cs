using System;
using System.Linq;
using System.IO;
using UnityEngine;
public static class Phase4BChecks
{
 static void Need(bool ok,string why){if(!ok)throw new Exception("Phase4B: "+why);}
 public static void Verify()
 {
  Phase4AChecks.Verify();
  var gate=new MicrophoneRoutingGate();Need(!gate.Muted,"Fresh default");
  gate.BeginWindow();Need(gate.SetMuted(true,5)&&!gate.SetMuted(true,6),"Idempotence");gate.SetMuted(false,10);gate.SetMuted(true,15);
  var a=Enumerable.Repeat(.5f,40).ToArray();Need(gate.Mask(a,2,0,20)==10,"Stereo allowed frames");
  for(int i=0;i<20;i++)Need(a[i*2]==(i<5||i>=10&&i<15?.5f:0)&&a[i*2+1]==a[i*2],"Muted stereo leak");
  gate.BeginWindow();a=Enumerable.Repeat(.5f,40).ToArray();Need(gate.Muted&&gate.Mask(a,2,0,20)==0&&a.All(x=>x==0),"Role/city reset lost mute");
  gate.SetMuted(false,7);a=Enumerable.Repeat(.5f,40).ToArray();Need(gate.Mask(a,2,0,20)==13,"Resume only new samples");
  gate.ResetSession();Need(!gate.Muted,"New session retained mute");
  var rng=new System.Random(414);long checkedFrames=0;
  for(int trial=0;trial<1000;trial++){
   gate.ResetSession();gate.BeginWindow();bool off=false;var allowed=new bool[2000];
   for(int i=0;i<2000;i++){if(rng.Next(30)==0){off=!off;gate.SetMuted(off,i);}allowed[i]=!off;}
   a=Enumerable.Repeat(.25f,2000).ToArray();int from=rng.Next(200),to=rng.Next(1000,2001);
   Need(gate.Mask(a,1,from,to)==allowed.Skip(from).Take(to-from).Count(v=>v),"Interval count");
   for(int i=from;i<to;i++){Need(a[i]==(allowed[i]?.25f:0),"Boundary audio leak");checkedFrames++;}
  }
  foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1366,768)}){
   var b=FusionLauncher.HudMicrophoneButton;float s=FusionLauncher.HudScale(size.x,size.y);
   Need(FusionLauncher.HudFooter.Contains(b.min)&&FusionLauncher.HudFooter.Contains(b.max)&&b.width*s>=44&&b.height*s>=34,"Compact click target/scaling");
   foreach(var r in new[]{FusionLauncher.HudTimerCard,FusionLauncher.HudRoleCard,FusionLauncher.HudCityCard,FusionLauncher.HudCreditsCard,FusionLauncher.HudAssistantButton,FusionLauncher.HudCityProfile,FusionLauncher.HudOverall,FusionLauncher.HudContent})Need(!r.Overlaps(b),"HUD overlap");
  }
  string m=File.ReadAllText("Assets/Game/Scripts/Speech/RallyMicrophone.cs");
  var body=m.Substring(m.IndexOf("public void SetMuted("),m.IndexOf("public void ResetMuteForSession")-m.IndexOf("public void SetMuted("));
  Need(!body.Contains("Microphone.Start(")&&!body.Contains("Microphone.End(")&&!body.Contains("EndLocalSpeech")&&!body.Contains("AudioListener"),"Mute changed hardware/timer/listener");
  Debug.Log("PHASE4B CHECKS PASS: "+checkedFrames+" sample-frame mask checks; stereo/boundaries/overlap/idempotence/role/city/session; HUD 1080/768 no overlaps; unchanged Phase4A + Task1-9B regressions.");
 }
 public static void Probe(){Verify();RevisionPhase1Checks.Probe();}
 public static void Deliverables(){Verify();RevisionPhase1Checks.Deliverables();}
}
