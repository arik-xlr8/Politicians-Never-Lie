using System;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using UnityEngine;
public static class Phase5BChecks {
 static void Need(bool ok,string why){if(!ok)throw new Exception("Phase5B: "+why);}
 public static void Verify(){
  Phase5AChecks.Verify();
  Need(MatchController.PreparationSeconds==5 && MatchController.SpeechSeconds==40 && RallyTranscriptLedger.MaxSegments==3 && AIManager.MaxEvaluationRecords==8,"timing/capacity");
  Need((int)MatchPhase.MatchComplete==24 && (int)MatchPhase.SpeechPreparation==25,"serialized enum values preserved");
  Need(!MatchController.IsTransitionReadyPhase(MatchPhase.SpeechPreparation) && !MatchController.AssistantAllowed(MatchPhase.SpeechPreparation),"duplicate Ready/advisor during countdown");
  Need(FusionLauncher.PhaseLabel(MatchPhase.SpeechPreparation)=="HAZIRLAN!","countdown label");
  foreach(int end in new[]{1,14999,15000,15001,29999,30000,30001,39999,40000}){
   var ledger=new RallyTranscriptLedger("test",2,1,200,1,2);ledger.Close(end);int count=(end+14999)/15000;
   for(int i=0;i<count;i++)foreach(int player in new[]{1,2}){
    var role=player==1?TranscriptRole.Speaker:TranscriptRole.Counterpropagandist;
    int stop=Math.Min(end,(i+1)*15000);
    string text="Oyuncu "+player+" segment "+i+" son söz.";
    Need(ledger.AcceptPart(player,role,i,stop,0,0,1,text,end),"tail rejected "+end);
    Need(!ledger.AcceptPart(player,role,i,stop,0,0,1,text,end),"duplicate accepted");
   }
   Need(ledger.Seal(1,count,TranscriptStatus.Complete)&&ledger.Seal(2,count,TranscriptStatus.Complete)&&ledger.Ready,"final barrier");
   Need(ledger.SegmentsFor(1).Last().EndMs==end&&!ledger.TextFor(1).Contains("Oyuncu 2"),"end/identity");
  }
  // Exercise the production PCM slicing and mute routing, with generated audio; no device or service.
  var go=new GameObject("REMOVABLE PCM CHECK");go.SetActive(false);var mic=go.AddComponent<RallyMicrophone>();
  var flags=BindingFlags.Instance|BindingFlags.NonPublic;
  void Set(string n,object v)=>typeof(RallyMicrophone).GetField(n,flags).SetValue(mic,v);
  object Get(object o,string n)=>o.GetType().GetField(n,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).GetValue(o);
  var clip=AudioClip.Create("generated forty seconds",41*16000,1,16000,false);
  try{
   var pcm=Enumerable.Repeat(.1f,41*16000).ToArray();clip.SetData(pcm,0);
   Set("clip",clip);Set("samples",new float[pcm.Length]);Set("rate",16000);Set("channels",1);Set("captureStartMs",0);
   ((MicrophoneRoutingGate)Get(mic,"routing")).BeginWindow();
   int[] endpoints={15000,30000,40000},samples={16*16000,31*16000,40*16000};
   for(int i=0;i<3;i++){Set("lastPosition",samples[i]);typeof(RallyMicrophone).GetMethod("QueueSegment",flags).Invoke(mic,new object[]{endpoints[i]});}
   var jobs=((System.Collections.IEnumerable)Get(mic,"jobs")).Cast<object>().ToArray();Need(jobs.Length==3,"PCM third job missing");
   for(int i=0;i<3;i++){
    var wav=(byte[])Get(jobs[i],"Wav");Need((int)Get(jobs[i],"Index")==i && (int)Get(jobs[i],"EndMs")==endpoints[i],"job attribution");
    int seconds=(wav.Length-44)/32000;Need(seconds==new[]{16,17,11}[i],"context/tail PCM duration");
   }
   var words=new SttResponse{confirmed=true,language="tr",words=new[]{new SttWord{start=1.1f,end=1.5f,text="Otuzdan"},new SttWord{start=10.5f,end=10.9f,text="sonra."}}};
   Need(TranscriptAudio.SelectWords(words,29000,30000,40000)=="Otuzdan sonra.","last ten seconds lost");
   var view=new RallyEvaluationView{text=new string('x',6146),final=true,role="Speaker",status="Complete",city=2,speech=1};
   Need(string.Concat(RallySpeechHistory.Parts(view)).Contains(view.text),"full transcript history truncated");
  }finally{UnityEngine.Object.DestroyImmediate(go);if(clip!=null)UnityEngine.Object.DestroyImmediate(clip);}
  Debug.Log("PHASE5B PASS: 5s countdown, 40s/3 segments/8 records; early ends 1..40000ms; exact 16/17/11s context PCM; post-30s words/history; inherited gameplay/security/UI/audio/formulas.");
 }
 public static void Probe(){Verify();RevisionPhase1Checks.Probe();}
 public static void Deliverables(){Verify();RevisionPhase1Checks.Deliverables();}
}
