using System;
using System.IO;
using System.Reflection;
using UnityEngine;

// Temporary visual evidence driver; copied only into the isolated verification build.
public sealed class AddendumButtonsSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    FusionLauncher launcher;string folder;float start;bool captured,done;int draws;
    static string Arg(string name){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i<0?null:a[i+1];}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(Arg("-buttonGallery")!=null)new GameObject("REMOVABLE BUTTON GALLERY").AddComponent<AddendumButtonsSmokeProbe>();}
    void Start(){folder=Arg("-buttonGallery");Directory.CreateDirectory(folder);launcher=FindFirstObjectByType<FusionLauncher>();launcher.enabled=false;start=Time.realtimeSinceStartup;Application.targetFrameRate=60;}
    object Call(string method,params object[] args)=>typeof(FusionLauncher).GetMethod(method,Hidden).Invoke(launcher,args);
    GUIStyle Field(string name)=>(GUIStyle)typeof(FusionLauncher).GetField(name,Hidden).GetValue(launcher);
    void Update()
    {
        if(done)return;
        if(Time.realtimeSinceStartup-start>3 && draws>4 && !captured){captured=true;ScreenCapture.CaptureScreenshot(Path.Combine(folder,"buttons-"+Screen.width+"x"+Screen.height+".png"));}
        if(captured && Time.realtimeSinceStartup-start>4){File.WriteAllText(Path.Combine(folder,"buttons-"+Screen.width+"-PASS.txt"),"PASS actual gameplay style normal/hover/focus/pressed/selected/disabled; pregame text-only style; semantic IDs. Visual capture at "+Screen.width+"x"+Screen.height);done=true;Application.Quit();}
    }
    void OnGUI()
    {
        try
        {
            Call("EnsureHudStyles");GUI.matrix=Matrix4x4.Scale(Vector3.one*FusionLauncher.HudScale(Screen.width,Screen.height));
            GUI.color=new Color(.96f,.97f,.96f);GUI.DrawTexture(new Rect(0,0,1280,720),Texture2D.whiteTexture);GUI.color=Color.white;
            var text=new GUIStyle(GUI.skin.label){fontSize=17,normal={textColor=FusionLauncher.Ink}};
            GUI.Label(new Rect(35,20,1200,35),"FINAL UX ADDENDUM / actual cached button styles / verification only",text);
            string[] states={"Normal","Hover","Focus","Pressed","Selected","Inactive"};for(int x=0;x<6;x++)GUI.Label(new Rect(220+x*165,65,150,25),states[x],text);
            string[] fields={"primaryButton","confirmButton","warmButton","closeButton","abandonButton"};string[] labels={"Navigation","Ready / confirm","Details / options","Back / close","Abandon match"};
            for(int row=0;row<5;row++)
            {
                var original=Field(fields[row]);GUI.Label(new Rect(35,112+row*62,185,40),labels[row],text);
                if(original.normal.background==original.hover.background || original.hover.background==original.active.background)throw new Exception("Indistinct button states");
                for(int x=0;x<6;x++)
                {
                    var style=x==4?(GUIStyle)Call("SelectedActionStyle",original):new GUIStyle(original);
                    if(x==1)style.normal=original.hover;if(x==2)style.normal=original.focused;if(x==3)style.normal=original.active;
                    if(x==5){style=new GUIStyle(((GUISkin)typeof(FusionLauncher).GetField("hudSkin",Hidden).GetValue(launcher)).button);GUI.enabled=false;}
                    GUI.Box(new Rect(220+x*165,108+row*62,145,42),row==0?"Speech history":row==1?"Ready":row==2?"View details":row==3?"Close":"Leave",style);GUI.enabled=true;
                }
            }
            GUI.color=new Color(.12f,.16f,.19f);GUI.DrawTexture(new Rect(25,430,1230,250),Texture2D.whiteTexture);GUI.color=Color.white;
            GUI.Label(new Rect(40,445,1100,30),"PRE-GAME: text only / normal, hover, focus, pressed",new GUIStyle(text){normal={textColor=Color.white}});
            string[] ids={"create-room","lobby-ready","microphone-select","lobby-cancel-ready"};
            for(int row=0;row<4;row++)
            {
                var original=(GUIStyle)Call("PregameButtonStyle",ids[row],true);
                foreach(var state in new[]{original.normal,original.hover,original.focused,original.active})if(state.background!=null)throw new Exception("Pregame surface introduced");
                for(int x=0;x<4;x++)
                {
                    var style=new GUIStyle(original);style.normal=x==1?original.hover:x==2?original.focused:x==3?original.active:original.normal;
                    GUI.Box(new Rect(40+x*300,482+row*45,285,40),row==0?"Create room / Host":row==1?"Ready / start campaign":row==2?"Change microphone":"Cancel Ready",style);
                }
            }
            draws++;
        }
        catch(Exception e){File.WriteAllText(Path.Combine(folder,"FAIL.txt"),e.ToString());done=true;Application.Quit(1);}
    }
}
