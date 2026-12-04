using System;
using UnityEngine;
public static class Phase2ReadyChecks {
 public static void Verify(){
  RevisionPhase1Checks.Verify();
  foreach(MatchPhase p in Enum.GetValues(typeof(MatchPhase)))
   if(MatchController.IsTransitionReadyPhase(p)!=(p==MatchPhase.CityPreparation||p==MatchPhase.RoleTransition||p==MatchPhase.RallyComplete))throw new Exception("Ready phase allowlist");
  if(MatchController.LobbyCountdownSeconds!=0||MatchController.PreparationSeconds!=5||MatchController.RoleTransitionSeconds!=0||MatchController.CitySummarySeconds!=0||MatchController.CityReadyCountdownSeconds!=0)throw new Exception("Passive timer");
  Debug.Log("PHASE2 READY CHECKS PASS: exact 3 Ready phases, passive timers removed, inherited active timers/AI/privacy/STT/voice/finance/election regression chain.");
 }
 public static void Probe(){Verify();RevisionPhase1Checks.Probe();}
 public static void Deliverables(){Verify();RevisionPhase1Checks.Deliverables();}
}
