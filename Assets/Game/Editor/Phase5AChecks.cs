using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
public static class Phase5AChecks
{
 static void Need(bool value,string why){if(!value)throw new Exception("Phase5A: "+why);}
 public static void Verify()
 {
  Phase5AAssets.Prepare();Phase4BChecks.Verify();
  Need(FusionLauncher.Dollars(0)=="$0"&&FusionLauncher.Dollars(1200)=="$1,200"&&FusionLauncher.Dollars(15000)=="$15,000","Currency must not convert value");
  var cards=new[]{FusionLauncher.HudCityCard,FusionLauncher.HudRoleCard,FusionLauncher.HudTimerCard,FusionLauncher.HudCreditsCard};
  float[] oldArea={270*90,380*90,148*102,160*102};
  for(int i=0;i<cards.Length;i++){float ratio=cards[i].width*cards[i].height/oldArea[i];Need(ratio>=.63f&&ratio<=.75f,"Header area reduction");}
  Need(!FusionLauncher.HudAudioButton.Overlaps(FusionLauncher.HudMicrophoneButton),"Audio/mute overlap");
  foreach(var res in new[]{new Vector2Int(1920,1080),new Vector2Int(1366,768)})
  {
   float scale=FusionLauncher.HudScale(res.x,res.y);Need(12*scale>=12.8f,"Minimum header text size");
   foreach(var a in cards)Need(a.yMax<FusionLauncher.HudCityProfile.y,"Header side overlap");
  }
  string ui=File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.UI.cs");
  foreach(string forbidden in new[]{"MY STAGE SPEECH","not established","Total: ","\"Profile evidence\"","\"Evaluation explanations\"","AI Campaign","[\" + (player == match.PlayerOne"})Need(!ui.Contains(forbidden),"Obsolete UI "+forbidden);
  Need(ui.Contains("DrawMicrophoneToggle()")&&ui.Contains("DrawAudioToggle()")&&ui.Contains("OpenSpeechDetail(true)"),"Approved controls missing");
  Need(ui.Contains("!electionUiHidden")&&!ui.Contains("match.Phase == MatchPhase.ElectionCounting || match.InVictory"),"Election default overwritten");
  string input=File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.cs");
  Need(input.Contains("leftButton.wasPressedThisFrame && HandleWarehouseClick()")&&!input.Contains("HandleWarehouseKey"),"Wrong finale input");
  string guard=File.ReadAllText("Assets/Game/Scripts/Networking/FusionLauncher.Warehouse.cs");
  foreach(string condition in new[]{"gameplayCaptured","Time.frameCount > uiToggleFrame","!DetailOpen","!phoneMenuOpen","match.CanActivateWarehouse(runner.LocalPlayer)","Cursor.lockState == CursorLockMode.Locked"})Need(guard.Contains(condition),"Unsafe click "+condition);
  var data=Resources.Load<FinaleHandPoseData>("FinaleHandPose");Need(data!=null&&data.poses.Length==2&&data.hands.Length==2,"Hand pose assets");
  for(int i=0;i<2;i++)Need(data.poses[i]!=null&&data.hands[i].x>.2f&&data.hands[i].y>1&&data.hands[i].z>.3f,"Hand attachment geometry");
  Debug.Log("PHASE5A CHECKS PASS: Turkish UI, compact HUD 1080/768, exact dollar amounts, hand attachments, left-click guards, election default; inherited three-city/AI120/Ready/formula/mute/STT/privacy checks.");
 }
 public static void Probe(){Verify();RevisionPhase1Checks.Probe();}
 public static void Deliverables(){Verify();RevisionPhase1Checks.Deliverables();}
}
