using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Fusion;
using Newtonsoft.Json;
using UnityEngine;

// ISOLATED TEST BUILD ONLY. Controlled evaluator records and simulated clock;
// never microphone evidence or a model benchmark. No production bypass.
public sealed class CloseoutUISmokeProbe : MonoBehaviour
{
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    FusionLauncher launcher; MatchController match; NetworkRunner runner;
    string role, output, folder, key; float began, entered, readySince = -1, clock = 1000;
    bool timerGallery, galleryOnly;
    readonly List<float> rallyFrames=new List<float>();
    bool done, ready, leaving; readonly HashSet<string> once = new HashSet<string>();
    const string ExpectedName = "\u00c7a\u011fr\u0131 \u0130pek \u00d6zt\u00fcrk \u015e\u00fc";
    string permanent; RallyEvaluationRecord late; RallyEvaluationTicket oldTicket;
    int reviewTarget; string firstCityHistory;
    string Transcript(int owner, int city, int speech) => "STT TEST ONLY: Eee, şehrimizde eğitim ve ulaşım... oyuncu " + owner + " şehir " + city + " sıra " + speech;
    string FullTranscript(int owner, int city, int speech) => Transcript(owner, city, speech) +
        (city == 0 && speech == 0 ? " İkinci bölüm: sözler aynen korunur, düzeltilmez." : "");
    static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i < 0 ? null : a[i + 1]; }
    static object Field(object o, string n) => o.GetType().GetField(n, Hidden).GetValue(o);
    static void Field(object o, string n, object v) => o.GetType().GetField(n, Hidden).SetValue(o, v);
    static object Call(object o, string n, params object[] a) => o.GetType().GetMethod(n, Hidden).Invoke(o, a);
    bool Once(string n) => once.Add(key + "/" + n);
    void Require(bool ok, string s) { if (!ok) throw new Exception(s); }
    void Write(string s) => File.AppendAllText(output, s + "\n");
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { if (Arg("-task5Role") != null) new GameObject("REMOVABLE PHASE G FIXTURE").AddComponent<CloseoutUISmokeProbe>(); }
    System.Collections.IEnumerator LoadingCaptures()
    {
        Require(Field(launcher, "loadingBackground") != null, "Loading asset absent");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-lobby-image.png"));
        yield return new WaitForSeconds(.5f);
        var texture = Field(launcher, "loadingBackground"); Field(launcher, "loadingBackground", null);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-lobby-fallback.png"));
        yield return new WaitForSeconds(.5f);
        Field(launcher, "loadingBackground", texture);
        Write("PASS loading image and null-resource fallback rendered");
        if (Arg("-phaseHLoadingOnly") == "yes")
        {
            yield return new WaitForSeconds(.3f);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-lobby-restored.png"));
            yield return new WaitForSeconds(.3f);
            Finish(true, "Phase H loading-only captures complete");
        }
    }
    System.Collections.IEnumerator FpsCapture()
    {
        Call(launcher, "SelectPanel", RallyHudPanel.None);
        Call(launcher, "ToggleInteractiveUI");
        Require((bool)Field(launcher, "gameplayCaptured"), "FPS toggle failed");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-fps-left-panels.png"));
        yield return new WaitForSeconds(.3f);
        Call(launcher, "EnterGameplayInput"); Call(launcher, "ToggleInteractiveUI");
        Require(!(bool)Field(launcher, "gameplayCaptured"), "UI toggle failed");
        var textures=(System.Collections.ICollection)Field(launcher,"themeTextures");int count=textures.Count;
        for(int i=0;i<30;i++)Call(launcher,"EnsurePanelDepth");
        Require(textures.Count==count,"Depth texture allocations repeat");
        Require(Field(launcher,"panelShadowSoft")!=null && Field(launcher,"panelShadowContact")!=null && Field(launcher,"panelRaisedEdge")!=null,"Raised layers absent");
        Write("PASS layered shadow/highlight styles cached, no repeated texture allocation");
        Write("PASS FPS/UI toggle with permanent left panels capture");
    }
    void CheckPregame(string phase)
    {
        Rect content=(Rect)Field(launcher,"pregameContentRect");var area=FusionLauncher.PregameViewport(Screen.width,Screen.height);
        Require(content.height>100 && Mathf.Abs(content.yMax-area.yMax)<2,"Content not bottom anchored: "+phase+" "+content+" vs "+area);
        Require(content.yMin>=area.yMin && content.xMin>=area.xMin && content.xMax<=area.xMax+1,"Pregame content overflow: "+phase);
        Write("PASS bottom-left natural content "+phase+" rect="+content+" viewport="+area);
    }
    void Start()
    {
        QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
        role = Arg("-task5Role"); output = Arg("-task5Output"); folder = Arg("-task5Signals"); began = Time.realtimeSinceStartup;
        launcher = FindFirstObjectByType<FusionLauncher>(); Field(launcher, "roomName", Arg("-task5Session"));
        if (Arg("-finalColorGallery") == "yes") { galleryOnly = true; StartCoroutine(GalleryOnly()); return; }
        foreach (var invalid in new[] { "", "<b>Fake</b>", new string('W', 21) })
        {
            Field(launcher, "playerName", invalid); Call(launcher, "StartConnection", role == "host" ? GameMode.Host : GameMode.Client);
            Require(Field(launcher, "runner") == null && Field(launcher, "error") != null, "Invalid name connected");
        }
        Field(launcher, "error", null); Field(launcher, "playerName", "  " + ExpectedName + "  ");
        Write("PASS invalid pre-connection names blocked; chosen Turkish name before Create/Join");
        StartCoroutine(StartFromMenu());
        if (Arg("-phaseHLoadingOnly") == "yes") StartCoroutine(ConnectionCapture());
    }
    System.Collections.IEnumerator StartFromMenu()
    {
        yield return new WaitForSeconds(.7f);
        CheckPregame("initial/Create-Join");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-initial-menu.png"));
        yield return new WaitForSeconds(.5f);
        Call(launcher, "StartConnection", role == "host" ? GameMode.Host : GameMode.Client);
        yield return new WaitForSeconds(.2f);
        CheckPregame("connecting");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-connecting.png"));
    }
    System.Collections.IEnumerator ConnectionCapture()
    {
        yield return new WaitForSeconds(.3f);
        CheckPregame("connecting");
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-connecting.png"));
    }
    void Update() { if(Arg("-uxQuick")=="yes" && once.Contains("quick-done"))return; if(match!=null && match.IsUsable && match.Phase==MatchPhase.RallySpeech)rallyFrames.Add(Time.unscaledDeltaTime*1000); if (done || galleryOnly) return; try { Check(); } catch (Exception e) { Finish(false, e.ToString()); } }
    string Fingerprint()
    {
        object Fields(object o) => o.GetType().GetFields(Hidden).Where(f => f.Name != "progress" && !f.Name.Contains("LockedVotes")).ToDictionary(f => f.Name, f => f.GetValue(o));
        return JsonConvert.SerializeObject(new { audience = Fields(Field(match, "audienceState")), progress = Fields(Field(match, "politicalProgress")) });
    }
    static RallyAIResult Score(int score = 75) => new RallyAIResult(score, Enumerable.Repeat(score, 6).ToArray(), Enumerable.Repeat(score, 5).ToArray(),
        "CONTROLLED TEST", Enumerable.Repeat("CONTROLLED TEST", 6).ToArray(), "llama3.1:8b", 1, 1);
    void Check()
    {
        Require(Time.realtimeSinceStartup - began < 300, "Fixture deadline");
        if (Time.realtimeSinceStartup - began > .5f && once.Add("compact-size-check"))
        {
            var skin = (GUISkin)Field(launcher, "hudSkin");
            foreach (var label in new[] { "Ready", "Create room", "Join room", "End speech", "My counterpropaganda", "Counterpropaganda 3\nSkipped \u2022 AI / transcript failure" })
            {
                var size = FusionLauncher.CompactButtonSize(skin.button, label);
                Require(size.x >= skin.button.CalcSize(new GUIContent(label)).x && size.y >= skin.button.CalcHeight(new GUIContent(label), size.x), "Compact label clipped");
                Write("BUTTON " + label.Replace("\n", " / ") + " width=" + size.x + " height=" + size.y);
            }
            Require(FusionLauncher.CompactButtonSize(skin.button, "Ready").x < 100, "Ready remains stretched");
        }
        runner = Field(launcher, "runner") as NetworkRunner;
        if (leaving && runner == null) { Finish(true, "Client shutdown"); return; }
        if (runner == null || !runner.IsRunning) return;
        if (match == null)
        {
            match = runner.GetAllBehaviours<MatchController>().FirstOrDefault(); if (match == null) return;
            launcher.GetComponent<RallyMicrophone>().StopCaptureAndDiscard();
            launcher.GetComponent<RallyMicrophone>().enabled = false; // Synthetic transcript fixture only.
            if (role == "host") { match.Evaluator.enabled = false; Call(match.Evaluator, "StopRequests"); Field(match.Evaluator, "clock", (Func<float>)(() => clock)); Call(match, "ReportAIReadiness", false, "CONTROLLED readiness unavailable"); }
        }
        if (!match.IsUsable) return;
        if (match.Phase == MatchPhase.Cancelled)
        {
            Require(role == "host" && File.Exists(Path.Combine(folder, "client-checkpoint")) && match.CancellationReason.ToString().Contains("disconnected"), "Unexpected match cancellation");
            Finish(true, "Disconnect still cancels; prior locked city preserved"); return;
        }
        string next = match.CurrentCityIndex + "/" + match.CurrentSpeechIndex + "/" + match.Phase;
        if (next != key) { key = next; entered = Time.realtimeSinceStartup; Write("PHASE " + key + " tick=" + runner.Tick.Raw); }
        float age = Time.realtimeSinceStartup - entered;
        if (age > .3f && Once("colors")) CheckColors();
        if (match.HasDisplayName(match.PlayerOne) && match.HasDisplayName(match.PlayerTwo))
        {
            Require(match.PlayerOneName.ToString() == ExpectedName && match.PlayerTwoName.ToString() == ExpectedName, "Names changed or associated incorrectly");
            Require(match.DisplayLabelFor(match.PlayerOne) != match.DisplayLabelFor(match.PlayerTwo), "Duplicate labels ambiguous");
            Require((string)Field(launcher, "playerName") == ExpectedName, "Local normalized name not retained");
            if (Once("names"))
            {
                Call(match, "RPC_SubmitDisplayName", (NetworkString<_32>)"ChangedName", default(RpcInfo));
                Write("PASS duplicate Turkish names/badges on both peers in " + key + "; attempted late rename");
            }
        }
        else Require(match.Phase == MatchPhase.Lobby, "Match began without names");

        if (Once("tab"))
        {
            Call(launcher, "ToggleInteractiveUI"); Call(launcher, "ToggleInteractiveUI");
            Require((Vector2)Field(launcher, "moveInput") == Vector2.zero && (Vector2)Field(launcher, "pendingLook") == Vector2.zero, "Tab did not clear input");
            if (match.Phase != MatchPhase.RallySpeech) Require(!(bool)Field(launcher, "gameplayCaptured"), "Tab granted unauthorized FPS");
            Write("TAB phase-authority/input-clear " + match.Phase);
        }
        if (role == "client") Require(Field(match, "audienceState") == null && ((System.Collections.IDictionary)Field(match, "cityVoteSnapshots")).Count == 0, "Host secret state on client");
        if (match.Phase == MatchPhase.Lobby)
        {
            if (age > 2 && Once("name-lobby")) ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-names-lobby.png"));
            if (age > .5f && Once("pregame-bounds")) CheckPregame("lobby");
            if(match.PlayerOneReady && match.PlayerTwoReady && Once("both-ready-image")) ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-both-ready.png"));
            if (age > .6f && Once("loading-captures")) StartCoroutine(LoadingCaptures());
            if (!ready && (role == "host" || age > 3) && match.CanSetReady(runner.LocalPlayer)) { ready = true; match.SetLocalReady(true); }
            if (role == "host" && match.PlayerOneReady && match.PlayerTwoReady && readySince < 0) readySince = Time.realtimeSinceStartup;
            if (role == "host" && readySince >= 0 && Time.realtimeSinceStartup - readySince > 5 && Once("retry"))
            { Require(match.PlayerOneReady && match.PlayerTwoReady && !match.CitiesGenerated, "Unready AI failed to block start"); Write("PASS lobby blocked until readiness retry"); Call(match, "ReportAIReadiness", true, "CONTROLLED retry success"); }
            return;
        }
        if(match.Phase==MatchPhase.StartingCountdown && age>.6f && Once("countdown-image")){CheckPregame("countdown");ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-countdown.png"));}
        if (match.Phase == MatchPhase.CityPreparation && age > 1 && Once("preparation-capture"))
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-preparation-" + match.CurrentCityIndex + ".png"));
        if (match.Phase == MatchPhase.WaitingForBothPlayersReady && age > .4f && Once("ready-capture"))
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-ready.png"));
        if (match.Phase == MatchPhase.RallySpeech && age > 2 && match.CurrentCityIndex == 0 && match.CurrentSpeechIndex == 0 && Once("compact-rally")) ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-compact-rally.png"));
        if (match.Phase == MatchPhase.RallySpeech && age > 3 && match.CurrentCityIndex == 0 && match.CurrentSpeechIndex == 0 && Once("fps-capture"))
            StartCoroutine(FpsCapture());
        if (match.CitiesGenerated) Require(Enumerable.Range(0, 6).Sum(i => FusionLauncher.CityPercentage(match.Cities[match.CurrentCityIndex], i)) == 100, "City HUD total");
        if (match.CurrentCityIndex == 1 && match.Phase == MatchPhase.CityPreparation && age > 1 && Once("old-history"))
        {
            Require(Enumerable.Range(0, 6).Select(i => match.SlotOutcome(0, i)).SequenceEqual(new[] { RallySlotOutcome.Valid, RallySlotOutcome.Invalid, RallySlotOutcome.Invalid, RallySlotOutcome.Valid, RallySlotOutcome.Valid, RallySlotOutcome.Invalid }), "Six-slot outcomes changed");
            Require(match.OwnEvaluationHistory.Count == 6 && match.OwnEvaluationHistory.Count(v => v.role == "Speaker") == 3, "Three stage histories lost across city");
            firstCityHistory = JsonConvert.SerializeObject(match.OwnEvaluationHistory);
            Write("PASS prior-city three stage + three counter histories retained");
        }
        if (match.Phase == MatchPhase.RallySpeech && age > 1)
        {
            if (role == "host" && Once("snapshot")) permanent = Fingerprint();
            bool http = match.CurrentCityIndex == 0 && match.CurrentSpeechIndex == 0;
            if (http && role == "host" && Once("http"))
            {
                Field(match.Evaluator, "clock", (Func<float>)(() => Time.realtimeSinceStartup));
                Field(match.Evaluator, "endpoint", "http://127.0.0.1:5173"); match.Evaluator.enabled = true;
            }
            if (http && age > 15.2f && Once("segment"))
                match.SubmitLocalTranscript(match.EvaluationTicket, match.TranscriptSession.ToString(), runner.LocalPlayer == match.CurrentSpeaker ? TranscriptRole.Speaker : TranscriptRole.Counterpropagandist,
                    0, 15000, 0, Transcript(runner.LocalPlayer.PlayerId, match.CurrentCityIndex, match.CurrentSpeechIndex));
            if (runner.LocalPlayer == match.CurrentSpeaker && age > (http ? 17 : 2) && Once("end")) { match.EndLocalSpeech(); match.EndLocalSpeech(); }
            else if (runner.LocalPlayer != match.CurrentSpeaker && Once("unauthorized-end")) { Require(!match.CanEndSpeech(runner.LocalPlayer), "Opponent authorized to end"); match.EndLocalSpeech(); }
        }
        if (match.Phase == MatchPhase.AwaitingFinalEvaluation)
        {
            if (Once("seal"))
            {
                bool http = match.CurrentCityIndex == 0 && match.CurrentSpeechIndex == 0;
                match.SubmitLocalTranscript(match.EvaluationTicket, match.TranscriptSession.ToString(), runner.LocalPlayer == match.CurrentSpeaker ? TranscriptRole.Speaker : TranscriptRole.Counterpropagandist,
                    http ? 1 : 0, match.SpeechDurationMs, 0, http ? "İkinci bölüm: sözler aynen korunur, düzeltilmez." : Transcript(runner.LocalPlayer.PlayerId, match.CurrentCityIndex, match.CurrentSpeechIndex));
                match.SealLocalTranscript(match.EvaluationTicket, match.TranscriptSession.ToString(), http ? 2 : 1, TranscriptStatus.Complete);
            }
            if (role == "host" && match.Transcripts.Ready && !(match.CurrentCityIndex == 0 && match.CurrentSpeechIndex == 0) && Once("evaluate")) Evaluate();
        }
        if (match.Phase == MatchPhase.RoleTransition || match.Phase == MatchPhase.RallyComplete)
        {
            int slot = match.Phase == MatchPhase.RallyComplete ? 5 : match.CurrentSpeechIndex;
            bool invalid = match.CurrentCityIndex == 0 && (slot == 1 || slot == 2 || slot == 5);
            if (Once("review-timer"))
            {
                if (role == "host") { match.Evaluator.enabled = false; Call(match.Evaluator, "StopRequests"); Field(match.Evaluator, "clock", (Func<float>)(() => clock)); }
                reviewTarget = match.PhaseTimer.TargetTick ?? 0;
                Require((match.PhaseTimer.RemainingTime(runner) ?? 0) > (match.Phase == MatchPhase.RoleTransition ? 29 : 9), "Wrong initial review/summary duration");
                if (role == "host" && match.Phase == MatchPhase.RoleTransition)
                { Call(match, "CompleteRoleTransition"); Require(match.Phase == MatchPhase.RoleTransition && match.CurrentSpeechIndex == slot, "Roles swapped before deadline"); }
                Write("TIMER city=" + match.CurrentCityIndex + " slot=" + slot + " phase=" + match.Phase + " target=" + reviewTarget);
            }
            if (age > .5f && Once("result"))
            {
                Require(match.SlotOutcome(match.CurrentCityIndex, slot) == (invalid ? RallySlotOutcome.Invalid : RallySlotOutcome.Valid), "Peer slot mismatch");
                Require(match.LocalEvaluation != null && match.LocalEvaluation.player == runner.LocalPlayer.PlayerId && match.LocalEvaluation.speech == slot, "Missing private final");
                Require(match.LocalEvaluation.status == (invalid ? "Invalid" : "Complete") && match.LocalEvaluation.quality == (invalid ? -1 : match.CurrentCityIndex == 0 ? 75 : 90), "Wrong private result");
                Require(match.LocalEvaluation.text == FullTranscript(runner.LocalPlayer.PlayerId, match.CurrentCityIndex, slot), "Exact owner transcript missing");
                Require(match.LocalEvaluation.partialTranscript == (match.CurrentCityIndex == 0 && slot == 1), "Available-only transcript incorrectly labelled as final AI input");
                Require(match.OwnEvaluationHistory.Count == match.CurrentCityIndex * 6 + slot + 1, "History lost/overwritten");
                Require(match.OwnEvaluationHistory.All(v => v.player == runner.LocalPlayer.PlayerId), "Opponent history exposed");
                if (slot == 0 && match.CurrentCityIndex == 0)
                    File.WriteAllText(Path.Combine(folder, role + "-http-final.json"), JsonConvert.SerializeObject(match.LocalEvaluation));
                if (role == "host" && invalid)
                {
                    Require(Fingerprint() == permanent, "Permanent effects survived invalid turn");
                    Require(!late.TryApply(late.Identity, Score(), 1001) && !match.TryCompleteFinalEvaluation(oldTicket), "Late response applied");
                    Call(match, "OnAudienceSegment", late); Require(Fingerprint() == permanent, "Late segment applied");
                }
                Write("PASS slot=" + slot + " outcome=" + match.SlotOutcome(0, slot) + " own-only=" + match.LocalEvaluation.player + " effects=" + (invalid ? "unchanged" : "committed"));
                var saved = JsonConvert.SerializeObject(match.OwnEvaluationHistory);
                var duplicate = JsonConvert.DeserializeObject<RallyEvaluationView>(JsonConvert.SerializeObject(match.LocalEvaluation));
                duplicate.text = "LATE OVERWRITE"; duplicate.quality = 1; Call(match, "RememberOwnEvaluation", duplicate);
                duplicate.final = false; Call(match, "RememberOwnEvaluation", duplicate); duplicate.player = 999; Call(match, "RememberOwnEvaluation", duplicate);
                Require(saved == JsonConvert.SerializeObject(match.OwnEvaluationHistory), "Duplicate/segment/foreign overwrote terminal history");
                var receipt = match.OwnDonationReceipts.FirstOrDefault(r => r.City == match.CurrentCityIndex && r.Speech == slot);
                if (invalid || match.LocalEvaluation.role == "Counterpropagandist") Require(receipt == null, "Invalid/counter donated");
                else Require(receipt != null && receipt.Quality == match.LocalEvaluation.quality && receipt.Earned > 0, "Donation association missing");
                Write("PASS exact STT/history immutable, role/criteria/reasons and donation association");
            }
            if (age > 1 && Once("history-ui"))
            {
                Field(launcher, "historyCity", match.CurrentCityIndex); Field(launcher, "historyOrdinal", slot / 2);
                Field(launcher, "historyCounter", runner.LocalPlayer != match.CurrentSpeaker);
                Call(launcher, "SelectPanel", RallyHudPanel.SpeechResults);
                Require(!(bool)Field(launcher, "gameplayCaptured") && (Vector2)Field(launcher, "moveInput") == Vector2.zero, "History retained movement");
            }
            if (age > 2 && Once("capture-top")) ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-city" + match.CurrentCityIndex + "-slot" + slot + "-history.png"));
            
            if (age > 2.7f && Once("ideology-capture")) ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-ideology-" + match.CurrentCityIndex + "-" + slot + ".png"));
            if (age > 3 && Once("modal-open"))
            {
                Call(launcher,"OpenSpeechDetail",true);
                int selected=(int)Call(launcher,"SelectedHistorySpeech",slot/2);
                var expected=(RallyEvaluationView)Call(launcher,"HistoryView",selected);
                Require(((string)Field(launcher,"detailText")).EndsWith(string.IsNullOrEmpty(expected.text)?"No recognized words available.":expected.text),"Modal selected wrong transcript");
                Call(launcher,"EnterGameplayInput");
                Require(!(bool)Field(launcher,"gameplayCaptured") && (Vector2)Field(launcher,"moveInput")==Vector2.zero,"Modal allowed movement");
                Write("PASS modal correct owner/city/role/slot text, input isolation");
            }
            if(age>3.8f && Once("modal-close"))
            {
                int c=(int)Field(launcher,"historyCity"),o=(int)Field(launcher,"historyOrdinal");bool r=(bool)Field(launcher,"historyCounter");
                Call(launcher,"ToggleInteractiveUI");
                Require(Field(launcher,"detailTitle")==null && !(bool)Field(launcher,"gameplayCaptured") && c==(int)Field(launcher,"historyCity") && o==(int)Field(launcher,"historyOrdinal") && r==(bool)Field(launcher,"historyCounter"),"Modal close lost selection/captured input");
                Write("PASS modal Tab dismiss preserves selection without FPS capture");
                if(Arg("-uxQuick")=="yes" && once.Add("quick-done"))StartCoroutine(QuickDone());
            }
            if (age > 3.5f && Once("capture-text"))
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-city" + match.CurrentCityIndex + "-slot" + slot + "-transcript.png"));
                File.WriteAllText(Path.Combine(folder, role + "-review-" + match.CurrentCityIndex + "-" + slot), reviewTarget.ToString());
            }
            if (match.CurrentCityIndex == 1 && age > 4)
            {
                Require(JsonConvert.SerializeObject(match.OwnEvaluationHistory.Take(6)) == firstCityHistory, "New city overwrote previous records");
                if (Once("old-select"))
                {
                    var own = runner.LocalPlayer == match.PlayerOne ? match.FirstOverall : match.SecondOverall;
                    string beforeOverall = JsonConvert.SerializeObject(own);
                    int previousOrdinal = match.OwnEvaluationHistory.First(v => v.city == 0 && v.role == "Speaker" && v.status == "Complete").speech / 2;
                    Field(launcher, "historyCity", 0); Field(launcher, "historyOrdinal", previousOrdinal); Field(launcher, "historyCounter", false);
                    Require(beforeOverall == JsonConvert.SerializeObject(runner.LocalPlayer == match.PlayerOne ? match.FirstOverall : match.SecondOverall), "Selection changed Overall");
                    if (runner.LocalPlayer == match.CurrentSpeaker) Require(Math.Abs(own.Communist - 78) < .001 &&
                        ((RallyEvaluationView)Call(launcher, "HistoryView", (int)Call(launcher, "SelectedHistorySpeech", previousOrdinal))).ideology[0] == 75, "Historical speech confused with current Overall");
                    Write("PASS viewing prior city while current Overall remains latest; seven owner records retained");
                }
                if (age > 5 && Once("capture-old")) { Field(launcher, "panelScroll", Vector2.zero); ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-older-city-current-overall.png")); }
                if (age > 6 && role == "client") { File.WriteAllText(Path.Combine(folder, "client-checkpoint"), "done"); leaving = true; Call(launcher, "LeaveSession"); return; }
            }
            else if (role == "host" && match.Phase == MatchPhase.RoleTransition && slot > 0 && age > 4 &&
                File.Exists(Path.Combine(folder, "client-review-0-" + slot)) && Once("fast-forward"))
            {
                Require(File.ReadAllText(Path.Combine(folder, "client-review-0-" + slot)) == reviewTarget.ToString(), "Review deadlines differ between peers");
                typeof(MatchController).GetProperty("PhaseTimer").SetValue(match, TickTimer.CreateFromTicks(runner, 1));
                Write("SIMULATED remaining review clock after confirming same 30s target on both peers");
            }
        }
        if (match.Phase == MatchPhase.RoleTransition && match.CurrentCityIndex == 0 && match.CurrentSpeechIndex == 0)
        {
            if (age > 8 && Once("economy-shot")) { Call(launcher, "SelectPanel", RallyHudPanel.Economy); ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-economy.png")); }
            if (age > 9 && Once("summary-shot")) { Call(launcher, "SelectPanel", RallyHudPanel.CitySummary); ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-summary.png")); }
            if (age > 10 && Once("profile-shot")) { Call(launcher, "SelectPanel", RallyHudPanel.Overall); ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-profile-evidence.png")); }
            if (age > 11 && Once("debug-shot")) { Field(launcher, "showDebug", true); ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-debug.png")); }
            if (age > 13 && Once("timer-gallery")) StartCoroutine(TimerGallery());
            if (age > 12 && Once("back-to-history")) Call(launcher, "SelectPanel", RallyHudPanel.SpeechResults);
        }
        if (match.Phase == MatchPhase.WaitingForBothPlayersReady && age > 1 && Once("ready")) { match.ReadyForNextCity(); match.ReadyForNextCity(); }
    }
    System.Collections.IEnumerator QuickDone()
    {
        yield return new WaitForSeconds(.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder,role+"-final-notebook.png"));
        yield return new WaitForSeconds(.3f);
        File.WriteAllText(Path.Combine(folder,role+"-quick-done"),"pass");
        while(!File.Exists(Path.Combine(folder,(role=="host"?"client":"host")+"-quick-done")))yield return null;
        yield return new WaitForSeconds(.5f);Finish(true,"Final notebook/modal layout verified");
    }
    void CheckColors()
    {
        if (match.Phase==MatchPhase.Lobby || match.Phase==MatchPhase.StartingCountdown) return;
        foreach (var name in new[] { "ideologyText", "ideologyCompact", "ideologyNotes" })
        {
            var styles = (GUIStyle[])Field(launcher, name);
            for (int axis = 0; axis < 6; axis++) Require(styles[axis].normal.textColor == FusionLauncher.IdeologyColor(axis), "Centralized ideology style mismatch");
        }
        bool speech = match.Phase == MatchPhase.RallySpeech || match.Phase == MatchPhase.AwaitingFinalEvaluation || match.Phase == MatchPhase.RoleTransition;
        var roleStyle = (GUIStyle)Field(launcher, "roleHeading");
        var phaseStyle = (GUIStyle)Field(launcher, "phaseCaption");
        Require(roleStyle.normal.textColor == FusionLauncher.RoleTextColor(speech, runner.LocalPlayer == match.CurrentSpeaker), "Peer role color mismatch");
        Require(phaseStyle.normal.textColor == FusionLauncher.PhaseTextColor(match.Phase, match.CurrentSlotOutcome == RallySlotOutcome.Invalid, match.CityReadyFor(runner.LocalPlayer)), "Peer phase color mismatch");
        foreach (MatchPhase phase in Enum.GetValues(typeof(MatchPhase)))
            Require(phaseStyle.CalcHeight(new GUIContent(FusionLauncher.PhaseLabel(phase)),FusionLauncher.TimerHeadingRect.width) <= FusionLauncher.TimerHeadingRect.height, "Phase title overflow");
        var timer = (GUIStyle)Field(launcher, "timerStyle");
        foreach (var digits in new[] { "120s", "60s", "30s", "15s", "3s", "0s", "\u2014" })
            Require(timer.CalcSize(new GUIContent(digits)).x <= FusionLauncher.TimerDigitsRect.width && timer.CalcHeight(new GUIContent(digits), FusionLauncher.TimerDigitsRect.width) <= FusionLauncher.TimerDigitsRect.height, "Timer glyph clipping");
        Write("PASS COLOR " + key + " role=" + ColorUtility.ToHtmlStringRGB(roleStyle.normal.textColor) + " phase=" + ColorUtility.ToHtmlStringRGB(phaseStyle.normal.textColor) + "; centralized label/value/reason styles and all timer headings/digits fit");
    }
    System.Collections.IEnumerator TimerGallery()
    {
        timerGallery = true; yield return new WaitForSeconds(.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-timer-color-gallery.png"));
        yield return new WaitForSeconds(.3f); timerGallery = false;
    }
    System.Collections.IEnumerator GalleryOnly()
    {
        yield return new WaitForSeconds(1);
        timerGallery = true;
        yield return new WaitForSeconds(1);
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, role + "-timer-color-gallery.png"));
        yield return new WaitForSeconds(.5f);
        Finish(true, "isolated production timer samples rendered: 15/60/120/30/0/3 seconds");
    }
    void OnGUI()
    {
        GUI.depth = -100;
        if (!timerGallery || Event.current.type != EventType.Repaint) return;
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(Vector3.one * FusionLauncher.HudScale(Screen.width, Screen.height)); GUI.depth = -100;
        var label = (GUIStyle)Field(launcher, "caption"); var timer = (GUIStyle)Field(launcher, "timerStyle");
        GUI.color = Color.white; GUI.DrawTexture(new Rect(310,128,946,466), Texture2D.whiteTexture);
        GUI.Label(new Rect(332,142,900,30), "ISOLATED RENDER SAMPLES - production styles and fixed timer geometry", label);
        var phases = new[] { MatchPhase.CityPreparation, MatchPhase.RallySpeech, MatchPhase.AwaitingFinalEvaluation, MatchPhase.RoleTransition, MatchPhase.RoleTransition, MatchPhase.CityReadyCountdown };
        var texts = new[] { "15s", "60s", "120s", "30s", "0s", "3s" };
        for (int i=0;i<6;i++)
        {
            Vector2 shift = new Vector2(350 + i%3*280, 200+i/3*150) - FusionLauncher.HudTimerCard.position;
            Rect Move(Rect r) { r.position += shift; return r; }
            Call(launcher, "Surface", Move(FusionLauncher.HudTimerCard));
            var title = new GUIStyle((GUIStyle)Field(launcher, "phaseCaption")); title.normal.textColor = FusionLauncher.PhaseTextColor(phases[i], i==4, true);
            GUI.Label(Move(FusionLauncher.TimerHeadingRect), FusionLauncher.PhaseLabel(phases[i]), title);
            GUI.DrawTexture(Move(FusionLauncher.TimerClockRect), (Texture2D)Field(launcher, "clockIcon"));
            GUI.Label(Move(FusionLauncher.TimerDigitsRect), texts[i], timer);
        }
        GUI.matrix = old;
    }
    void Evaluate()
    {
        var ai = match.Evaluator; var list = (List<RallyEvaluationRecord>)Field(ai, "records"); list.Clear(); clock = 1000;
        Field(ai, "turnTick", match.SpeechStartTick); Field(ai, "acknowledged", false); oldTicket = match.EvaluationTicket;
        foreach (var player in new[] { match.CurrentSpeaker, match.Counterpropagandist })
        foreach (bool final in new[] { false, true })
        {
            var record = new RallyEvaluationRecord(new RallyAIIdentity { requestId = Guid.NewGuid().ToString("N"), match = match.TranscriptSession.ToString(), city = match.CurrentCityIndex,
                speech = match.CurrentSpeechIndex, startTick = match.SpeechStartTick, player = player.PlayerId,
                role = player == match.CurrentSpeaker ? "Speaker" : "Counterpropagandist", segment = final ? -1 : 0, final = final }, match.Transcripts.TextFor(player.PlayerId), "SEPARATE PRIOR CONTEXT", 1000)
            { Status = RallyAIStatus.Complete, Result = Score(match.CurrentCityIndex == 0 ? 75 : 90) };
            list.Add(record);
            if (!final) Call(ai, "Publish", record);
        }
        Require(permanent == Fingerprint(), "Segment changed lasting effects before both finals");
        int slot = match.CurrentSpeechIndex;
        if (match.CurrentCityIndex == 0 && (slot == 1 || slot == 2 || slot == 5))
        {
            if (slot == 1) list.RemoveAll(r => r.Identity.final); // Timeout before a final exists: retain available STT.
            late = list.Last(); late.Status = RallyAIStatus.Running; late.Result = null;
            clock = 1119.99f; Call(ai, "Update");
            Require(match.CurrentSlotOutcome == RallySlotOutcome.Pending && permanent == Fingerprint(), "Premature deadline or partial commit");
            if (slot == 2) Call(ai, "Fail", late, "CONTROLLED HTTP 502");
            else { clock = 1120; Call(ai, "Update"); Require(match.AIState.ToString() == AIManager.TimeoutMessage, "Timeout text"); }
            Require(match.CurrentSlotOutcome == RallySlotOutcome.Invalid && permanent == Fingerprint(), "Atomic invalidation failed");
            Require(!match.TryInvalidateTurn(oldTicket, "duplicate"), "Duplicate invalidation accepted");
            Write("PASS simulated " + (slot == 2 ? "service failure" : "119.99 pending / 120 invalid") + "; partial stage final discarded");
        }
        else
        {
            clock = 1119.99f; Call(ai, "Update");
            Require(match.CurrentSlotOutcome == RallySlotOutcome.Valid && permanent != Fingerprint(), "Valid atomic commit missing");
            Require(!match.TryCompleteFinalEvaluation(oldTicket), "Duplicate commit accepted");
        }
    }
    void Finish(bool ok, string text) { if(rallyFrames.Count>0){var f=rallyFrames.OrderBy(x=>x).ToArray();File.WriteAllText(Path.Combine(folder,role+"-rally-metrics.json"),JsonConvert.SerializeObject(new {samples=f.Length,meanMs=f.Average(),fps=1000/f.Average(),p95=f[(int)(f.Length*.95)],max=f.Last(),gpu=SystemInfo.graphicsDeviceName}));} done = true; Write((ok ? "PASS " : "FAIL ") + text); Application.Quit(ok ? 0 : 1); }
}
