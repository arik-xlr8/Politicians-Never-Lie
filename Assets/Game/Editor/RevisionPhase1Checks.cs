using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class RevisionPhase1Checks
{
 public static void Verify()
 {
  M6AIStabilityChecks.Verify();
  if(MatchCityGenerator.CityCount!=3||MatchController.SpeechSeconds!=40||MatchController.SpeechesPerCity!=2||RallyTranscriptLedger.MaxSegments!=3||AIManager.MaxEvaluationRecords!=8)throw new Exception("Revision bounds");
  var orders=new System.Collections.Generic.HashSet<string>();
  for(int seed=0;seed<256;seed++){
   var cities=MatchCityGenerator.Generate(new System.Random(seed));
   if(!cities.Select(c=>c.CityId).OrderBy(i=>i).SequenceEqual(new[]{0,1,3})||cities.Sum(c=>c.Voters)!=345000)throw new Exception("City identity/population");
   orders.Add(string.Join(",",cities.Select(c=>c.CityId)));
  }
  if(orders.Count!=6)throw new Exception("Not all six orders covered");
  foreach(int removed in new[]{2,4}){bool failed=false;try{MatchCityGenerator.Population(removed);}catch(ArgumentOutOfRangeException){failed=true;}if(!failed)throw new Exception("Removed population active");}
  var ledger=new RallyTranscriptLedger("revision",2,1,100,1,2);ledger.Close(40000);
  if(ledger.AcceptPart(1,TranscriptRole.Speaker,3,45000,0,0,1,"extra",45000))throw new Exception("Fourth segment accepted");
  Debug.Log("REVISION PHASE 1 PASS: 3 cities / 345000 voters / all 6 permutations; 2 slots x 40s; 3 STT segments per role; 8 queued records; majority 2/3; inherited regressions.");
 }
 static string Output(){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,"-revisionOutput");if(i<0)throw new Exception("Explicit new output required");return a[i+1];}
 public static void Probe(){Verify();Build(Output(),true,true);}
 public static void Deliverables(){Verify();Build(Output()+"/Development",true,false);Build(Output()+"/Release",false,false);}
 static void Build(string path,bool dev,bool probe){
  if(!probe&&Directory.GetFiles("Assets/Game","*SmokeProbe*.cs",SearchOption.AllDirectories).Any())throw new Exception("Temporary driver present");
  if(File.Exists(path+"/PoliticiansNeverLie.exe"))throw new Exception("Existing build protected");
  var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,locationPathName=path+"/PoliticiansNeverLie.exe",options=dev?BuildOptions.Development:BuildOptions.None});
  if(result.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed");
  File.WriteAllText(path+"/BUILD_INFO.txt","Phase5C.SecretaryCall.1 / "+(dev?"Development":"Release")+"\nBase verified Revision Phase 1; OpenAI Responses; three cities; two slots per city; 5s preparation then 40s speech; 3 segments per role; 8 evaluation records; 60 FPS; AI120.\nTemporary probe: "+probe+"\n");
  File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",path+"/AUDIO_CREDITS.txt",true);
  Debug.Log("REVISION BUILD PASS "+path);
 }
}
