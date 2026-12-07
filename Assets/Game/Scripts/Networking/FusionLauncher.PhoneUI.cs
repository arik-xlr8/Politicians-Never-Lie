using UnityEngine;

public partial class FusionLauncher
{
    private bool phoneMenuOpen, phoneOpenRequested;
    private string PhonePrompt() => match != null && match.PhoneWindowOpen ?
        (match.NearOwnPhone(runner.LocalPlayer) ? "E · Telefonu kullan / blöf yap    Tab · Menü" : "Kendi masa telefonuna yaklaş ve E'ye bas. Tab · Menü") : "Telefon kararları kilitlendi";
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
        if (returnToFPS) { electionUiHidden=true;EnterGameplayInput(); }
    }
    public static Rect PhoneCloseRect => new Rect(22, 408, 902, 40);
    public static Rect PhoneActionRect(int action) => new Rect(22, 104 + action * 50, 902, 46);
    private void DrawPhoneMenu()
    {
        if (DrawPhonePlanReview()) return;
        Surface(HudContent); GUI.BeginGroup(HudContent);
        GUI.Label(new Rect(22,16,902,22), "ÖZEL TELEFON · " + CityLabel(match.ElectionCityIndex), blueCaption);
        GUI.Label(new Rect(22,41,902,32), "Bakiyen: " + (match.OwnPhoneStateAvailable ? Dollars(match.OwnPartyCredits) : "eşitleniyor..."), heading);
        GUI.Label(new Rect(22,76,902,20), "Kalan süre: " + Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner) ?? 0) + " sn · Her seçenek şehir başına bir kez kullanılabilir", muted);
        for (int a = 0; a < PhoneSpendingLedger.ActionCount; a++)
        {
            var action = PhoneSpendingLedger.Action(a); var row = PhoneActionRect(a);
            bool bought = match.OwnPhonePurchased(a);
            bool canBuy = match.PhoneWindowOpen && match.OwnPhoneStateAvailable && !bought && match.OwnPartyCredits >= action.Cost;
            GUI.Label(new Rect(row.x,row.y,630,22), action.Title);
            GUI.Label(new Rect(row.x,row.y+23,680,19), Dollars(action.Cost) + " · +" + (action.MinBasisPoints / 100.0).ToString("0.##") + "\u2013" +
                (action.MaxBasisPoints / 100.0).ToString("0.##") + " yüzde puan (olası aralık)", muted);
            GUILayout.BeginArea(new Rect(722,row.y,202,44)); GUILayout.BeginHorizontal(); GUILayout.FlexibleSpace();
            if (ActionButton(bought ? "Alındı" : canBuy ? "Al · " + Dollars(action.Cost) : "Kullanılamıyor", "phone-buy-" + a, canBuy)) match.BuyLocalPhoneAction(a);
            GUILayout.EndHorizontal(); GUILayout.EndArea();
        }
        GUI.Label(new Rect(22,358,902,20), "Şehir başına toplam en fazla +20 yüzde puan. Alışverişlerin ve etkileri gizli kalır.", muted);
        string status = match.OwnPhoneStatus == PhonePurchaseStatus.InsufficientFunds ? "Yetersiz bakiye." :
            match.OwnPhoneStatus == PhonePurchaseStatus.Purchased ? "Satın alma onaylandı." :
            match.OwnPhoneStatus == PhonePurchaseStatus.AlreadyPurchased ? "Bu şehirde zaten satın alındı." :
            match.OwnPhoneStatus == PhonePurchaseStatus.Unavailable ? "Satın alma kullanılamıyor." :
            "Yalnızca telefonu kullanmak para harcamaz veya oyları değiştirmez.";
        GUI.Label(new Rect(22,382,902,20), status, match.OwnPhoneStatus == PhonePurchaseStatus.InsufficientFunds ? warningNote : muted);
        GUILayout.BeginArea(PhoneCloseRect);
        GUILayout.BeginHorizontal();
        if (match.OwnActionPlan != null && ActionButton("Sekreter Önerisini İncele", "plan-review")) phonePlanReview = true;
        if (ActionButton("Telefonu Kapat", "phone-close")) ClosePhoneMenu(true);
        GUILayout.EndHorizontal();
        GUILayout.EndArea(); GUI.EndGroup();
    }
}
