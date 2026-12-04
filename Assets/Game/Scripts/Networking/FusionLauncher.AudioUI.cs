using UnityEngine;

public partial class FusionLauncher
{
    bool pregameAudio;string audioHover;int audioHoverFrame=-1;
    void AudioButtonFeedback(string id,bool clicked,bool enabled)
    {
        var audio=PresentationAudio.Instance;if(audio==null)return;
        if(clicked){audio.UI(id.Contains("ready")&&!id.Contains("cancel")?4:id.Contains("close")||id.Contains("leave")?3:id.Contains("transcript")||id.Contains("detail")?2:1);return;}
        if(Event.current.type!=EventType.Repaint)return;
        bool over=enabled&&(GUILayoutUtility.GetLastRect().Contains(Event.current.mousePosition)||GUI.GetNameOfFocusedControl()==id);
        if(over)
        {
            if(audioHover!=id||Time.frameCount-audioHoverFrame>2)audio.UI(0);
            audioHover=id;audioHoverFrame=Time.frameCount;
        }
    }
    void DrawAudioSettings(bool pregame)
    {
        var audio=PresentationAudio.Instance;if(audio==null)return;
        EnsureAudioControls();
        var text=pregame?pregameLabel:muted;
        GUILayout.Label("Ses düzeyleri · Konuşmalar önceliklidir",text);
        foreach(PresentationAudio.Bus bus in System.Enum.GetValues(typeof(PresentationAudio.Bus)))
        {
            float value=audio.Level(bus);
            GUILayout.BeginHorizontal();GUILayout.Label(AudioBusLabel(bus)+" · "+Mathf.RoundToInt(value*100)+"%",text,GUILayout.Width(160));
            float next=GUILayout.HorizontalSlider(value,0,1,audioSlider,audioThumb,GUILayout.Width(pregame ? 260 : 430));GUILayout.EndHorizontal();GUILayout.Space(10);
            if(Mathf.Abs(next-value)>.0001f)audio.SetLevel(bus,next);
        }
        if(ActionButton("Varsayılana Döndür", "audio-defaults"))audio.ResetLevels();
        GUILayout.Label("Konuşmaları duymakta zorlanırsan kalabalık ve müziği kısabilirsin.",text);
    }
    void DrawPregameAudio()
    {
        BeginPregame();GUILayout.Label("SES AYARLARI",pregameHeading);GUILayout.Space(12);DrawAudioSettings(true);
        if(ActionButton("Geri", "close-audio"))pregameAudio=false;EndPregame();
    }
}
