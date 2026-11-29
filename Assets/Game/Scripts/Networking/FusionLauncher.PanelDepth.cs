using UnityEngine;

public partial class FusionLauncher
{
    private GUIStyle panelShadowSoft, panelShadowContact, panelRaisedEdge;
    public static bool UsesRaisedSurface(Rect rect) => rect == HudCityCard || rect == HudRoleCard ||
        rect == HudTimerCard || rect == HudCityProfile || rect == HudOverall;
    private void EnsurePanelDepth()
    {
        if (panelShadowSoft != null) return;
        panelShadowSoft = DepthStyle(DepthTexture(7, .055f, false), 16);
        panelShadowContact = DepthStyle(DepthTexture(3, .085f, false), 12);
        panelRaisedEdge = DepthStyle(DepthTexture(0, 0, true), 9);
    }
    private static GUIStyle DepthStyle(Texture2D texture, int border) => new GUIStyle {
        border = new RectOffset(border, border, border, border), normal = { background = texture } };
    private Texture2D DepthTexture(int blur, float opacity, bool edge)
    {
        int size = 2 * (PanelRadius + blur + 2);
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) {
            hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            Color sum = Color.clear;
            for (int sy = 0; sy < 4; sy++) for (int sx = 0; sx < 4; sx++)
            {
                var q = new Vector2(Mathf.Abs(x + (sx + .5f) / 4 - size / 2f), Mathf.Abs(y + (sy + .5f) / 4 - size / 2f)) - Vector2.one * 2;
                float distance = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - PanelRadius;
                Color sample;
                if (edge)
                {
                    // A narrow light upper edge and muted lower edge, never a glossy surface gradient.
                    sample = Color.Lerp(new Color(.64f,.70f,.71f,.38f), new Color(1,1,1,.9f), y / (float)(size-1));
                    sample.a *= distance <= 0 && distance >= -1.2f ? 1 : 0;
                }
                else
                {
                    float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.Max(0, distance) / blur);
                    sample = new Color(.12f,.18f,.22f,opacity * fade);
                }
                sum += new Color(sample.r * sample.a, sample.g * sample.a, sample.b * sample.a, sample.a) / 16;
            }
            pixels[y * size + x] = sum.a > 0 ? new Color(sum.r/sum.a,sum.g/sum.a,sum.b/sum.a,sum.a) : Color.clear;
        }
        texture.SetPixels(pixels); texture.Apply(false,true); themeTextures.Add(texture); return texture;
    }
    private void DrawRaisedSurface(Rect rect)
    {
        EnsurePanelDepth();
        panelShadowSoft.Draw(new Rect(rect.x-7,rect.y-3,rect.width+14,rect.height+14),GUIContent.none,false,false,false,false);
        panelShadowContact.Draw(new Rect(rect.x-3,rect.y-1,rect.width+6,rect.height+6),GUIContent.none,false,false,false,false);
        (rect == HudOverall ? secondarySurface : panelSurface).Draw(rect,GUIContent.none,false,false,false,false);
        panelRaisedEdge.Draw(rect,GUIContent.none,false,false,false,false);
    }
}
