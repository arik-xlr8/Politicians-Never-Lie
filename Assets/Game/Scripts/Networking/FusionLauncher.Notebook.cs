using System.Linq;
using UnityEngine;

public partial class FusionLauncher
{
    private Texture2D notebookRing;
    private string detailTitle, detailText;
    private Vector2 detailScroll;
    private bool DetailOpen => detailTitle != null;
    public static Rect DetailRect => new Rect(210, 104, 860, 490);
    private void OpenSpeechDetail(bool transcript)
    {
        var view = HistoryView(SelectedHistorySpeech(historyOrdinal));
        if (!IsOwnView(view, runner.LocalPlayer.PlayerId)) return;
        detailTitle = CityLabel(historyCity) + " / " + (historyCounter ? "Counterpropaganda " : "Stage speech ") + (historyOrdinal + 1);
        detailText = SpeechDetailText(view, transcript);
        detailScroll = Vector2.zero;
        ReleaseGameplayInput(); GUIUtility.keyboardControl = 0;
    }
    public static string SpeechDetailText(RallyEvaluationView view, bool transcript)
    {
        return transcript ? (view.partialTranscript ? "PARTIAL TRANSCRIPT / TURN SKIPPED\n\n" : "COMPLETE CONFIRMED TRANSCRIPT\n\n") +
            (string.IsNullOrEmpty(view.text) ? "No recognized words available." : view.text) :
            (view.summary ?? "No explanation available.") + "\n\n" + string.Join("\n\n", Enumerable.Range(0, 6).Select(i =>
                Axes[i] + ": " + (view.reasons != null && view.reasons.Length == 6 ? view.reasons[i] : "Not available")));
    }
    private void CloseDetail()
    {
        if(DetailOpen)PresentationAudio.Instance?.UI(3);
        detailTitle = detailText = null; detailScroll = Vector2.zero;
        uiToggleFrame = Time.frameCount; ReleaseGameplayInput(); GUIUtility.keyboardControl = 0;
    }
    private void DrawNotebook()
    {
        Surface(new Rect(HudContent.x + 4, HudContent.y + 5, HudContent.width - 4, HudContent.height));
        Surface(HudContent);
        if (notebookRing == null)
        {
            notebookRing = new Texture2D(48,24,TextureFormat.RGBA32,false) { hideFlags=HideFlags.HideAndDontSave,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp };
            var pixels=new Color[48*24];
            for(int y=0;y<24;y++)for(int x=0;x<48;x++)
            {
                float d=Mathf.Sqrt(Mathf.Pow((x-23.5f)/22,2)+Mathf.Pow((y-11.5f)/10,2));
                pixels[y*48+x]=d>.74f&&d<1 ? (y>12?new Color(.76f,.82f,.86f):new Color(.30f,.38f,.44f)):Color.clear;
            }
            notebookRing.SetPixels(pixels);notebookRing.Apply(false,true);themeTextures.Add(notebookRing);
        }
        for (int i = 0; i < 9; i++)
        {
            float y = HudContent.y + 28 + i * 48;
            GUI.DrawTexture(new Rect(HudContent.x - 5, y, 32, 16), notebookRing);
        }
        GUI.color = Color.white;
        GUILayout.BeginArea(new Rect(HudContent.x + 38, HudContent.y + 14, HudContent.width - 58, HudContent.height - 28));
    }
    private void DrawDetailModal()
    {
        GUI.enabled = true;
        GUI.color = new Color(0, 0, 0, .38f);
        GUI.DrawTexture(new Rect(0, 0, HudWidth, HudHeight), Texture2D.whiteTexture);
        GUI.color = Color.white;
        Card(DetailRect);
        GUILayout.BeginHorizontal(); GUILayout.Label(detailTitle, heading); GUILayout.FlexibleSpace();
        bool close = GUILayout.Button("X", ButtonStyle("close-detail", true, false), GUILayout.Width(40), GUILayout.Height(36));
        GUILayout.EndHorizontal(); GUILayout.Space(12);
        detailScroll = GUILayout.BeginScrollView(detailScroll);
        GUILayout.Label(detailText); GUILayout.EndScrollView();
        GUILayout.EndArea();
        if (close) CloseDetail();
        // Consume pointer/key events so covered controls cannot receive them.
        if (Event.current.isMouse || Event.current.isKey) Event.current.Use();
    }
}
