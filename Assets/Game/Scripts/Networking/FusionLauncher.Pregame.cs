using UnityEngine;

public partial class FusionLauncher
{
    private GUIStyle pregameHeading, pregameLabel, pregameSurface;
    private Rect pregameContentRect;
    public static Rect PregameViewport(int width, int height)
    {
        float scale = HudScale(width,height);
        float offsetX = (width / scale - HudWidth) / 2;
        float offsetY = (height / scale - HudHeight) / 2;
        return new Rect(28-offsetX,26-offsetY,Mathf.Min(538,width/scale-56),height/scale-52);
    }
    private bool IsPregameUI => completedMatch == null && (match == null || !match.IsUsable ||
        (!match.CitiesGenerated && (match.Phase == MatchPhase.Lobby || match.Phase == MatchPhase.StartingCountdown)));
    private readonly System.Collections.Generic.Dictionary<int, GUIStyle> pregameActions = new System.Collections.Generic.Dictionary<int, GUIStyle>();
    private GUIStyle PregameButtonStyle(string id, bool enabled)
    {
        int tone = enabled ? ButtonTone(id) : 0;
        if (pregameActions.TryGetValue(tone, out var style)) return style;
        Color color = tone == 1 ? new Color32(135,205,250,255) : tone == 2 ? new Color32(127,227,192,255) :
            tone == 3 ? new Color32(255,194,137,255) : tone >= 4 ? new Color32(255,157,162,255) : new Color32(190,197,201,255);
        // IMGUI text is converted by the linear-color player; keep the intended pastel luminance.
        color = color.gamma;
        style = new GUIStyle(hudSkin.button) { alignment = TextAnchor.MiddleLeft, fontSize = 22,
            fontStyle = tone == 5 ? FontStyle.Bold : FontStyle.Normal,
            padding = new RectOffset(0, 14, 8, 8), border = new RectOffset() };
        foreach (var state in new[] { style.normal, style.hover, style.active, style.focused,
            style.onNormal, style.onHover, style.onActive, style.onFocused })
        { state.background = null; state.textColor = color; }
        style.hover.textColor = style.focused.textColor = Color.Lerp(color, Color.white, .6f);
        style.active.textColor = Color.Lerp(color, Color.white, .25f);
        pregameActions.Add(tone, style); return style;
    }
    private void BeginPregame()
    {
        if (pregameHeading == null)
        {
            pregameHeading = new GUIStyle(heading) { fontSize = 28, normal = { textColor = Color.white } };
            pregameLabel = new GUIStyle(muted) { fontSize = 15, normal = { textColor = Color.white } };
            pregameSurface = new GUIStyle(cardStyle) {
                normal = { background = ThemeTexture(new Color(0,0,0,.38f),new Color(0,0,0,.38f),0) } };
        }
        // Natural content height sits above a constant bottom margin at the actual viewport edge.
        // This also anchors short lobby/countdown content, rather than leaving empty space below it.
        GUILayout.BeginArea(PregameViewport(Screen.width,Screen.height));
        GUILayout.FlexibleSpace();
        GUILayout.BeginVertical(pregameSurface);
    }
    private void EndPregame()
    {
        GUILayout.EndVertical();
        if (Event.current.type == EventType.Repaint)
        {
            pregameContentRect = GUILayoutUtility.GetLastRect();
            pregameContentRect.position += PregameViewport(Screen.width,Screen.height).position;
        }
        GUILayout.EndArea();
    }
}
