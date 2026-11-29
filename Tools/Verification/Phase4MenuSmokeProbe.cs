using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

public sealed class Phase4MenuSmokeProbe:MonoBehaviour
{
    static string Arg(string key){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,key);return i<0?null:a[i+1];}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot()
    {if(Arg("-audioMenuOutput")!=null)new GameObject("REMOVABLE AUDIO MENU").AddComponent<Phase4MenuSmokeProbe>();}
    IEnumerator Start()
    {
        var folder=Arg("-audioMenuOutput");Directory.CreateDirectory(folder);yield return new WaitForSeconds(1);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,"menu-"+Screen.width+".png"));yield return new WaitForSeconds(.3f);
        var launcher=FindFirstObjectByType<FusionLauncher>();typeof(FusionLauncher).GetField("pregameAudio",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(launcher,true);
        yield return new WaitForSeconds(.3f);ScreenCapture.CaptureScreenshot(Path.Combine(folder,"audio-"+Screen.width+".png"));yield return new WaitForSeconds(.3f);
        Application.Quit();
    }
}
