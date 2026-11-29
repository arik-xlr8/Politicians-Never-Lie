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
        var text=pregame?pregameLabel:muted;
        GUILayout.Label("Local audio mix / voice has priority",text);
        foreach(PresentationAudio.Bus bus in System.Enum.GetValues(typeof(PresentationAudio.Bus)))
        {
            float value=audio.Level(bus);
            GUILayout.BeginHorizontal();GUILayout.Label(bus+" / "+Mathf.RoundToInt(value*100)+"%",text,GUILayout.Width(180));
            float next=GUILayout.HorizontalSlider(value,0,1,GUILayout.Width(240));GUILayout.EndHorizontal();GUILayout.Space(10);
            if(Mathf.Abs(next-value)>.0001f)audio.SetLevel(bus,next);
        }
        GUILayout.Label("Lower Crowd / Music if speech is difficult to hear.",text);
    }
    void DrawPregameAudio()
    {
        BeginPregame();GUILayout.Label("AUDIO SETTINGS",pregameHeading);GUILayout.Space(12);DrawAudioSettings(true);
        if(ActionButton("Back", "close-audio"))pregameAudio=false;EndPregame();
    }
}
