using UnityEngine;

public partial class FusionLauncher
{
    private bool phoneMenuOpen, phoneOpenRequested;
    private string PhonePrompt() => match != null && match.PhoneWindowOpen ?
        (match.NearOwnPhone(runner.LocalPlayer) ? "E - Use your phone / bluff     Tab - FPS / UI" : "Approach your numbered desk phone, then press E. Tab - FPS / UI") : "Phone decisions locked";
    private void RefreshPhoneUI()
    {
        if (match == null || !match.PhoneWindowOpen)
        { if (phoneMenuOpen || phoneOpenRequested) ClosePhoneMenu(false); return; }
        if (phoneOpenRequested && match.PhoneInUseFor(runner.LocalPlayer) && !phoneMenuOpen)
        {
            phoneOpenRequested = false;
            SelectPanel(RallyHudPanel.None); phoneMenuOpen = true; ReleaseGameplayInput();
        }
        if (phoneMenuOpen && !match.PhoneInUseFor(runner.LocalPlayer)) ClosePhoneMenu(false);
    }
    private bool HandlePhoneKey()
    {
        if (match == null || !match.PhoneWindowOpen || showDebug || selectedPanel != RallyHudPanel.None) return false;
        if (phoneMenuOpen || phoneOpenRequested) { ClosePhoneMenu(true); return true; }
        if (!match.NearOwnPhone(runner.LocalPlayer)) return false;
        phoneOpenRequested = true; match.UseLocalPhone(true); return true;
    }
    private void ClosePhoneMenu(bool returnToFPS)
    {
        bool hadPhone = phoneMenuOpen || phoneOpenRequested;
        phonePlanReview = false;
        phoneMenuOpen = phoneOpenRequested = false;
        if (hadPhone && match != null && match.IsUsable) match.UseLocalPhone(false);
        if (!hadPhone) return;
        uiToggleFrame = Time.frameCount;
        ReleaseGameplayInput();
        if (returnToFPS) EnterGameplayInput();
    }
    public static Rect PhoneCloseRect => new Rect(22, 408, 902, 40);
    public static Rect PhoneActionRect(int action) => new Rect(22, 104 + action * 50, 902, 46);
    private void DrawPhoneMenu()
    {
        if (DrawPhonePlanReview()) return;
        Surface(HudContent); GUI.BeginGroup(HudContent);
        GUI.Label(new Rect(22,16,902,22), "PRIVATE PHONE / " + CityLabel(match.ElectionCityIndex), blueCaption);
        GUI.Label(new Rect(22,41,902,32), "Your balance: " + (match.OwnPhoneStateAvailable ? match.OwnPartyCredits + " PartyCredits" : "synchronizing..."), heading);
        GUI.Label(new Rect(22,76,902,20), "Remaining: " + Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner) ?? 0) + "s / optional purchases, once each per city", muted);
        for (int a = 0; a < PhoneSpendingLedger.ActionCount; a++)
        {
            var action = PhoneSpendingLedger.Action(a); var row = PhoneActionRect(a);
            bool bought = match.OwnPhonePurchased(a);
            bool canBuy = match.PhoneWindowOpen && match.OwnPhoneStateAvailable && !bought && match.OwnPartyCredits >= action.Cost;
            GUI.Label(new Rect(row.x,row.y,630,22), action.Title);
            GUI.Label(new Rect(row.x,row.y+23,680,19), action.Cost + " PC / +" + (action.MinBasisPoints / 100.0).ToString("0.##") + "\u2013" +
                (action.MaxBasisPoints / 100.0).ToString("0.##") + " percentage points (possible range)", muted);
            GUILayout.BeginArea(new Rect(722,row.y,202,44)); GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (ActionButton(bought ? "Purchased" : canBuy ? "Buy / " + action.Cost + " PC" : "Unavailable", "phone-buy-" + a, canBuy)) match.BuyLocalPhoneAction(a);
            GUILayout.EndHorizontal(); GUILayout.EndArea();
        }
        GUI.Label(new Rect(22,358,902,20), "Total advantage capped at +10pp per city. Exact effects and your purchases stay private.", muted);
        string status = match.OwnPhoneStatus == PhonePurchaseStatus.InsufficientFunds ? "Insufficient PartyCredits." :
            match.OwnPhoneStatus == PhonePurchaseStatus.Purchased ? "Purchase confirmed." :
            match.OwnPhoneStatus == PhonePurchaseStatus.AlreadyPurchased ? "Already purchased for this city." :
            match.OwnPhoneStatus == PhonePurchaseStatus.Unavailable ? "Purchase unavailable." :
            "Using the phone alone does not spend credits or change votes.";
        GUI.Label(new Rect(22,382,902,20), status, match.OwnPhoneStatus == PhonePurchaseStatus.InsufficientFunds ? warningNote : muted);
        GUILayout.BeginArea(PhoneCloseRect);
        GUILayout.BeginHorizontal();
        if (match.OwnActionPlan != null && ActionButton("AI proposal / review", "plan-review")) phonePlanReview = true;
        if (ActionButton("Close phone / FPS", "phone-close")) ClosePhoneMenu(true);
        GUILayout.EndHorizontal();
        GUILayout.EndArea(); GUI.EndGroup();
    }
}
