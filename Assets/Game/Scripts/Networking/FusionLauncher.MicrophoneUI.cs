using UnityEngine;

public partial class FusionLauncher
{
    public static Rect HudMicrophoneButton => new Rect(1198,620,44,32);
    private Texture2D microphoneOnIcon, microphoneOffIcon;
    private void DrawMicrophoneToggle()
    {
        if(rallyMicrophone==null)return;
        if(microphoneOnIcon==null){microphoneOnIcon=CreateMicrophoneIcon(false);microphoneOffIcon=CreateMicrophoneIcon(true);}
        bool was=GUI.enabled;GUI.enabled=was && !gameplayCaptured && Time.frameCount>uiToggleFrame;
        bool off=rallyMicrophone.IsMuted;
        GUI.SetNextControlName("microphone-mute");
        bool clicked=GUI.Button(HudMicrophoneButton,new GUIContent("",off?"Mikrofon kapalı · Açmak için tıkla":"Mikrofon açık · Susturmak için tıkla"),off?closeButton:confirmButton);
        GUI.DrawTexture(new Rect(HudMicrophoneButton.x+10,HudMicrophoneButton.y+4,24,24),off?microphoneOffIcon:microphoneOnIcon);
        // This is a fixed Rect control, not a GUILayout control: do not ask
        // GUILayoutUtility for a last rectangle outside a layout group.
        if(clicked)PresentationAudio.Instance?.UI(1);
        else if(GUI.enabled && Event.current.type==EventType.Repaint &&
            (HudMicrophoneButton.Contains(Event.current.mousePosition)||GUI.GetNameOfFocusedControl()=="microphone-mute"))
        {
            if(audioHover!="microphone-mute"||Time.frameCount-audioHoverFrame>2)PresentationAudio.Instance?.UI(0);
            audioHover="microphone-mute";audioHoverFrame=Time.frameCount;
        }
        if(clicked)rallyMicrophone.SetMuted(!off);
        GUI.enabled=was;
    }
    private Texture2D CreateMicrophoneIcon(bool off)
    {
        const int size=48;
        var t=new Texture2D(size,size,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        var pixels=new Color[size*size];
        for(int y=0;y<size;y++)for(int x=0;x<size;x++)
        {
            var p=new Vector2(x+.5f-24,y+.5f-24);
            float capsule=new Vector2(p.x,p.y-Mathf.Clamp(p.y,1,12)).magnitude-5;
            float arc=p.y<1?Mathf.Abs(new Vector2(p.x,p.y-1).magnitude-12)-1.6f:100;
            float sides=Mathf.Abs(p.x)-12;
            float rail=p.y>=1&&p.y<=7?Mathf.Abs(sides)-1.6f:100;
            float stem=ClockHandDistance(p-new Vector2(0,-18),new Vector2(0,7))-1.6f;
            float baseLine=ClockHandDistance(p-new Vector2(-7,-18),new Vector2(14,0))-1.6f;
            float d=Mathf.Min(Mathf.Min(capsule,arc),Mathf.Min(rail,Mathf.Min(stem,baseLine)));
            if(off)d=Mathf.Min(d,ClockHandDistance(p-new Vector2(-17,18),new Vector2(34,-36))-2.2f);
            pixels[y*size+x]=new Color(1,1,1,Mathf.Clamp01(.5f-d));
        }
        t.SetPixels(pixels);t.Apply(false,true);themeTextures.Add(t);return t;
    }
}
