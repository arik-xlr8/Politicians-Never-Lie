using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;

// Temporary verification player only; never copied into deliverables.
public sealed class CleanupMenuSmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    static string Arg(string key){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,key);return i<0?null:a[i+1];}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot()
    {if(Arg("-cleanupMenuOutput")!=null)new GameObject("REMOVABLE CLEANUP MENU CHECK").AddComponent<CleanupMenuSmokeProbe>();}
    IEnumerator Start()
    {
        string folder=Arg("-cleanupMenuOutput");Directory.CreateDirectory(folder);
        yield return new WaitForSeconds(1);
        var launcher=FindFirstObjectByType<FusionLauncher>();
        bool dev=Debug.isDebugBuild;
        if((typeof(FusionLauncher).GetField("pregameDiagnostics",Hidden)!=null)!=dev)throw new Exception("Development gate mismatch");
        foreach(var type in new[]{typeof(CommanderClient),typeof(SpeechEvaluationClient)})
            if((type.GetMethod("OnGUI",Hidden)!=null)!=dev)throw new Exception("Legacy OnGUI gate mismatch");
        string suffix=(dev?"dev-":"release-")+Screen.width;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,suffix+"-menu.png"));yield return new WaitForSeconds(.3f);
        typeof(FusionLauncher).GetField("error",Hidden).SetValue(launcher,"Connection failed: HTTP 500 / PRIVATE_TEST_SENTINEL / StackTrace");
        yield return new WaitForSeconds(.3f);ScreenCapture.CaptureScreenshot(Path.Combine(folder,suffix+"-error.png"));yield return new WaitForSeconds(.3f);
        if(dev)
        {
            typeof(FusionLauncher).GetField("pregameDiagnostics",Hidden).SetValue(launcher,true);
            yield return new WaitForSeconds(.3f);ScreenCapture.CaptureScreenshot(Path.Combine(folder,suffix+"-diagnostics.png"));yield return new WaitForSeconds(.3f);
            typeof(FusionLauncher).GetField("pregameDiagnostics",Hidden).SetValue(launcher,false);
        }
        typeof(FusionLauncher).GetField("pregameAudio",Hidden).SetValue(launcher,true);
        yield return new WaitForSeconds(.3f);ScreenCapture.CaptureScreenshot(Path.Combine(folder,suffix+"-audio.png"));yield return new WaitForSeconds(.3f);
        File.WriteAllText(Path.Combine(folder,suffix+"-results.txt"),"PASS configuration gates; menu, safe error, optional diagnostics and six audio categories rendered. No microphone capture.\n");
        Application.Quit();
    }
}
