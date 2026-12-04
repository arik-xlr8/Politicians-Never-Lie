using System.Globalization;
using UnityEngine;

public partial class FusionLauncher
{
    private GUIStyle audioSlider, audioThumb, audioIconButton;
    private Texture2D audioIcon;
    private bool electionViewInitialized, electionUiHidden;
    private static string MicrophoneDeviceLabel(string device) => string.IsNullOrEmpty(device) || device == "Windows default" || device == "Default microphone" ? "Varsayılan mikrofon" : device;
    public static string Dollars(long value) => "$" + value.ToString("N0", CultureInfo.InvariantCulture);
    public static Rect HudAudioButton => new Rect(1146,620,44,32);
    public static string AudioBusLabel(PresentationAudio.Bus bus) => new[] {"Genel", "Oyuncu sesleri", "Kalabalık", "Efektler", "Arayüz", "Müzik"}[(int)bus];
    private void EnsureAudioControls()
    {
        if(audioSlider != null) return;
        audioSlider = new GUIStyle(GUI.skin.horizontalSlider) { fixedHeight=24, margin=new RectOffset(4,4,2,2), border=new RectOffset(6,6,6,6) };
        audioSlider.normal.background=ThemeTexture(SecondaryPanel,BorderColor,6);
        audioThumb = new GUIStyle(GUI.skin.horizontalSliderThumb) { fixedWidth=24, fixedHeight=24, border=new RectOffset(6,6,6,6) };
        ThemeControl(audioThumb,ThemeTexture(CityBlue,CityBlue,6),ThemeTexture(BlueButtonColors[1],CityBlue,6),ThemeTexture(BlueButtonColors[2],CityBlue,6));
    }
    private void DrawAudioToggle()
    {
        EnsureAudioControls();
        bool prior=GUI.enabled;GUI.enabled=prior && !gameplayCaptured && Time.frameCount>uiToggleFrame;
        if(audioIconButton==null)audioIconButton=new GUIStyle(primaryButton){padding=new RectOffset(7,7,5,5)};
        if(audioIcon==null)
        {
            audioIcon=new Texture2D(48,48,TextureFormat.RGBA32,false){hideFlags=HideFlags.HideAndDontSave};
            var colors=new Color[48*48];
            for(int y=0;y<48;y++)for(int x=0;x<48;x++)
            {
                bool rail=(x>=9&&x<=39)&&(y==12||y==13||y==24||y==25||y==36||y==37);
                bool knob=(x>=17&&x<=21&&y>=8&&y<=17)||(x>=29&&x<=33&&y>=20&&y<=29)||(x>=12&&x<=16&&y>=32&&y<=41);
                colors[y*48+x]=rail||knob?Color.white:Color.clear;
            }
            audioIcon.SetPixels(colors);audioIcon.Apply(false,true);themeTextures.Add(audioIcon);
        }
        GUI.SetNextControlName("panel-audio");
        if(GUI.Button(HudAudioButton,new GUIContent(audioIcon,"Ses ayarları"),selectedPanel==RallyHudPanel.Audio?SelectedActionStyle(audioIconButton):audioIconButton))
        {PresentationAudio.Instance?.UI(2);TogglePanel(RallyHudPanel.Audio);}
        GUI.enabled=prior;
    }
    // A single entry default. Subsequent election phases never override the player's Tab choice.
    private void InitializeElectionView()
    {
        if(match==null||!match.IsUsable||!match.InElectionRoom){electionViewInitialized=electionUiHidden=false;return;}
        if(electionViewInitialized || !CanPlayFPS())return;
        SelectPanel(RallyHudPanel.None);electionViewInitialized=electionUiHidden=true;
        uiToggleFrame=Time.frameCount;EnterGameplayInput();
    }
}
