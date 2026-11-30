using System;
using System.Linq;
using Fusion;
using UnityEngine;

public enum RallyHudPanel { None, Overall, SpeechResults, Economy, CitySummary, Audio, Assistant }

// Local presentation only. Reads public match state and owner-targeted display data.
// Never reads the host evaluator records, audience allegiances or vote snapshots.
public partial class FusionLauncher
{
    private RallyHudPanel selectedPanel;
    private bool showDebug;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
    private readonly RallyFrameDiagnostics frameDiagnostics = new RallyFrameDiagnostics();
    private bool diagnosticsVisibleLastFrame, showVerboseDiagnostics;
#endif
    private Vector2 panelScroll, debugScroll;
    private int historyCity = -1, historyOrdinal;
    private bool historyCounter;
    private MatchPhase? uiPhase;
    private GUISkin hudSkin;
    private GUIStyle heading, caption, muted, timerStyle, cardStyle, footerStyle;
    public static readonly Color Ink = new Color32(0x26, 0x34, 0x3C, 255);
    public static readonly Color Accent = new Color32(0x43, 0x67, 0x7A, 255);
    public static readonly Color PanelColor = Color.white;
    public static readonly Color MutedInk = new Color32(0x56, 0x6A, 0x73, 255);
    public static readonly Color MainBackground = new Color32(0xF6, 0xF7, 0xF4, 255);
    public static readonly Color SecondaryPanel = new Color32(0xE6, 0xEC, 0xEA, 255);
    public static readonly Color PrimaryAccent = new Color32(0x6F, 0x91, 0xA3, 255);
    public static readonly Color BorderColor = new Color32(0xDE, 0xE5, 0xE2, 255);
    public const int PanelRadius = 8, ControlRadius = 6;
    private GUIStyle panelSurface, secondarySurface, panelShadow, selectedButton;
    private GUIStyle primaryButton, confirmButton, warmButton, closeButton, abandonButton, cityHeading, headerPadding, roleHeading, headerNameStyle;
    private Texture2D clockIcon;
    public static readonly Color CityBlue = new Color32(0x28, 0x79, 0xAC, 255);
    public static readonly Color[] BlueButtonColors = { new Color32(0x32, 0x7B, 0xAD, 255), new Color32(0x28, 0x6A, 0x98, 255), new Color32(0x23, 0x5B, 0x84, 255) };
    public static readonly Color[] TealButtonColors = { new Color32(0x24, 0x7F, 0x70, 255), new Color32(0x1E, 0x6E, 0x61, 255), new Color32(0x19, 0x5D, 0x52, 255) };
    public static readonly Color[] CoralButtonColors = { new Color32(0xF0, 0xAA, 0x91, 255), new Color32(0xED, 0x99, 0x7D, 255), new Color32(0xE5, 0x8B, 0x6D, 255) };
    public static readonly Color[] CloseButtonColors = { new Color32(0xB4, 0x4D, 0x53, 255), new Color32(0x9E, 0x40, 0x48, 255), new Color32(0x88, 0x34, 0x3D, 255) };
    private GUIStyle overallText, overallNote;
    private GUIStyle[] ideologyText, ideologyCompact, ideologyNotes, panelHeadings;
    private GUIStyle phaseCaption, readyText, warningText, warningCaption, warningNote, blueCaption, greenCaption, goldCaption;
    // Presentation-only identities, in the same order as the six authoritative axes.
    private static readonly Color32[] IdeologyPalette = {
        new Color32(0xAC, 0x3F, 0x4D, 255), new Color32(0x88, 0x62, 0x1F, 255),
        new Color32(0x28, 0x6D, 0x9E, 255), new Color32(0xA4, 0x53, 0x27, 255),
        new Color32(0x17, 0x76, 0x6B, 255), new Color32(0x75, 0x53, 0x8E, 255) };
    public static Color IdeologyColor(int axis) => IdeologyPalette[axis];
    public static readonly Color RoleGreen = new Color32(0x17, 0x76, 0x6B, 255);
    public static readonly Color RoleBlue = new Color32(0x28, 0x6D, 0x9E, 255);
    public static readonly Color WarmAmber = new Color32(0x94, 0x65, 0x15, 255);
    public static readonly Color WarningRed = new Color32(0xA5, 0x41, 0x49, 255);
    public static Color RoleTextColor(bool speechPhase, bool speaker) => !speechPhase ? Ink : speaker ? RoleGreen : RoleBlue;
    public static Color PhaseTextColor(MatchPhase phase, bool invalid, bool ready)
    {
        if (phase == MatchPhase.Cancelled || (invalid && (phase == MatchPhase.RoleTransition || phase == MatchPhase.AwaitingFinalEvaluation))) return WarningRed;
        switch (phase)
        {
            case MatchPhase.CityPreparation: case MatchPhase.RallyComplete: return WarmAmber;
            case MatchPhase.RallySpeech: case MatchPhase.CityReadyCountdown: return RoleGreen;
            case MatchPhase.AwaitingFinalEvaluation: case MatchPhase.RoleTransition: return RoleBlue;
            case MatchPhase.WaitingForBothPlayersReady: return ready ? RoleGreen : MutedInk;
            default: return MutedInk;
        }
    }
    private Texture2D loadingBackground;
    private readonly System.Collections.Generic.List<Texture2D> themeTextures = new System.Collections.Generic.List<Texture2D>();
    public const float HudWidth = 1280, HudHeight = 720;
    public static Rect HudHeader => new Rect(24, 20, 1232, 90);
    // Independent city/role cards, private local credits and the compact timer.
    public static Rect HudCityCard => new Rect(24, 20, 270, 90);
    public static Rect HudRoleCard => new Rect(310, 20, 380, 90);
    public static Rect HudTimerCard => new Rect(1108, 20, 148, 102);
    public static Rect HudCreditsCard => new Rect(932, 20, 160, 102);
    public static Rect HudAssistantButton => new Rect(706, 36, 210, 58);
    public static Rect TimerHeadingRect => new Rect(HudTimerCard.x + 10, HudTimerCard.y + 8, 128, 34);
    public static Rect TimerDigitsRect => new Rect(HudTimerCard.x + 47, HudTimerCard.y + 48, 86, 40);
    public static Rect TimerClockRect => new Rect(TimerDigitsRect.x - 32, TimerDigitsRect.center.y - 12, 24, 24);
    public static Rect HudCityProfile => new Rect(24, 128, 270, 310);
    public static Rect HudOverall => new Rect(24, 450, 270, 156);
    public static Rect HudContent => new Rect(310, 128, 946, 466);
    public static Rect HudFooter => new Rect(24, 614, 1232, 86);
    public static float HudScale(int width, int height) => Mathf.Min(width / HudWidth, height / HudHeight);
    public static bool IsOwnView(RallyEvaluationView view, int localPlayerId) => view != null && view.player == localPlayerId;

    private void SelectPanel(RallyHudPanel panel)
    {
        if (selectedPanel == RallyHudPanel.Assistant && panel != RallyHudPanel.Assistant && match != null) match.CancelAssistant();
        if (phoneMenuOpen || phoneOpenRequested) ClosePhoneMenu(false);
        ReleaseGameplayInput();
        detailTitle = detailText = null;
        selectedPanel = panel; showDebug = false; panelScroll = Vector2.zero;
        GUIUtility.keyboardControl = 0;
    }
    private void TogglePanel(RallyHudPanel panel) => SelectPanel(selectedPanel == panel ? RallyHudPanel.None : panel);
    private string PlayerLabel(PlayerRef player) => player == PlayerRef.None ? "Waiting for player" :
        (match != null && match.IsUsable ? match.DisplayLabelFor(player) : "Name pending") +
        (runner != null && player == runner.LocalPlayer ? " (you)" : "");
    private string CityLabel(int index) => match != null && match.IsUsable && match.CitiesGenerated && index >= 0 && index < 5 ?
        MatchCityGenerator.CityName(match.Cities[index].CityId) : "City selection pending";
    private static string Brief(string text, int limit = 100) => string.IsNullOrWhiteSpace(text) ? "" :
        text.Length <= limit ? text : text.Substring(0, limit - 1) + "…";

    public static string PhaseLabel(MatchPhase phase)
    {
        switch (phase)
        {
            case MatchPhase.Lobby: return "Lobby";
            case MatchPhase.StartingCountdown: return "Match starting";
            case MatchPhase.CityPreparation: return "Preparation";
            case MatchPhase.RallySpeech: return "Live rally";
            case MatchPhase.AwaitingFinalEvaluation: return "Waiting for evaluation";
            case MatchPhase.RoleTransition: return "Review your speech";
            case MatchPhase.RallyComplete: return "City summary";
            case MatchPhase.WaitingForBothPlayersReady: return "Ready for next city";
            case MatchPhase.CityReadyCountdown: return "Next city countdown";
            case MatchPhase.ElectionNightPending: return "Seçim gecesi hazırlanıyor";
            case MatchPhase.ElectionCounting: return "Live vote count";
            case MatchPhase.RunoffSpeech: return "Runoff speech";
            case MatchPhase.RunoffEvaluation: return "Konuşma değerlendiriliyor";
            case MatchPhase.CityResultDisplay: return "City winner";
            case MatchPhase.ElectionNightComplete: return "Election complete";
            case MatchPhase.VictoryAnnouncement: return "Match winner";
            case MatchPhase.BalconySpeech: return "Balcony speech";
            case MatchPhase.WarehouseFinalPending: return "Finale hazırlanılıyor";
            case MatchPhase.WarehouseInteraction: return "Warehouse finale";
            case MatchPhase.WarehouseAction: return "Theatrical finale";
            case MatchPhase.MatchComplete: return "Match complete";
            case MatchPhase.PhoneSpendingPending: return "Telefonlar hazırlanıyor";
            case MatchPhase.PhoneSpending: return "Private phone time";
            case MatchPhase.CityResultPending: return "Result pending";
            default: return "Match cancelled";
        }
    }
    private void EnsureHudStyles()
    {
        if (hudSkin != null) return;
        hudSkin = Instantiate(GUI.skin);
        hudSkin.label.fontSize = 16; hudSkin.label.wordWrap = true; hudSkin.label.richText = false;
        hudSkin.label.normal.textColor = Ink;
        foreach (var state in new[] { hudSkin.toggle.normal, hudSkin.toggle.hover, hudSkin.toggle.focused, hudSkin.toggle.active,
            hudSkin.toggle.onNormal, hudSkin.toggle.onHover, hudSkin.toggle.onFocused, hudSkin.toggle.onActive }) state.textColor = Ink;
        hudSkin.button.fontSize = 15; hudSkin.button.wordWrap = true; hudSkin.button.richText = false;
        hudSkin.button.padding = new RectOffset(14, 14, 8, 8);
        hudSkin.button.margin = new RectOffset(0, 8, 2, 2);
        var neutral = ThemeTexture(SecondaryPanel, BorderColor, ControlRadius);
        var hover = ThemeTexture(new Color32(0xEF, 0xF4, 0xF6, 255), PrimaryAccent, ControlRadius);
        var pressed = ThemeTexture(new Color32(0xDC, 0xE7, 0xEB, 255), PrimaryAccent, ControlRadius);
        var field = ThemeTexture(PanelColor, BorderColor, ControlRadius);
        ThemeControl(hudSkin.button, neutral, hover, pressed);
        selectedButton = new GUIStyle(hudSkin.button);
        ThemeControl(selectedButton, pressed, hover, pressed);
        primaryButton = ColoredButton(BlueButtonColors, Color.white);
        confirmButton = ColoredButton(TealButtonColors, Color.white);
        warmButton = ColoredButton(CoralButtonColors, Ink);
        closeButton = ColoredButton(CloseButtonColors, Color.white);
        abandonButton = new GUIStyle(closeButton) { fontStyle = FontStyle.Bold };
        hudSkin.textField.fontSize = 18; hudSkin.textField.padding = new RectOffset(10, 10, 8, 8);
        hudSkin.textField.richText = false;
        ThemeControl(hudSkin.textField, field, hover, pressed);
        hudSkin.settings.cursorColor = Ink; hudSkin.settings.selectionColor = new Color32(0xC7, 0xD9, 0xE2, 255);
        ThemeControl(hudSkin.verticalScrollbar, neutral, neutral, neutral);
        ThemeControl(hudSkin.verticalScrollbarThumb, pressed, hover, pressed);
        ThemeControl(hudSkin.horizontalScrollbar, neutral, neutral, neutral);
        ThemeControl(hudSkin.horizontalScrollbarThumb, pressed, hover, pressed);
        panelSurface = SurfaceStyle(PanelColor, BorderColor);
        secondarySurface = SurfaceStyle(MainBackground, BorderColor);
        var shadow = new Color(.15f, .20f, .23f, .08f);
        panelShadow = SurfaceStyle(shadow, shadow);
        heading = new GUIStyle(hudSkin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
        cityHeading = new GUIStyle(heading) { normal = { textColor = CityBlue } };
        roleHeading = new GUIStyle(hudSkin.label) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = false };
        headerPadding = new GUIStyle { padding = new RectOffset(18, 18, 12, 10) };
        caption = new GUIStyle(hudSkin.label) { fontSize = 14, fontStyle = FontStyle.Bold, normal = { textColor = Accent } };
        muted = new GUIStyle(hudSkin.label) { fontSize = 14, normal = { textColor = MutedInk } };
        headerNameStyle = new GUIStyle(muted) { wordWrap = false };
        overallText = new GUIStyle(hudSkin.label) { fontSize = 13, wordWrap = false, padding = new RectOffset() };
        overallNote = new GUIStyle(overallText) { fontSize = 12, normal = { textColor = MutedInk } };
        timerStyle = new GUIStyle(heading) { fontSize = 32, alignment = TextAnchor.MiddleRight, wordWrap = false, padding = new RectOffset() };
        phaseCaption = new GUIStyle(caption) { fontSize = 13, wordWrap = true, alignment = TextAnchor.MiddleCenter, padding = new RectOffset() };
        ideologyText = Enumerable.Range(0, 6).Select(i => TextColorStyle(hudSkin.label, IdeologyColor(i))).ToArray();
        ideologyCompact = Enumerable.Range(0, 6).Select(i => TextColorStyle(overallText, IdeologyColor(i))).ToArray();
        ideologyNotes = Enumerable.Range(0, 6).Select(i => TextColorStyle(muted, IdeologyColor(i))).ToArray();
        readyText = TextColorStyle(hudSkin.label, RoleGreen); warningText = TextColorStyle(hudSkin.label, WarningRed);
        warningNote = TextColorStyle(muted, WarningRed); warningCaption = TextColorStyle(caption, WarningRed); blueCaption = TextColorStyle(caption, RoleBlue);
        greenCaption = TextColorStyle(caption, RoleGreen); goldCaption = TextColorStyle(caption, WarmAmber);
        panelHeadings = new[] { heading, TextColorStyle(heading, RoleBlue), TextColorStyle(heading, RoleBlue),
            TextColorStyle(heading, RoleGreen), TextColorStyle(heading, WarmAmber), TextColorStyle(heading, RoleBlue) };
        clockIcon = CreateClockIcon();
        cardStyle = new GUIStyle { padding = new RectOffset(22, 22, 16, 16) };
        footerStyle = new GUIStyle { padding = new RectOffset(16, 16, 6, 6) };
        loadingBackground = Resources.Load<Texture2D>("load_screen");
    }
    private static GUIStyle TextColorStyle(GUIStyle original, Color color) => new GUIStyle(original) { normal = { textColor = color } };
    private GUIStyle ColoredButton(Color[] colors, Color text)
    {
        var style = new GUIStyle(hudSkin.button);
        ThemeControl(style, ThemeTexture(colors[0], colors[0], ControlRadius),
            ThemeTexture(colors[1], colors[1], ControlRadius), ThemeTexture(colors[2], colors[2], ControlRadius));
        foreach (var state in new[] { style.normal, style.hover, style.focused, style.active,
            style.onNormal, style.onHover, style.onFocused, style.onActive }) state.textColor = text;
        return style;
    }
    // Purpose is keyed by existing control IDs, never by localized display text.
    public static int ButtonTone(string id)
    {
        if (string.IsNullOrEmpty(id)) return 0;
        if (id == "leave-session" || id == "leave-connection") return 5;
        if (id.StartsWith("close-", StringComparison.Ordinal) || id == "phone-close" || id == "return-menu" || id == "lobby-cancel-ready" || id == "assistant-cancel" || id == "plan-reject" || id == "plan-back") return 4;
        if (id == "lobby-ready" || id == "city-ready" || id == "test-ack" || id == "plan-approve" || id.StartsWith("phone-buy-", StringComparison.Ordinal)) return 2;
        if (id == "create-room" || id == "join-room" || id == "panel-results" || id == "panel-economy" || id == "panel-summary" || id == "assistant-open" || id == "assistant-ask") return 1;
        if (id.StartsWith("history-", StringComparison.Ordinal) || id == "panel-overall" || id == "panel-debug" ||
            id == "end-speech" || id == "retry-ai" || id == "microphone-select" || id == "reset-performance" || id == "assistant-evidence") return 3;
        return 0;
    }
    private GUIStyle ButtonStyle(string id, bool enabled, bool selected)
    {
        if (IsPregameUI && selectedPanel != RallyHudPanel.Assistant) return PregameButtonStyle(id, enabled);
        if (!enabled) return hudSkin.button;
        GUIStyle style;
        switch (ButtonTone(id))
        {
            case 1: style = primaryButton; break;
            case 2: style = confirmButton; break;
            case 3: style = warmButton; break;
            case 4: style = closeButton; break;
            case 5: style = abandonButton; break;
            default: return selected ? selectedButton : hudSkin.button;
        }
        // The existing bullet marks selection; the selected fill also stays pressed.
        if (!selected) return style;
        return SelectedActionStyle(style);
    }
    private readonly System.Collections.Generic.Dictionary<GUIStyle, GUIStyle> selectedActions = new System.Collections.Generic.Dictionary<GUIStyle, GUIStyle>();
    private GUIStyle SelectedActionStyle(GUIStyle source)
    {
        if (!selectedActions.TryGetValue(source, out var style))
        {
            style = new GUIStyle(source) { fontStyle = FontStyle.Bold };
            style.normal = source.active; selectedActions.Add(source, style);
        }
        return style;
    }
    private Texture2D CreateClockIcon()
    {
        const int size = 48;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            var p = new Vector2(x + .5f - size / 2f, y + .5f - size / 2f);
            float ring = Mathf.Abs(p.magnitude - 19) - 1.5f;
            float hand = Mathf.Min(ClockHandDistance(p, new Vector2(0, 11)), ClockHandDistance(p, new Vector2(9, -5))) - 1.5f;
            var color = CityBlue; color.a = Mathf.Clamp01(.5f - Mathf.Min(ring, hand)); pixels[y * size + x] = color;
        }
        texture.SetPixels(pixels); texture.Apply(false, true); themeTextures.Add(texture); return texture;
    }
    private static float ClockHandDistance(Vector2 point, Vector2 end) =>
        (point - end * Mathf.Clamp01(Vector2.Dot(point, end) / end.sqrMagnitude)).magnitude;
    private GUIStyle SurfaceStyle(Color fill, Color border) => new GUIStyle
    {
        border = new RectOffset(PanelRadius + 1, PanelRadius + 1, PanelRadius + 1, PanelRadius + 1),
        normal = { background = ThemeTexture(fill, border, PanelRadius) }
    };
    // Small nine-sliced corners, generated once. No bitmap decoration or per-frame textures.
    private Texture2D ThemeTexture(Color fill, Color border, int radius)
    {
        int size = radius * 2 + 4;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        { hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
        var pixels = new Color[size * size];
        for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
        {
            Color sum = Color.clear; float alpha = 0;
            for (int sy = 0; sy < 4; sy++) for (int sx = 0; sx < 4; sx++)
            {
                var q = new Vector2(Mathf.Abs(x + (sx + .5f) / 4 - size / 2f), Mathf.Abs(y + (sy + .5f) / 4 - size / 2f)) - Vector2.one * (size / 2f - radius);
                float distance = new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - radius;
                Color sample = distance > 0 ? Color.clear : distance > -1 ? border : fill;
                sum.r += sample.r * sample.a; sum.g += sample.g * sample.a; sum.b += sample.b * sample.a; alpha += sample.a;
            }
            pixels[y * size + x] = alpha > 0 ? new Color(sum.r / alpha, sum.g / alpha, sum.b / alpha, alpha / 16) : Color.clear;
        }
        texture.SetPixels(pixels); texture.Apply(false, true); themeTextures.Add(texture); return texture;
    }
    private static void ThemeControl(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active)
    {
        style.border = new RectOffset(ControlRadius + 1, ControlRadius + 1, ControlRadius + 1, ControlRadius + 1);
        style.normal.background = style.onNormal.background = normal;
        style.hover.background = style.onHover.background = hover;
        style.focused.background = style.onFocused.background = hover;
        style.active.background = style.onActive.background = active;
        foreach (var state in new[] { style.normal, style.hover, style.focused, style.active,
            style.onNormal, style.onHover, style.onFocused, style.onActive }) state.textColor = Ink;
    }
    // Menus stay covered even before connecting. Active match phases never use this backdrop.
    public static bool ShowLoadingBackground(bool connecting, bool usableMatch, MatchPhase phase, bool citiesGenerated) =>
        !citiesGenerated && (!usableMatch || phase == MatchPhase.Lobby || phase == MatchPhase.StartingCountdown);
    private void DrawLoadingBackdrop()
    {
        bool usable = match != null && match.IsUsable && !locallyCancelled;
        if (!ShowLoadingBackground(connecting, usable, usable ? match.Phase : MatchPhase.Cancelled, usable && match.CitiesGenerated)) return;
        var rect = new Rect(0, 0, Screen.width, Screen.height);
        GUI.color = MainBackground; GUI.DrawTexture(rect, Texture2D.whiteTexture);
        if (loadingBackground != null)
        {
            // Aspect-preserving image; restrained veil supports pregame typography.
            GUI.color = Color.white; GUI.DrawTexture(rect, loadingBackground, ScaleMode.ScaleAndCrop);
        }
        GUI.color = new Color(0, 0, 0, .22f); GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
    private void Surface(Rect rect)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (UsesRaisedSurface(rect)) { DrawRaisedSurface(rect); return; }
        panelShadow.Draw(new Rect(rect.x, rect.y + 4, rect.width, rect.height), GUIContent.none, false, false, false, false);
        (rect == HudOverall ? secondarySurface : panelSurface).Draw(rect, GUIContent.none, false, false, false, false);
    }
    private void Card(Rect rect) { Surface(rect); GUILayout.BeginArea(rect, cardStyle); }
    private static GUIContent FittedContent(string text, GUIStyle style, float width)
    {
        if (style.CalcSize(new GUIContent(text)).x <= width) return new GUIContent(text, text);
        string shortText = text;
        while (shortText.Length > 0 && style.CalcSize(new GUIContent(shortText + "…")).x > width)
            shortText = shortText.Substring(0, shortText.Length - 1);
        return new GUIContent(shortText + "…", text);
    }
    private GUIContent OverallName(PlayerRef player, float width)
    {
        string label = "[" + (player == match.PlayerOne ? 1 : 2) + "] " + match.DisplayNameFor(player);
        var content = FittedContent(label, overallText, width);
        content.tooltip = PlayerLabel(player); return content;
    }
    private void DrawNameTooltip()
    {
        if (gameplayCaptured || string.IsNullOrEmpty(GUI.tooltip)) return;
        float width = Mathf.Min(510, muted.CalcSize(new GUIContent(GUI.tooltip)).x + 24);
        float height = muted.CalcHeight(new GUIContent(GUI.tooltip), width - 24) + 20;
        var mouse = Event.current.mousePosition;
        var rect = new Rect(Mathf.Clamp(mouse.x + 12, 12, HudWidth - width - 12), Mathf.Clamp(mouse.y + 20, 12, HudHeight - height - 12), width, height);
        Surface(rect); GUI.Label(new Rect(rect.x + 12, rect.y + 10, width - 24, height - 20), GUI.tooltip, muted);
    }
    public static Vector2 CompactButtonSize(GUIStyle style, string label, float minimumHeight = 36)
    {
        var size = style.CalcSize(new GUIContent(label));
        return new Vector2(Mathf.Ceil(size.x) + 2, Mathf.Max(minimumHeight, Mathf.Ceil(size.y)));
    }
    private bool ActionButton(string label, string id, bool enabled = true, float height = 36)
    {
        bool prior = GUI.enabled; GUI.enabled = prior && enabled && !gameplayCaptured && Time.frameCount > uiToggleFrame;
        GUI.SetNextControlName(id);
        var style = ButtonStyle(id, GUI.enabled, label.StartsWith("\u2022 ", StringComparison.Ordinal));
        var size = CompactButtonSize(style, label, height);
        bool clicked = GUILayout.Button(label, style, GUILayout.Width(size.x), GUILayout.Height(size.y));
        AudioButtonFeedback(id,clicked,GUI.enabled);
        GUI.enabled = prior; return clicked;
    }
    private void OnGUI()
    {
        // Tab belongs exclusively to the edge-triggered mode toggle, not IMGUI focus traversal.
        if (Event.current.isKey && Event.current.keyCode == KeyCode.Tab) Event.current.Use();
        EnsureHudStyles();
        var oldSkin = GUI.skin; var oldMatrix = GUI.matrix; var oldColor = GUI.color;
        bool oldEnabled = GUI.enabled;
        if (completedMatch == null) DrawLoadingBackdrop();
        float scale = HudScale(Screen.width, Screen.height);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - HudWidth * scale) / 2, (Screen.height - HudHeight * scale) / 2), Quaternion.identity, new Vector3(scale, scale, 1));
        GUI.skin = hudSkin; GUI.color = Color.white;
        try
        {
            if (completedMatch != null) { DrawCompletedMatch(); return; }
            if (locallyCancelled || match == null || !match.IsUsable) { DrawConnectionCard(); return; }
            if (uiPhase != match.Phase)
            {
                uiPhase = match.Phase;
                if (match.Phase == MatchPhase.RoleTransition)
                {
                    historyCity = match.CurrentCityIndex; historyOrdinal = match.CurrentSpeechIndex / 2;
                    historyCounter = runner.LocalPlayer != match.CurrentSpeaker;
                    SelectPanel(RallyHudPanel.SpeechResults);
                }
                if (match.Phase == MatchPhase.RallyComplete || match.Phase == MatchPhase.WaitingForBothPlayersReady ||
                    match.Phase == MatchPhase.CityReadyCountdown || match.Phase == MatchPhase.Cancelled || match.Phase == MatchPhase.ElectionNightPending || match.Phase == MatchPhase.ElectionCounting || match.InVictory)
                    SelectPanel(RallyHudPanel.None);
            }
            if (IsPregameUI) { if (selectedPanel == RallyHudPanel.Assistant) DrawAssistant(); else DrawLobbyCard(); return; }
            GUI.enabled = oldEnabled && !DetailOpen;
            DrawHudHeader(); DrawHudFooter(); DrawCityProfile(); DrawOverallBox();
            if (!gameplayCaptured && GUI.Button(HudAssistantButton, "AI Campaign\nAssistant", primaryButton)) TogglePanel(RallyHudPanel.Assistant);
            if (phoneMenuOpen) DrawPhoneMenu();
            else if (showDebug) DrawDebugPanel();
            else if (selectedPanel != RallyHudPanel.None) DrawSecondaryPanel();
            else if (match.Phase == MatchPhase.WarehouseInteraction && !gameplayCaptured) DrawWarehouseCard();
            else if (!match.InWarehouse && match.InVictory && !(match.InBalcony && gameplayCaptured)) DrawVictoryCard();
            else if (match.InElectionRoom && !gameplayCaptured) DrawElectionCard();
            else if (match.Phase == MatchPhase.Lobby) DrawLobbyCard();
            else if (match.Phase == MatchPhase.RallyComplete || match.Phase == MatchPhase.WaitingForBothPlayersReady ||
                match.Phase == MatchPhase.CityReadyCountdown || match.Phase == MatchPhase.ElectionNightPending) DrawCityGate();
            else if (match.Phase == MatchPhase.Cancelled)
            {
                Card(HudContent); GUILayout.Label("MATCH CANCELLED", warningCaption);
                GUILayout.Label("No winner has been decided.", heading);
                GUILayout.Label(PlayerStatusText.Cancellation(match.CancellationReason.ToString()));
                GUILayout.Label("Leave this session to create or join another room.", muted); GUILayout.EndArea();
            }
            if (gameplayCaptured) GUI.Label(new Rect(634, 348, 20, 24), "+");
            DrawNameTooltip();
            DrawWarehouseFade();
            if (DetailOpen) DrawDetailModal();
        }
        finally { GUI.skin = oldSkin; GUI.matrix = oldMatrix; GUI.color = oldColor; GUI.enabled = oldEnabled; }
    }

    private void DrawConnectionCard()
    {
        if(pregameAudio){DrawPregameAudio();return;}
        BeginPregame();
        GUILayout.Label("POLITICIANS NEVER LIE", pregameHeading);
        GUILayout.Label(locallyCancelled ? "Session ended" : "A campaign starts with two voices.", pregameLabel);
        if (deployment != null && deployment.Packaged)
        {
            GUILayout.Label(deployment.Message, pregameLabel);
            if (deployment.Failed && ActionButton("Tekrar dene", "retry-ai", !deployment.Busy)) deployment.Retry();
        }
        GUILayout.Space(12);
        if (!string.IsNullOrEmpty(error)) GUILayout.Label(PlayerStatusText.ConnectionError(error), pregameLabel);
        GUILayout.Label(connecting ? "Odaya bağlanılıyor..." : runner != null ? "Oda hazırlanıyor..." : "Oluşturmak veya katılmak için bir oda seçin.", pregameLabel);
        bool prior = GUI.enabled; GUI.enabled = !connecting && !stopping && runner == null;
        GUILayout.Space(10); GUILayout.Label("Player Name", pregameLabel);
        GUI.SetNextControlName("player-name"); playerName = GUILayout.TextField(playerName, 128, GUILayout.Height(40));
        GUILayout.Label("2-20 characters / Turkish letters supported", pregameLabel);
        GUILayout.Space(8); GUILayout.Label("Room name", pregameLabel);
        GUI.SetNextControlName("room-name"); roomName = GUILayout.TextField(roomName, 64, GUILayout.Height(40));
        if (ActionButton("Create room / Host", "create-room")) StartConnection(GameMode.Host);
        if (ActionButton("Join room / Client", "join-room")) StartConnection(GameMode.Client);
        GUI.enabled = prior; GUILayout.Space(12); DrawMicrophoneSetup();
        if(ActionButton("Audio settings", "audio-settings"))pregameAudio=true;
        if (runner != null && ActionButton("Leave session", "leave-connection", !stopping)) LeaveSession();
        DrawPregameDiagnostics();
        EndPregame();
        DrawSetupDiagnosticOverlay();
    }
    private void DrawMicrophoneSetup()
    {
        var label = IsPregameUI ? pregameLabel : muted;
        GUILayout.Label("Input / " + (rallyMicrophone?.SelectedMicrophone ?? RallyMicrophone.DefaultMicrophoneLabel), label);
        GUILayout.Label(MicrophoneSummary(), label);
        if (ActionButton("Change microphone", "microphone-select", rallyMicrophone != null && !rallyMicrophone.IsCapturing)) rallyMicrophone.CycleMicrophone();
    }
    private string MicrophoneSummary()
    {
        if (rallyMicrophone == null) return "Mikrofon hazırlanıyor...";
        return PlayerStatusText.Microphone(rallyMicrophone.CaptureStatus, rallyMicrophone.ServiceStatus, rallyMicrophone.LastError);
    }
    private void DrawHudHeader()
    {
        Surface(HudCityCard); GUILayout.BeginArea(HudCityCard, headerPadding);
        GUILayout.Label(match.InVictory ? "Election victory" : match.CurrentCityIndex >= 0 ? CityLabel(DisplayedCityIndex) : "Campaign lobby", cityHeading);
        GUILayout.Label(match.InVictory ? "CITIES WON  " + match.FirstCitiesWon + " / " + match.SecondCitiesWon : match.CurrentCityIndex >= 0 ? "CITY " + (DisplayedCityIndex + 1) + " OF 5  •  " + match.CompletedCities + " COMPLETED" : "TWO PLAYERS • FIVE CITIES", caption);
        GUILayout.EndArea();
        Surface(HudRoleCard); GUILayout.BeginArea(HudRoleCard, headerPadding);
        bool speechPhase = match.Phase == MatchPhase.RallySpeech || match.Phase == MatchPhase.AwaitingFinalEvaluation || match.Phase == MatchPhase.RoleTransition;
        roleHeading.normal.textColor = RoleTextColor(speechPhase, runner.LocalPlayer == match.CurrentSpeaker);
        GUILayout.Label("YOUR ROLE", caption);
        GUILayout.Label(FittedContent(match.InVictory ? (runner.LocalPlayer == match.ElectionWinner ? (match.InWarehouse ? "Winner / finale actor" : "Winner / balcony speaker") : "Observer") : speechPhase ? (runner.LocalPlayer == match.CurrentSpeaker ? "Stage speaker" : "Counterpropaganda") : PlayerLabel(runner.LocalPlayer), roleHeading, 340), roleHeading);
        if (match.CurrentSpeechIndex >= 0 && speechPhase)
            GUILayout.Label(FittedContent("Speech " + (match.CurrentSpeechIndex + 1) + "/" + MatchController.SpeechesPerCity + " • " + PlayerLabel(match.CurrentSpeaker), headerNameStyle, 340), headerNameStyle);
        else GUILayout.Label(FittedContent(match.InVictory ? "Winner: " + PlayerLabel(match.ElectionWinner) : match.IsRunoff ? "Runoff " + (match.RunoffOrdinal + 1) + "/2 / " + PlayerLabel(match.RunoffSpeaker) : match.InElectionRoom ? "Election night / no active speech" : "No active speech", muted, 340), muted);
        GUILayout.EndArea();
        Surface(HudCreditsCard); GUILayout.BeginArea(HudCreditsCard, headerPadding);
        GUILayout.Label("PARTYCREDITS", caption);
        GUILayout.Label(match.OwnPartyCredits.ToString("N0") + " PC", heading);
        GUILayout.EndArea();
        Surface(HudTimerCard);
        phaseCaption.normal.textColor = PhaseTextColor(match.Phase, match.CurrentSlotOutcome == RallySlotOutcome.Invalid, match.CityReadyFor(runner.LocalPlayer));
        GUI.Label(TimerHeadingRect, PhaseLabel(match.Phase), phaseCaption);
        var clock = match.Phase == MatchPhase.RallySpeech ? match.SpeechDeadline : match.PhaseTimer;
        string digits = clock.IsRunning ? Mathf.CeilToInt(clock.RemainingTime(runner) ?? 0) + "s" : "—";
        GUI.DrawTexture(TimerClockRect, clockIcon);
        GUI.Label(TimerDigitsRect, digits, timerStyle);
    }
    private void DrawHudFooter()
    {
        Surface(HudFooter); GUILayout.BeginArea(HudFooter, footerStyle);
        GUILayout.BeginHorizontal(); GUILayout.Label(match.InVictory ? PlayerStatusText.Voice(balconyVoice?.Status) : match.IsRunoff ? (runner.LocalPlayer == match.RunoffSpeaker ? MicrophoneSummary() : "Runoff listener / your microphone is inactive") : match.InElectionRoom ? "Election night / speech recording inactive" : MicrophoneSummary(), muted, GUILayout.Width(490));
        string ai = match.InVictory ? "Kutlama ve final" : match.InElectionRoom && !match.IsRunoff ?
            "Cities won: " + match.FirstCitiesWon + " / " + match.SecondCitiesWon :
            match.Phase == MatchPhase.Cancelled ? "Maç iptal edildi; değerlendirme durduruldu." :
            PlayerStatusText.Evaluation(match.AIState.ToString(), match.CurrentSlotOutcome == RallySlotOutcome.Invalid && !match.InElectionRoom,
                match.Phase == MatchPhase.AwaitingFinalEvaluation || match.Phase == MatchPhase.RunoffEvaluation);
        GUILayout.Label(ai, match.CurrentSlotOutcome == RallySlotOutcome.Invalid || match.Phase == MatchPhase.Cancelled ? warningNote : muted); GUILayout.EndHorizontal();
        if (gameplayCaptured)
        {
            if (match.InWarehouse) GUILayout.Label(WarehousePrompt(),caption);
            else if (match.Phase == MatchPhase.PhoneSpending) GUILayout.Label(PhonePrompt(), caption);
            else GUILayout.Label("WASD · Move     Mouse · Look     Tab · Open UI / End speech     Esc · Release cursor", caption);
            GUILayout.EndArea(); return;
        }
        GUILayout.BeginHorizontal(); bool prior = GUI.enabled;
        if (ActionButton("Profile evidence", "panel-overall", true)) TogglePanel(RallyHudPanel.Overall);
        if (ActionButton("Speech history", "panel-results", true)) TogglePanel(RallyHudPanel.SpeechResults);
        if (ActionButton("Economy", "panel-economy", true)) TogglePanel(RallyHudPanel.Economy);
        if (ActionButton("Audio", "panel-audio", true)) TogglePanel(RallyHudPanel.Audio);
        if (ActionButton("City summary", "panel-summary", match.CurrentCityIndex >= 0)) TogglePanel(RallyHudPanel.CitySummary);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (ActionButton("Debug", "panel-debug", true)) { ClosePhoneMenu(false); ReleaseGameplayInput(); selectedPanel = RallyHudPanel.None; showDebug = !showDebug; }
#endif
        GUILayout.FlexibleSpace();
        if (CanPlayFPS()) GUILayout.Label("Tab · Return to FPS", muted, GUILayout.Width(150));
        if (match.CanEndSpeech(runner.LocalPlayer) && ActionButton("End speech", "end-speech", true)) match.EndLocalSpeech();
        if (ActionButton("Leave", "leave-session", !stopping)) LeaveSession();
        GUI.enabled = prior; GUILayout.EndHorizontal();
        GUILayout.EndArea();
    }
    public static int CityPercentage(MatchCityData city, int axis)
    {
        switch (axis)
        {
            case 0: return city.Communism; case 1: return city.Capitalism;
            case 2: return city.Liberalism; case 3: return city.Socialism;
            case 4: return city.Democrat; case 5: return city.Fascist;
            default: throw new ArgumentOutOfRangeException(nameof(axis));
        }
    }
    private static readonly string[] CityIdeologies = { "Communist", "Capitalist", "Liberal", "Socialist", "Democrat", "Fascist" };
    private void DrawCityProfile()
    {
        if (!match.CitiesGenerated || match.CurrentCityIndex < 0 || match.CurrentCityIndex >= 5) return;
        var city = match.Cities[DisplayedCityIndex];
        Card(HudCityProfile); GUILayout.Label("CITY IDEOLOGY", caption);
        GUILayout.Label("Public voter demographics", muted); GUILayout.Space(10);
        for (int axis = 0; axis < 6; axis++)
        {
            GUILayout.BeginHorizontal(); GUILayout.Label(CityIdeologies[axis], ideologyText[axis], GUILayout.Width(150)); GUILayout.FlexibleSpace();
            GUILayout.Label(CityPercentage(city, axis) + "%", ideologyText[axis], GUILayout.Width(55)); GUILayout.EndHorizontal();
        }
        GUILayout.Space(8); GUILayout.Label("Total: " + city.TotalPercent + "%", muted); GUILayout.EndArea();
    }
    private void DrawOverallBox()
    {
        if (!match.CitiesGenerated || match.CurrentCityIndex < 0 || match.CurrentCityIndex >= 5) return;
        bool first = runner.LocalPlayer == match.PlayerOne;
        var own = first ? match.FirstOverall : match.SecondOverall;
        var other = first ? match.SecondOverall : match.FirstOverall;
        var a = Values(own); var b = Values(other);
        Surface(HudOverall); GUI.BeginGroup(HudOverall);
        GUI.Label(new Rect(12, 5, 246, 18), "CURRENT OVERALL", blueCaption);
        GUI.Label(new Rect(12, 23, 120, 18), "Public profiles /100", overallNote);
        var ownPlayer = first ? match.PlayerOne : match.PlayerTwo;
        var otherPlayer = first ? match.PlayerTwo : match.PlayerOne;
        GUI.Label(new Rect(145, 23, 50, 18), OverallName(ownPlayer, 50), overallText);
        GUI.Label(new Rect(204, 23, 54, 18), OverallName(otherPlayer, 54), overallText);
        for (int axis = 0; axis < 6; axis++)
        {
            float y = 43 + axis * 16;
            GUI.Label(new Rect(12, y, 126, 17), Axes[axis], ideologyCompact[axis]);
            GUI.Label(new Rect(145, y, 50, 17), own.Established ? a[axis].ToString("F1") : "\u2014", ideologyCompact[axis]);
            GUI.Label(new Rect(204, y, 54, 17), other.Established ? b[axis].ToString("F1") : "\u2014", ideologyCompact[axis]);
        }
        GUI.Label(new Rect(12, 139, 246, 16), "\u2014 = not established", overallNote);
        GUI.EndGroup();
    }
    private void DrawLobbyCard()
    {
        if(pregameAudio){DrawPregameAudio();return;}
        BeginPregame(); GUILayout.Label("YOUR CAMPAIGN", pregameHeading);
        if (ActionButton("AI Campaign Assistant", "assistant-open")) SelectPanel(RallyHudPanel.Assistant);
        GUILayout.Label(PlayerLabel(match.PlayerOne) + " / " + (match.PlayerOneReady ? "READY" : "Not ready"), pregameLabel);
        GUILayout.Label(PlayerLabel(match.PlayerTwo) + " / " + (match.PlayerTwoReady ? "READY" : "Not ready"), pregameLabel);
        GUILayout.Space(12);
        if (match.Phase == MatchPhase.StartingCountdown)
            GUILayout.Label("Match begins in " + Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner) ?? 0) + "s", pregameHeading);
        else
        {
            if (!match.HasDisplayName(runner.LocalPlayer)) GUILayout.Label("Registering player name...", pregameLabel);
            GUILayout.Label(PlayerStatusText.Readiness(match.AIReady, match.AIState.ToString()), pregameLabel);
            if (match.HasStateAuthority && !match.AIReady && ActionButton("Tekrar dene", "retry-ai")) match.Evaluator?.RetryReadiness();
            if (ActionButton(match.ReadyFor(runner.LocalPlayer) ? "Cancel Ready" : "Ready / start campaign", match.ReadyFor(runner.LocalPlayer) ? "lobby-cancel-ready" : "lobby-ready", match.CanSetReady(runner.LocalPlayer)))
                match.SetLocalReady(!match.ReadyFor(runner.LocalPlayer));
        }
        GUILayout.Space(20); DrawMicrophoneSetup();
        if(ActionButton("Audio settings", "audio-settings"))pregameAudio=true;
        if (ActionButton("Leave lobby", "leave-session", !stopping)) LeaveSession();
        DrawPregameDiagnostics();
        EndPregame();
        DrawSetupDiagnosticOverlay();
    }
    private void DrawCityGate()
    {
        Card(HudContent);
        if (match.Phase == MatchPhase.ElectionNightPending)
        {
            GUILayout.Label("FIVE CITIES COMPLETE", caption); GUILayout.Label("Seçim gecesi hazırlanıyor...", heading);
            GUILayout.Label("Kampanya tamamlandı. Oy sayımı başlamak üzere.");
            GUILayout.Label("Review your results and donations using the panels below.", muted);
        }
        else if (match.Phase == MatchPhase.RallyComplete)
        {
            GUILayout.Label("CITY COMPLETE • " + CityLabel(match.CurrentCityIndex), goldCaption);
            DrawOwnCitySummary();
            GUILayout.Space(8); GUILayout.Label(match.CompletedCities < 5 ? "Ready screen follows this 10-second summary." : "Election night follows this summary.", muted);
        }
        else
        {
            GUILayout.Label("COMPLETED • " + CityLabel(match.CurrentCityIndex), goldCaption);
            GUILayout.Label("Next: " + CityLabel(match.CurrentCityIndex + 1), heading);
            GUILayout.Space(16);
            GUILayout.Label(PlayerLabel(match.PlayerOne) + " • " + (match.CityPlayerOneReady ? "READY" : "Not ready"), match.CityPlayerOneReady ? readyText : hudSkin.label);
            GUILayout.Label(PlayerLabel(match.PlayerTwo) + " • " + (match.CityPlayerTwoReady ? "READY" : "Not ready"), match.CityPlayerTwoReady ? readyText : hudSkin.label);
            GUILayout.Space(18);
            if (match.Phase == MatchPhase.WaitingForBothPlayersReady)
            {
                GUILayout.Label("Both players must explicitly confirm before continuing.", muted);
                if (ActionButton(match.CityReadyFor(runner.LocalPlayer) ? "Ready — waiting for your opponent" : "Ready for next city", "city-ready", match.CanReadyForNextCity(runner.LocalPlayer)))
                    match.ReadyForNextCity();
            }
            else
            {
                GUILayout.Label("Both players ready", greenCaption);
                GUILayout.Label("Preparation begins in " + Mathf.CeilToInt(match.PhaseTimer.RemainingTime(runner) ?? 0) + "s", heading);
            }
        }
        GUILayout.EndArea();
    }
    private void DrawSecondaryPanel()
    {
        if (selectedPanel == RallyHudPanel.Assistant) { DrawAssistant(); return; }
        DrawNotebook(); GUILayout.BeginHorizontal();
        GUILayout.Label(selectedPanel == RallyHudPanel.SpeechResults ? "Your speech history" : selectedPanel == RallyHudPanel.CitySummary ? "City summary" : selectedPanel == RallyHudPanel.Overall ? "Profile evidence" : selectedPanel.ToString(), panelHeadings[(int)selectedPanel]);
        if (ActionButton("Close", "close-panel", true)) SelectPanel(RallyHudPanel.None);
        GUILayout.EndHorizontal();
        if (selectedPanel == RallyHudPanel.SpeechResults)
        {
            DrawSpeechHistorySelectors();
            if (historyCity >= 0)
            {
                var selected = HistoryView(SelectedHistorySpeech(historyOrdinal));
                GUILayout.BeginHorizontal();
                if (ActionButton(historyCounter ? "Show My Counterpropaganda Transcript" : "Show My Speech Transcript", "history-transcript", selected != null)) OpenSpeechDetail(true);
                if (ActionButton("Evaluation explanations", "history-detail", selected != null && selected.status == "Complete")) OpenSpeechDetail(false);
                GUILayout.EndHorizontal();
            }
        }
        panelScroll = GUILayout.BeginScrollView(panelScroll);
        switch (selectedPanel)
        {
            case RallyHudPanel.Overall: DrawPublicOverall(); break;
            case RallyHudPanel.SpeechResults: DrawOwnSpeechResults(); break;
            case RallyHudPanel.Economy: DrawOwnEconomy(); break;
            case RallyHudPanel.CitySummary: DrawOwnCitySummary(); break;
            case RallyHudPanel.Audio: DrawAudioSettings(false); break;
        }
        GUILayout.EndScrollView(); GUILayout.EndArea();
    }
    private static readonly string[] Axes = { "Communist", "Capitalist", "Liberal", "Socialist", "Democrat", "Fascist" };
    private static float[] Values(RallyPublicOverall p) => new[] { p.Communist, p.Capitalist, p.Liberal, p.Socialist, p.Democrat, p.Fascist };
    private void DrawPublicOverall()
    {
        GUILayout.Label(PlayerLabel(match.PlayerOne) + "   /   " + PlayerLabel(match.PlayerTwo), caption);
        GUILayout.Space(15); GUILayout.Label("YOUR LATEST STAGE EXPLANATIONS", caption);
        var view = match.OwnEvaluationHistory.LastOrDefault(v => IsOwnView(v, runner.LocalPlayer.PlayerId) && v.role == "Speaker" && v.status == "Complete");
        if (view?.reasons == null || view.reasons.Length != 6) GUILayout.Label("No completed stage explanations available yet.", muted);
        else
        {
            GUILayout.Label(CityLabel(view.city) + " • speech " + (view.speech + 1) + ". These explain this speech, not the weighted Overall profile.", muted);
            for (int i = 0; i < 6; i++) GUILayout.Label(Axes[i] + ": " + view.reasons[i], ideologyText[i]);
        }
    }
    private void DrawOwnSpeechResults()
    {
        if (match.CurrentCityIndex < 0) { GUILayout.Label("Your history begins with the first city.", muted); return; }
        int speech = SelectedHistorySpeech(historyOrdinal); var view = HistoryView(speech);
        GUILayout.Label(CityLabel(historyCity) + " • " + (historyCounter ? "MY COUNTERPROPAGANDA " : "MY STAGE SPEECH ") + (historyOrdinal + 1) + " / " + HistoryStatus(speech, view), caption);
        if (view == null)
        {
            GUILayout.Label("The confirmed transcript and evaluation will appear here when this turn is resolved. Earlier results remain available.", muted);
            return;
        }
        if (view.status == "Complete" && view.criteria != null && view.criteria.Length == 5)
        {
            GUILayout.Label("Speech effectiveness  " + view.quality + "/100", heading);
            var labels = new[] { "Argument quality", "Persuasiveness", "Concrete promises", "Political consistency", "Clarity" };
            GUILayout.BeginHorizontal();
            for (int i = 0; i < 5; i++) GUILayout.Label(labels[i] + "\n" + view.criteria[i] + "/100", muted);
            GUILayout.EndHorizontal();
            GUILayout.Space(8); GUILayout.Label("THIS SPEECH'S IDEOLOGY / separate from current Overall", blueCaption);
            if (view.ideology != null && view.ideology.Length == 6)
            {
                GUILayout.BeginHorizontal();
                for (int i = 0; i < 6; i++) GUILayout.Label(Axes[i] + "\n" + view.ideology[i] + "/100", ideologyText[i]);
                GUILayout.EndHorizontal();
            }
        }
        else if (view.status == "Empty") GUILayout.Label("No recognized speech. Unscored silence; no quality value was assigned.", muted);
        else if (view.status == "Invalid") GUILayout.Label("SKIPPED / INVALID — no lasting effect, score or donation.", warningCaption);
        else GUILayout.Label("A completed score is not available.", muted);
        if (!string.IsNullOrEmpty(view.error)) GUILayout.Label(PlayerStatusText.EvaluationError(view.error), warningText);
        GUILayout.Space(10);
        if (historyCounter) GUILayout.Label("Counterpropaganda does not award a stage donation or update Overall.", muted);
        else if (view.status == "Invalid" || view.status == "Failed" || view.status == "Cancelled") GUILayout.Label("Donation: none — this turn had no lasting effect.", muted);
        else
        {
            var receipt = match.OwnDonationReceipts.FirstOrDefault(r => r.City == historyCity && r.Speech == speech);
            GUILayout.Label(receipt == null ? "Donation receipt pending" : "Donation earned from this speech: +" + receipt.Earned + " PC", greenCaption);
        }

    }

    private int SelectedHistorySpeech(int ordinal) => RallySpeechHistory.SpeechIndex(ordinal,
        match.CityFirstSpeakers[historyCity] == runner.LocalPlayer, historyCounter);
    private RallyEvaluationView HistoryView(int speech) => match.OwnEvaluationHistory.FirstOrDefault(v =>
        IsOwnView(v, runner.LocalPlayer.PlayerId) && v.city == historyCity && v.speech == speech &&
        v.role == (historyCounter ? "Counterpropagandist" : "Speaker"));
    private string HistoryStatus(int speech, RallyEvaluationView view)
    {
        bool started = historyCity < match.CurrentCityIndex || speech <= match.CurrentSpeechIndex;
        bool ended = historyCity < match.CurrentCityIndex || speech < match.CurrentSpeechIndex ||
            (speech == match.CurrentSpeechIndex && match.Phase != MatchPhase.RallySpeech);
        return RallySpeechHistory.Status(view, match.SlotOutcome(historyCity, speech), started, ended);
    }
    private void DrawSpeechHistorySelectors()
    {
        if (match.CurrentCityIndex < 0) return;
        if (historyCity < 0 || historyCity > match.CurrentCityIndex) historyCity = match.CurrentCityIndex;
        GUILayout.BeginHorizontal();
        for (int city = 0; city < 5; city++)
            if (ActionButton((city == historyCity ? "• " : "") + CityLabel(city), "history-city-" + city, city <= match.CurrentCityIndex))
            { historyCity = city; historyOrdinal = 0; panelScroll = Vector2.zero; }
        GUILayout.EndHorizontal(); GUILayout.BeginHorizontal();
        if (ActionButton((!historyCounter ? "• " : "") + "My stage speeches", "history-stage"))
        { historyCounter = false; panelScroll = Vector2.zero; }
        if (ActionButton((historyCounter ? "• " : "") + "My counterpropaganda", "history-counter"))
        { historyCounter = true; panelScroll = Vector2.zero; }
        GUILayout.EndHorizontal(); GUILayout.BeginHorizontal();
        for (int ordinal = 0; ordinal < MatchController.SpeechesPerCity / 2; ordinal++)
        {
            int speech = SelectedHistorySpeech(ordinal);
            string label = (ordinal == historyOrdinal ? "• " : "") + (historyCounter ? "Counterpropaganda " : "My stage speech ") +
                (ordinal + 1) + "\n" + HistoryStatus(speech, HistoryView(speech));
            if (ActionButton(label, "history-speech-" + ordinal, true, 48)) { historyOrdinal = ordinal; panelScroll = Vector2.zero; }
        }
        GUILayout.EndHorizontal();
    }
    private void DrawOwnEconomy()
    {
        GUILayout.Label("YOUR PARTY FINANCES", caption);
        GUILayout.Label("Earned donations: " + match.OwnDonationReceipts.Sum(r => r.Earned).ToString("N0") + " PC");
        GUILayout.Space(12);
        if (match.OwnDonationReceipts.Count == 0) GUILayout.Label("No donation receipts yet.", muted);
        foreach (var receipt in match.OwnDonationReceipts)
            GUILayout.Label(CityLabel(receipt.City) + " • stage speech " + (receipt.Speech + 1) + "   +" + receipt.Earned + " PC");
    }
    private void DrawOwnCitySummary()
    {
        if (match.CurrentCityIndex < 0) { GUILayout.Label("No city has started."); return; }
        GUILayout.Label("YOUR STAGE SPEECHES • " + CityLabel(match.CurrentCityIndex), caption);
        var receipts = match.OwnDonationReceipts.Where(r => r.City == match.CurrentCityIndex).ToArray();
        bool first = match.CityFirstSpeakers[match.CurrentCityIndex] == runner.LocalPlayer;
        for (int slot = 0; slot < MatchController.SpeechesPerCity / 2; slot++)
        {
            int index = slot * 2 + (first ? 0 : 1); var receipt = receipts.FirstOrDefault(r => r.Speech == index);
            GUILayout.Label("Stage speech " + (slot + 1) + " (turn " + (index + 1) + ")  •  " +
                (match.SlotOutcome(match.CurrentCityIndex, index) == RallySlotOutcome.Invalid ? "SKIPPED / INVALID — no effect" : receipt == null ? "Not completed / awaiting result" :
                receipt.Quality < 0 ? "Unscored silence" : receipt.Quality + "/100"));
        }
        GUILayout.Space(12); GUILayout.Label("Your city donations: " + receipts.Sum(r => r.Earned) + " PC", heading);
        GUILayout.Label("Campaign progress: " + match.CompletedCities + "/5 cities completed.", muted);
    }
    private void DrawDebugPanel()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        Card(HudContent); GUILayout.BeginHorizontal(); GUILayout.Label("Development diagnostics", heading);
        if (ActionButton("Close", "close-debug", true)) { showDebug = false; ReleaseGameplayInput(); }
        GUILayout.EndHorizontal(); debugScroll = GUILayout.BeginScrollView(debugScroll);
        GUILayout.Label(RallyBuildInfo.Label, caption);
        GUILayout.Label(frameDiagnostics.Display);
        GUILayout.Label("Phase: " + PhaseLabel(match.Phase) + "  |  Role: " +
            (match.Phase == MatchPhase.RallySpeech || match.Phase == MatchPhase.AwaitingFinalEvaluation || match.Phase == MatchPhase.RoleTransition ?
                (runner.LocalPlayer == match.CurrentSpeaker ? "Speaker" : "Counterpropagandist") : "Waiting"));
        if (ActionButton("Reset performance sample", "reset-performance")) frameDiagnostics.Reset();
        showVerboseDiagnostics = GUILayout.Toggle(showVerboseDiagnostics, "Show verbose STT / AI diagnostics (own data)");
        if (showVerboseDiagnostics)
        {
        GUILayout.Label("LOCAL / OWNER DATA ONLY", caption);
        GUILayout.Label(status + " • tick " + runner.Tick.Raw + " • " + (runner.IsServer ? "Host" : "Client"));
        GUILayout.Label("Input captured: " + gameplayCaptured + " • phase " + match.Phase);
        GUILayout.Label("Voice: " + (balconyVoice?.Status ?? "Inactive"));
        rallyMicrophone?.DrawStatus(false); match.DrawEvaluationStatus(false);
        if (match.HasStateAuthority && match.Phase == MatchPhase.Lobby)
        {
            bool test = GUILayout.Toggle(match.TestEvaluationEnabled, "TEST ONLY: manual evaluation acknowledgment");
            if (test != match.TestEvaluationEnabled) match.SetTestEvaluationEnabled(test);
        }
        if (match.HasStateAuthority && match.Phase == MatchPhase.AwaitingFinalEvaluation && match.TestEvaluationEnabled &&
            ActionButton("TEST ONLY: acknowledge final evaluation", "test-ack")) match.TestOnlyCompleteFinalEvaluation();
        }
        GUILayout.EndScrollView(); GUILayout.EndArea();
#endif
    }
}
