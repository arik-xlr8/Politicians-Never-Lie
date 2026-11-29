using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Fusion;
using UnityEngine;

public sealed class DeploymentSmokeProbe:MonoBehaviour
{
    static string Arg(string name){var a=Environment.GetCommandLineArgs();int i=Array.IndexOf(a,name);return i<0?null:a[i+1];}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Arg("-deploymentTest")!=null)new GameObject("REMOVABLE DEPLOYMENT PROBE").AddComponent<DeploymentSmokeProbe>();}
    IEnumerator Start()
    {
        yield return null;Application.runInBackground=true;
        string mode=Arg("-deploymentTest"),output=Arg("-deploymentOutput");Directory.CreateDirectory(output);
        var launcher=FindFirstObjectByType<FusionLauncher>();var local=launcher.GetComponent<LocalDeployment>();
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        typeof(FusionLauncher).GetField("playerName",flags).SetValue(launcher,"Çağrı İpek");
        ScreenCapture.CaptureScreenshot(Path.Combine(output,"preparing.png"));
        var ready=local.Ensure(mode=="host");float began=Time.realtimeSinceStartup;
        while(!ready.IsCompleted&&Time.realtimeSinceStartup-began<315)yield return null;
        if(!ready.IsCompleted||!ready.Result){File.WriteAllText(Path.Combine(output,"result.txt"),"FAIL "+local.Message);Application.Quit(1);yield break;}
        if(mode=="host"){
            typeof(FusionLauncher).GetField("roomName",flags).SetValue(launcher,"Deploy-"+Guid.NewGuid().ToString("N").Substring(0,10));
            typeof(FusionLauncher).GetMethod("StartConnection",flags).Invoke(launcher,new object[]{GameMode.Host});
            began=Time.realtimeSinceStartup;
            while(launcher.ActiveMatch==null&&Time.realtimeSinceStartup-began<35)yield return null;
            if(launcher.ActiveMatch==null){File.WriteAllText(Path.Combine(output,"result.txt"),"FAIL Fusion host did not connect after services");Application.Quit(1);yield break;}
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(output,"ready.png"));yield return new WaitForSeconds(2);
        if(mode=="host"){
            typeof(FusionLauncher).GetMethod("LeaveSession",flags).Invoke(launcher,null);
            began=Time.realtimeSinceStartup;
            while((typeof(FusionLauncher).GetField("runner",flags).GetValue(launcher)!=null||(bool)typeof(FusionLauncher).GetField("stopping",flags).GetValue(launcher))&&Time.realtimeSinceStartup-began<15)yield return null;
            if(typeof(FusionLauncher).GetField("runner",flags).GetValue(launcher)!=null||(bool)typeof(FusionLauncher).GetField("stopping",flags).GetValue(launcher)){File.WriteAllText(Path.Combine(output,"result.txt"),"FAIL old runner not cleaned");Application.Quit(1);yield break;}
            typeof(FusionLauncher).GetField("roomName",flags).SetValue(launcher,"Restart-"+Guid.NewGuid().ToString("N").Substring(0,10));
            typeof(FusionLauncher).GetMethod("StartConnection",flags).Invoke(launcher,new object[]{GameMode.Host});
            began=Time.realtimeSinceStartup;
            while(launcher.ActiveMatch==null&&Time.realtimeSinceStartup-began<35)yield return null;
            if(launcher.ActiveMatch==null){File.WriteAllText(Path.Combine(output,"result.txt"),"FAIL second lobby");Application.Quit(1);yield break;}
            ScreenCapture.CaptureScreenshot(Path.Combine(output,"restarted.png"));yield return new WaitForSeconds(2);
        }
        File.WriteAllText(Path.Combine(output,"result.txt"),"PASS "+mode+" packaged readiness; Unicode name; "+(mode=="host"?"real Fusion lobby":"Client preparation only")+"; "+Screen.width+"x"+Screen.height);
        if(mode=="host")File.AppendAllText(Path.Combine(output,"result.txt"),"; LeaveSession cleaned runner; second room connected in same game process");
        Application.Quit();
    }
}
