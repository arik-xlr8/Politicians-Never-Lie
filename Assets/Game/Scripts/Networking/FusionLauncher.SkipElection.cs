using UnityEngine;
public partial class FusionLauncher
{
    public static Rect HudSkipElectionButton=>new Rect(784,32,182,46);
    GUIStyle skipElectionStyle;
    void DrawElectionSkip()
    {
        if(match==null||!match.CanSkipCampaign||gameplayCaptured||electionUiHidden)return;
        if(skipElectionStyle==null)skipElectionStyle=new GUIStyle(primaryButton){fontSize=11,wordWrap=true};
        bool approved=match.SkipApproved(runner.LocalPlayer);
        bool before=GUI.enabled;GUI.enabled=before&&!DetailOpen&&Time.frameCount>uiToggleFrame;
        if(GUI.Button(HudSkipElectionButton,approved?"ONAYI GERİ AL":"DOĞRUDAN SEÇİME GEÇ",skipElectionStyle))match.SetLocalSkipApproval(!approved);
        GUI.enabled=before;
        if(approved)GUI.Label(new Rect(622,84,350,24),"Rakibin onayı bekleniyor.",muted);
    }
}
