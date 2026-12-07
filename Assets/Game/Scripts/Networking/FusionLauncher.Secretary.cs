using UnityEngine;
using UnityEngine.InputSystem;

public partial class FusionLauncher
{
    public static Rect SecretaryCallRect => new Rect(922,132,334,520);
    Texture2D secretaryPortrait;
    GUIStyle secretaryTitle,secretaryBody,secretaryNote,secretaryAccent;
    bool secretaryCallVisible,secretaryWasCaptured,secretaryWasHidden;
    string secretarySeenId;
    MatchController secretaryMatch;
    float secretaryOpenedAt,secretaryFeedbackUntil;
    SecretaryCallStatus secretaryLastStatus;
    Texture2D SecretaryPortrait => secretaryPortrait!=null?secretaryPortrait:(secretaryPortrait=Resources.Load<Texture2D>("Secretary/portrait"));
    void RefreshSecretaryCall()
    {
        bool valid=!locallyCancelled&&runner!=null&&runner.IsRunning&&match!=null&&match.OwnSecretaryCallOpen;
        if(secretaryCallVisible&&(!valid||secretaryMatch!=match||match.SecretaryDecisionPending))CloseSecretaryOverlay(true);
        if(valid&&!match.SecretaryDecisionPending&&!secretaryCallVisible&&secretarySeenId!=match.OwnSecretaryCall.Id)
        {
            secretarySeenId=match.OwnSecretaryCall.Id;secretaryMatch=match;
            secretaryWasCaptured=gameplayCaptured;secretaryWasHidden=electionUiHidden;
            secretaryCallVisible=true;secretaryOpenedAt=Time.unscaledTime;secretaryLastStatus=SecretaryCallStatus.Offered;
            uiToggleFrame=Time.frameCount;ReleaseGameplayInput();
            PresentationAudio.Instance?.SetSecretaryRingtone(true);
        }
        if(secretaryMatch==match&&match!=null&&match.OwnSecretaryStatus!=secretaryLastStatus)
        {secretaryLastStatus=match.OwnSecretaryStatus;secretaryFeedbackUntil=Time.unscaledTime+4;}
    }
    void RespondSecretaryCall(bool approve)
    {
        if(!secretaryCallVisible||match==null||!match.OwnSecretaryCallOpen||!match.PhoneWindowOpen)return;
        match.DecideSecretaryCall(approve);CloseSecretaryOverlay(true);
    }
    void CloseSecretaryOverlay(bool restore)
    {
        PresentationAudio.Instance?.SetSecretaryRingtone(false);
        if(!secretaryCallVisible)return;
        secretaryCallVisible=false;uiToggleFrame=Time.frameCount;
        if(restore&&secretaryMatch==match&&match!=null&&match.InElectionRoom&&!locallyCancelled)
        {
            electionUiHidden=secretaryWasHidden;
            if(secretaryWasCaptured&&Application.isFocused&&!phoneMenuOpen&&!DetailOpen)EnterGameplayInput();
            else ReleaseGameplayInput();
        }
        else ReleaseGameplayInput();
    }
    void ResetSecretaryUI()
    {
        CloseSecretaryOverlay(false);secretarySeenId=null;secretaryMatch=null;
        secretaryFeedbackUntil=0;secretaryLastStatus=SecretaryCallStatus.None;
    }
    void EnsureSecretaryStyles()
    {
        if(secretaryTitle!=null)return;
        secretaryTitle=new GUIStyle(heading){fontSize=25,alignment=TextAnchor.MiddleCenter,richText=false};
        secretaryBody=new GUIStyle(hudSkin.label){fontSize=15,wordWrap=true,richText=false};
        secretaryNote=new GUIStyle(muted){fontSize=12,wordWrap=true,richText=false};
        secretaryAccent=new GUIStyle(caption){fontSize=14,alignment=TextAnchor.MiddleCenter,richText=false};
        secretaryAccent.normal.textColor=new Color32(157,47,108,255);
    }
    void DrawSecretaryCall()
    {
        if(!secretaryCallVisible||match==null||match.OwnSecretaryCall==null)return;
        EnsureSecretaryStyles();var o=match.OwnSecretaryCall;var action=o.Action>=0?PhoneSpendingLedger.Action(o.Action):default;
        var r=SecretaryCallRect;r.x+=18*(1-Mathf.Clamp01((Time.unscaledTime-secretaryOpenedAt)/.22f));
        Surface(r);GUI.BeginGroup(r);
        var before=GUI.color;GUI.color=new Color32(157,47,108,255);
        GUI.DrawTexture(new Rect(134,10,66,4),Texture2D.whiteTexture);GUI.color=before;
        GUI.Label(new Rect(16,24,302,24),"Sekreteriniz arıyor...",secretaryAccent);
        if(SecretaryPortrait!=null)GUI.DrawTexture(new Rect(115,56,104,104),SecretaryPortrait,ScaleMode.ScaleAndCrop);
        GUI.Label(new Rect(16,164,302,34),"Sekreter",secretaryTitle);
        GUI.Label(new Rect(18,203,298,22),CityLabel(o.City)+" · "+(match.PhoneWindowOpen?Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner)??0)+" sn":"Öneri hazır · süre başlıyor"),secretaryAccent);
        GUI.Label(new Rect(20,236,294,87),o.Text,secretaryBody);
        GUI.Label(new Rect(20,326,294,44),o.Action>=0?action.Title:"Satın alma önerilmiyor",secretaryBody);
        if(o.Action>=0)GUI.Label(new Rect(20,372,294,25),Dollars(action.Cost)+" · +"+(o.MinBasisPoints/100f).ToString("0.##")+"–"+(o.MaxBasisPoints/100f).ToString("0.##")+" yüzde puan",secretaryBody);
        GUI.Label(new Rect(20,402,294,42),o.AiWording?"AI açıklaması · Yasal seçenek oyun kurallarıyla seçildi; zafer garanti değildir.":"Kurala dayalı öneri · AI açıklaması kullanılmadı; zafer garanti değildir.",secretaryNote);
        GUILayout.BeginArea(new Rect(16,450,302,42));GUILayout.BeginHorizontal();GUILayout.FlexibleSpace();
        if(ActionButton("ONAYLA","secretary-approve",match.PhoneWindowOpen&&o.Action>=0&&match.OwnSecretaryCallOpen&&!match.SecretaryDecisionPending,38))RespondSecretaryCall(true);
        GUILayout.Space(10);
        if(ActionButton("REDDET","secretary-reject",match.PhoneWindowOpen&&!match.SecretaryDecisionPending,38))RespondSecretaryCall(false);
        GUILayout.FlexibleSpace();GUILayout.EndHorizontal();GUILayout.EndArea();
        GUI.Label(new Rect(16,493,302,19),"Tab / Esc · Reddet ve geri dön",secretaryNote);
        GUI.EndGroup();
    }
    void DrawSecretaryFeedback()
    {
        if(Time.unscaledTime>=secretaryFeedbackUntil||secretaryCallVisible||match==null||!match.InElectionRoom)return;
        string text=secretaryLastStatus==SecretaryCallStatus.Purchased?"Sekreter: Satın alma onaylandı.":
            secretaryLastStatus==SecretaryCallStatus.Rejected?"Sekreter: Öneri reddedildi; harcama yapılmadı.":
            secretaryLastStatus==SecretaryCallStatus.InsufficientFunds?"Sekreter: Bakiye yetersiz; işlem yapılmadı.":
            secretaryLastStatus==SecretaryCallStatus.AlreadyPurchased?"Sekreter: Bu seçenek zaten alındı; tekrar harcanmadı.":
            secretaryLastStatus==SecretaryCallStatus.Expired?"Sekreter: Süre doldu; işlem yapılmadı.":
            secretaryLastStatus==SecretaryCallStatus.Unavailable?"Sekreter: İşlem şu anda kullanılamıyor.":null;
        if(text==null)return;
        var r=new Rect(846,610,410,50);Surface(r);GUI.Label(new Rect(r.x+12,r.y+8,r.width-24,34),text,muted);
    }
}
