using UnityEngine;

public partial class FusionLauncher
{
    private void DrawPhonePlan()
    {
        var plan=match.OwnActionPlan;
        if(plan==null)
        {
            if(!string.IsNullOrEmpty(match.ActionPlanStatus))GUILayout.Label(PlanStatus(match.ActionPlanStatus),muted);
            return;
        }
        var action=PhoneSpendingLedger.Action(plan.draft.actions[0].parameters.option);
        GUILayout.Label("Onay bekleyen öneri / "+action.Title,heading);
        GUILayout.Label(plan.draft.summary,hudSkin.label);GUILayout.Label(plan.draft.actions[0].reason,hudSkin.label);
        GUILayout.Label(Dollars(action.Cost)+" · +"+(action.MinBasisPoints/100f).ToString("0.##")+"–"+(action.MaxBasisPoints/100f).ToString("0.##")+" yüzde puan; şehirde toplam en fazla +10 yüzde puan. Sonuç garanti edilmez.",muted);
        GUILayout.Label("Model güveni: "+plan.draft.confidence.ToString("0.00")+" · Bakiye ve uygunluk yalnızca ev sahibi tarafından onay anında kontrol edilir.",muted);
        foreach(string source in plan.draft.sources)GUILayout.Label(source,muted);
        GUILayout.BeginHorizontal();
        if(ActionButton("ONAYLA · "+Dollars(action.Cost),"plan-approve",!match.ActionPlanDecisionPending&&match.PhoneWindowOpen&&match.PhoneInUseFor(runner.LocalPlayer)&&match.NearOwnPhone(runner.LocalPlayer)))match.DecideActionPlan(true);
        if(ActionButton("REDDET","plan-reject",!match.ActionPlanDecisionPending))match.DecideActionPlan(false);
        if(phoneMenuOpen&&ActionButton("Telefona Dön","plan-back"))phonePlanReview=false;
        GUILayout.EndHorizontal();
        if(!match.PhoneWindowOpen||!match.PhoneInUseFor(runner.LocalPlayer))GUILayout.Label("Harcama süresi geldiğinde paneli kapatın, kendi telefonunuza yaklaşın ve E ile açın. Süre uzatılmaz.",muted);
    }
    static string PlanStatus(string status)=>status=="executed"?"Onaylanan satın alma tamamlandı.":status=="rejected"?"Öneri reddedildi. Hiçbir harcama yapılmadı.":
        status=="insufficient_funds"?"Yetersiz bakiye; işlem yapılmadı.":status=="phone_required"?"Kendi telefonunuzu yakınında E ile açmanız gerekir; işlem yapılmadı.":
        status=="stale"||status=="state_changed"||status=="proposal_missing"||status=="wrong_phase"||status=="unavailable"?"Öneri artık uygulanabilir değil; işlem yapılmadı.":"İstek tamamlanamadı; yeniden deneyebilirsin.";
    bool phonePlanReview;
    private bool DrawPhonePlanReview()
    {
        if(!phonePlanReview)return false;
        Card(HudContent);GUILayout.Label("ÖZEL TELEFON · Sekreter önerisi",heading);
        GUILayout.Label("Kalan süre: "+Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner)??0)+" sn",muted);
        panelScroll=GUILayout.BeginScrollView(panelScroll);DrawPhonePlan();GUILayout.EndScrollView();
        if(match.OwnActionPlan==null&&ActionButton("Telefona Dön","plan-back"))phonePlanReview=false;
        if(ActionButton("Telefonu Kapat","phone-close")){phonePlanReview=false;ClosePhoneMenu(true);}
        GUILayout.EndArea();return true;
    }
}
