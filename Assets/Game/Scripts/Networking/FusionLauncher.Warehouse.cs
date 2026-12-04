using System;
using System.Linq;
using Fusion;
using UnityEngine;

public partial class FusionLauncher
{
    private RallyWarehouse warehouse;
    // Only already-public, finalized results survive disposal of the network session.
    private CompletedMatchView completedMatch;
    private bool returningToMenu;
    private sealed class CompletedMatchView
    {
        public string Winner, Loser, First, Second;
        public int FirstWins, SecondWins;
        public bool LocalWon;
        public string[] Cities;
        public string OwnStatistics;
    }
    public void EnsureWarehouse() { if (warehouse == null) warehouse = new GameObject("Warehouse theatre").AddComponent<RallyWarehouse>(); }
    private void UpdateWarehousePresentation()
    {
        if (match == null || !match.IsUsable) return;
        if (match.InWarehouse) { EnsureWarehouse(); warehouse.Present(match,localPlayer?.ViewCamera); }
        CaptureCompletedMatch();
    }
    private void CaptureCompletedMatch()
    {
        if (completedMatch != null || match == null || !match.IsUsable || match.Phase != MatchPhase.MatchComplete) return;
        var loser = match.ElectionWinner == match.PlayerOne ? match.PlayerTwo : match.PlayerOne;
        completedMatch = new CompletedMatchView {
            Winner=PlayerLabel(match.ElectionWinner), Loser=PlayerLabel(loser), First=PlayerLabel(match.PlayerOne), Second=PlayerLabel(match.PlayerTwo),
            FirstWins=match.FirstCitiesWon,SecondWins=match.SecondCitiesWon,
            LocalWon=runner.LocalPlayer==match.ElectionWinner,
            Cities=Enumerable.Range(0,MatchCityGenerator.CityCount).Select(i => (i+1)+". "+CityLabel(i)+" / "+PlayerLabel(match.ElectionResults[i].Winner)+" kazandı · "+
                match.ElectionResults[i].FinalFirst.ToString("N0")+" : "+match.ElectionResults[i].FinalSecond.ToString("N0")+"  ("+
                (100.0*match.ElectionResults[i].FinalFirst/match.ElectionResults[i].Population).ToString("F1")+"% / "+
                (100.0*match.ElectionResults[i].FinalSecond/match.ElectionResults[i].Population).ToString("F1")+"%)").ToArray(),
            OwnStatistics=OwnFinalStatistics()
        };
        SelectPanel(RallyHudPanel.None); balconyVoice?.StopVoice(); rallyMicrophone?.StopCaptureAndDiscard();
        match.AcknowledgeMatchComplete();
    }
    private string OwnFinalStatistics()
    {
        var stages=match.OwnEvaluationHistory.Where(v=>IsOwnView(v,runner.LocalPlayer.PlayerId)&&v.role=="Speaker"&&v.status=="Complete").ToArray();
        string speeches=stages.Length==0?"Konuşma istatistiği bulunmuyor":stages.Length+" puanlanmış konuşma · Ortalama kalite "+stages.Average(v=>v.quality).ToString("F1")+"/100";
        string donations=match.OwnDonationReceipts.Count==0?"Bağış istatistiği bulunmuyor":Dollars(match.OwnDonationReceipts.Sum(r=>r.Earned))+" bağış kazanıldı";
        return "KAMPANYANIN ÖZETİ · "+speeches+" / "+donations;
    }
    private bool HandleWarehouseClick()
    {
        if (match == null || !match.InWarehouse) return false;
        var keyboard=UnityEngine.InputSystem.Keyboard.current;
        bool navigationEdge=keyboard!=null && (keyboard.tabKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame);
        if (!navigationEdge && gameplayCaptured && Time.frameCount > uiToggleFrame && selectedPanel == RallyHudPanel.None && !showDebug && !showAITools && !DetailOpen && !phoneMenuOpen && !phoneOpenRequested && Cursor.lockState == CursorLockMode.Locked &&
            match.CanActivateWarehouse(runner.LocalPlayer)) match.ActivateLocalWarehouse();
        return true;
    }
    private string WarehousePrompt() => match.Phase == MatchPhase.WarehouseAction ? "Son perde · Seçim sonuçları kesinleşti" :
        runner.LocalPlayer != match.ElectionWinner ? "Finali izle · Fare: bak · Tab: sonuçlar" :
        match.CanActivateWarehouse(runner.LocalPlayer) ? "Sol tık · Son sözü söyle" : "İşaretli alana yaklaş · Sol tık: final · Tab: menü";
    private void DrawWarehouseCard()
    {
        Card(HudContent);
        GUILayout.Label("SON PERDE", blueCaption);
        GUILayout.Label(FittedContent("Kazanan: "+PlayerLabel(match.ElectionWinner),heading,880),heading);
        GUILayout.Label(WarehousePrompt(),caption); GUILayout.Space(14);
        GUILayout.Label(match.Phase==MatchPhase.WarehouseAction ? "Tek bir teatral atış. Seçim sonucu zaten kesinleşti." :
            "Tab ile odaya dön. Kazanan işaretli alana yaklaşır ve sol tıkla finali başlatır. İzleyici etrafına bakabilir.");
        GUILayout.Label("Ek puan veya oy değişikliği yok. Etkileşim yapılmazsa final kendiliğinden tamamlanır.",muted);
        GUILayout.EndArea();
    }
    private void DrawWarehouseFade()
    {
        if (match == null || !match.IsUsable || match.Phase != MatchPhase.WarehouseAction) return;
        float elapsed=(match.Runner.Tick.Raw-match.WarehouseActionTick)/(float)match.Runner.TickRate;
        if (elapsed < 3) return;
        var previous=GUI.color; GUI.color=new Color(0,0,0,Mathf.Clamp01((elapsed-3)/2));
        GUI.DrawTexture(new Rect(0,0,HudWidth,HudHeight),Texture2D.whiteTexture);GUI.color=previous;
        var style=new GUIStyle(heading){alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
        GUI.Label(new Rect(120,300,1040,120),"KESTİK!\nKampanya sona erdi.",style);
    }
    private GUIStyle victoryTitle, victoryNote, victoryName, victoryTally;
    private void DrawCompletedMatch()
    {
        if(victoryTitle==null)
        {
            victoryTitle=new GUIStyle(heading){fontSize=34,alignment=TextAnchor.MiddleCenter};
            victoryName=new GUIStyle(heading){fontSize=26,alignment=TextAnchor.MiddleCenter};
            victoryNote=new GUIStyle(muted){alignment=TextAnchor.MiddleCenter};
            victoryTally=new GUIStyle(heading){fontSize=40,alignment=TextAnchor.MiddleCenter,normal={textColor=CityBlue}};
        }
        var old=GUI.color;GUI.color=new Color(.04f,.09f,.13f,.93f);
        GUI.DrawTexture(new Rect(0,0,HudWidth,HudHeight),Texture2D.whiteTexture);GUI.color=old;
        Surface(new Rect(126,38,1028,644));
        GUI.color=completedMatch.LocalWon?RoleGreen:CityBlue;
        GUI.DrawTexture(new Rect(158,66,964,3),Texture2D.whiteTexture);GUI.color=old;
        GUI.Label(new Rect(170,86,940,25),"KAMPANYA TAMAMLANDI",victoryNote);
        victoryTitle.normal.textColor=completedMatch.LocalWon?RoleGreen:Ink;
        GUI.Label(new Rect(170,116,940,48),completedMatch.LocalWon?"SEÇİM ZAFERİ":"SEÇİM SONA ERDİ",victoryTitle);
        GUI.Label(new Rect(180,176,920,38),FittedContent(completedMatch.Winner+" kazandı",victoryName,920),victoryName);
        GUI.Label(new Rect(180,218,920,26),"İkinci: "+completedMatch.Loser,victoryNote);
        GUI.Label(new Rect(180,260,330,46),FittedContent(completedMatch.First,caption,330),new GUIStyle(caption){alignment=TextAnchor.MiddleRight});
        GUI.Label(new Rect(520,252,240,58),completedMatch.FirstWins+"  –  "+completedMatch.SecondWins,victoryTally);
        GUI.Label(new Rect(770,260,330,46),FittedContent(completedMatch.Second,caption,330),new GUIStyle(caption){alignment=TextAnchor.MiddleLeft});
        GUI.Label(new Rect(180,308,920,24),"KAZANILAN ŞEHİRLER",victoryNote);
        for(int i=0;i<completedMatch.Cities.Length;i++)
        {
            var row=new Rect(166,350+i*54,948,46);GUI.Box(row,GUIContent.none,secondarySurface);
            GUI.Label(new Rect(row.x+16,row.y+10,row.width-32,28),FittedContent(completedMatch.Cities[i],caption,row.width-32),caption);
        }
        GUI.Label(new Rect(180,526,920,50),completedMatch.OwnStatistics,victoryNote);
        bool canReturn=runner==null || !runner.IsRunning || (match!=null && match.CanReturnFromComplete);
        GUI.Label(new Rect(180,574,920,22),canReturn?"Üç şehrin kesin sonucu · Kampanyanın sonu":"Sonuç diğer oyuncuyla eşitleniyor...",victoryNote);
        GUILayout.BeginArea(new Rect(180,610,920,48));GUILayout.BeginHorizontal();GUILayout.FlexibleSpace();
        if(ActionButton(returningToMenu?"Dönülüyor...":"Ana Menüye Dön","return-menu",!stopping&&canReturn))ReturnToMainMenu();
        GUILayout.FlexibleSpace();GUILayout.EndHorizontal();GUILayout.EndArea();
    }
    private async void ReturnToMainMenu()
    {
        CaptureCompletedMatch();
        if (completedMatch == null || stopping || (runner != null && runner.IsRunning && (match == null || !match.CanReturnFromComplete))) return;
        stopping = returningToMenu = true;
        deployment?.ReturnToMenu();
        var departing=runner;
        CleanupRallyPresentation();
        try { if(departing!=null) await departing.Shutdown(); }
        catch(Exception ex) { Debug.LogWarning("Completed-session shutdown: "+ex.Message); }
        finally
        {
            if(departing!=null) { departing.RemoveCallbacks(this); Destroy(departing.gameObject); }
            if(runner==departing)runner=null;
            match=null;completedMatch=null;sessionConnected=locallyCancelled=connecting=false;
            stopping=returningToMenu=false;error=null;status="Not connected";
            SelectPanel(RallyHudPanel.None);historyCity=-1;historyOrdinal=0;historyCounter=false;uiPhase=null;
        }
    }
}
