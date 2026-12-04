using UnityEngine;

public partial class FusionLauncher
{
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private bool pregameDiagnostics;
#endif
    private void DrawPregameDiagnostics()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (ActionButton(pregameDiagnostics ? "Tanılamayı Kapat" : "Geliştirici", "setup-diagnostics"))
            pregameDiagnostics = !pregameDiagnostics;
        if (!pregameDiagnostics) return;
        // Local connection/readiness only; no evaluator records, host ledgers or opponent data.
        // Separate scrollable overlay avoids growing the bottom-left menu beyond the viewport.
        GUILayout.Label("Geliştirici ayrıntıları sağda açık", pregameLabel);
#endif
    }
    private void DrawSetupDiagnosticOverlay()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (!pregameDiagnostics) return;
        Card(new Rect(610, 150, 640, 440));
        GUILayout.Label("Geliştirici Tanılaması", heading);
        GUILayout.Label(RallyBuildInfo.Label, caption);
        debugScroll = GUILayout.BeginScrollView(debugScroll);
        GUILayout.Label(status);
        if (!string.IsNullOrEmpty(error)) GUILayout.Label(error);
        if (match != null && match.IsUsable) GUILayout.Label("AI: " + match.AIState.ToString());
        rallyMicrophone?.DrawStatus(false);
        GUILayout.EndScrollView(); GUILayout.EndArea();
#endif
    }
}
