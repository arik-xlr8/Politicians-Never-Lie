using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Fusion;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

public static class ActionPlanChecks
{
    public static string Sample()=>"{\"proposalId\":\"11111111111111111111111111111111\",\"sessionId\":\"22222222222222222222222222222222\",\"actor\":1,\"revision\":1,\"city\":0,\"phase\":\"PhoneSpending\",\"expiresAt\":\"2026-12-01T12:00:00Z\",\"draft\":{\"summary\":\"Ucuz seçenek\",\"confidence\":0.7,\"actions\":[{\"type\":\"phone_purchase\",\"parameters\":{\"option\":0},\"reason\":\"Bakiye bilinmiyor\"}],\"sources\":[\"Approved/phone-v1.md#chunk-0001-ade507299f95\"]}}";
    public static void Verify()
    {
        AssistantChecks.Verify();
        var valid=PhoneActionPlan.Parse(Sample());if(valid.draft.actions[0].parameters.option!=0)throw new Exception("Valid plan rejected");
        foreach(string path in new[]{"draft.actions[0].type","draft.actions[0].parameters.option","draft.confidence","actor","extra","draft.summary"})
        {
            var j=JObject.Parse(Sample());
            if(path=="extra")j[path]="forged";
            else j.SelectToken(path).Replace(path.EndsWith("type")?(JToken)"change_votes":path.EndsWith("summary")?(JToken)new string('x',241):(JToken)(-1));
            bool rejected=false;try{PhoneActionPlan.Parse(j.ToString());}catch(Exception){rejected=true;}
            if(!rejected)throw new Exception("Invalid plan accepted: "+path);
        }
        foreach(string method in new[]{"RPC_RequestPhonePlan","RPC_DecideActionPlan"})
        {
            var m=typeof(MatchController).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic);var a=m.GetCustomAttribute<RpcAttribute>();
            if(a.Targets!=RpcTargets.StateAuthority||a.HostMode!=RpcHostMode.SourceIsHostPlayer||m.GetParameters().Any(p=>p.ParameterType==typeof(PlayerRef)))throw new Exception("Identity selector");
        }
        var receipt=typeof(MatchController).GetMethod("RPC_ActionPlanDecision",BindingFlags.Instance|BindingFlags.NonPublic);
        if(receipt.GetParameters()[0].GetCustomAttribute<RpcTargetAttribute>()==null)throw new Exception("Private decision broadcast");
        string bridge=File.ReadAllText("Assets/Game/Scripts/Networking/LiveMcpBridge.ActionPlans.cs");
        foreach(string secret in new[]{"phoneLedger","politicalProgress","cityVoteSnapshots","Balances","OwnPartyCredits"})if(bridge.Contains(secret))throw new Exception("Model boundary secret "+secret);
        Debug.Log("M3 UNITY PASS: strict typed proposals; source-authenticated targeted RPCs; isolated model boundary; inherited M1/M2/VoiceFix and Task1–9B checks.");
    }
    static string Output(){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-m3Output");if(i<0)throw new Exception("New output required");return args[i+1];}
    public static void Probe(){Verify();Build(Output(),false,true);}
    public static void Deliverables(){Verify();Build(Output()+"/Development",true,false);Build(Output()+"/Release",false,false);}
    static void Build(string output,bool development,bool probe)
    {
        if(!probe&&Directory.GetFiles("Assets/Game","*SmokeProbe.cs",SearchOption.AllDirectories).Any())throw new Exception("Temporary driver present");
        if(File.Exists(output+"/PoliticiansNeverLie.exe"))throw new Exception("Preserve previous build");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{MatchInitializationChecks.ScenePath},target=BuildTarget.StandaloneWindows64,
            locationPathName=output+"/PoliticiansNeverLie.exe",options=development?BuildOptions.Development:BuildOptions.None});
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("M3 build failed");
        File.WriteAllText(output+"/BUILD_INFO.txt","CSE377 M3 / "+(development?"Development":"Release")+"\nTemporary verification driver: "+probe+"\nPrivate local testing; preserved version: "+RallyBuildInfo.Version+"\n");
        File.Copy("VISUAL_PHASE_4_AUDIO_CREDITS.txt",output+"/AUDIO_CREDITS.txt",true);Debug.Log("M3 BUILD PASS "+output);
    }
}
