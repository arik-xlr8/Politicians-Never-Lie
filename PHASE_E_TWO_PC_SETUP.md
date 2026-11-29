# Phase E: transfer, startup and performance comparison

Use matching **7.5E.1** builds on both Windows PCs. The connection screen and `BUILD_INFO.txt` identify the version and Development/Release configuration. Prior verified builds are retained separately.

## Transfer with LocalSend

1. On the source PC, choose the complete `Builds/Task7_5PhaseE` (Development) or `Builds/Task7_5PhaseERelease` folder. Zip the entire folder, including `PoliticiansNeverLie.exe`, its `_Data` folder, `UnityPlayer.dll`, `MonoBleedingEdge` and all other delivered files. Sending only the executable will not work.
2. Install/open LocalSend on both PCs and connect them to the same trusted local network. Send the ZIP to the intended second PC, accept there, then **Extract All** into a new folder. Check `BUILD_INFO.txt` before running the extracted executable. Do not run inside the ZIP or overwrite a previous verified build. LocalSend transfer itself was not performed during automated verification.
3. Also transfer `Tools/SpeechToText` preserving that relative directory structure under a convenient setup root, and this guide. Recreate the Python environment on the second PC; do not transfer the source PC's virtual environment. No Unity project, Unity Hub, Unity Editor, Ollama or PoliticalAI backend is required on the Client PC.
4. If discovery fails, check that both devices are on the same network and that guest/AP isolation is disabled. LocalSend documents inbound TCP/UDP port 53317; allow the app on your trusted private network if required. Do not configure router port forwarding. LocalSend uses the local network without an external transfer server. [Official LocalSend documentation](https://github.com/localsend/localsend).

## Services and startup

| Computer | Required services |
|---|---|
| Host | Local STT on `127.0.0.1:8765`, Ollama with **llama3.1:8b** on loopback port 11434, existing PoliticalAI backend on loopback port 5166 |
| Client | Its own local STT on `127.0.0.1:8765`; no Ollama or PoliticalAI backend |

Both PCs need their own microphone and **64-bit Python 3.12**. Follow [the second-PC STT guide](Tools/SpeechToText/SECOND_PC_SETUP.md), using these matching Phase E builds in place of its older Phase C build reference. From the setup root, first-time installation with internet access:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\SpeechToText\Start-Stt.ps1 -Install
```

Wait for `STT READY`. Check `Invoke-RestMethod http://127.0.0.1:8765/health`: Small, Turkish, CPU INT8, ready. The first installation downloads the model; later startup uses the local cache:

```powershell
$env:HF_HUB_OFFLINE = '1'
$env:TRANSFORMERS_OFFLINE = '1'
powershell -NoProfile -ExecutionPolicy Bypass -File .\Tools\SpeechToText\Start-Stt.ps1
```

Leave each service terminal open. Services retain no raw audio. The Client must use its own localhost, never the Host's STT address. Restart an older STT process before adopting the matching service files; do not start duplicate listeners.

On the designated Host, start the existing Ollama app/service and confirm `ollama list` includes `llama3.1:8b`. If absent, `ollama pull llama3.1:8b` is a one-time download. Keep the existing model and rubric. Start the existing backend from the project root (requires the project's .NET 9 SDK on the Host):

```powershell
dotnet run --project .\Backend\PoliticalAI\PoliticalAI.csproj --no-launch-profile --urls http://127.0.0.1:5166
```

An already-running correct backend/Ollama service should be reused. Keep ports 8765, 5166 and 11434 loopback-only; no public binding, LAN proxy or internet port forwarding is needed. Only the Host submits gameplay AI evaluations. The game retains its **20-second critical AI deadline**, including queue wait; cold-model loading or host CPU contention can still exceed it and trigger the existing cancellation behavior. The unrelated Commander configuration is not the gameplay deadline.

Launch the same build on each PC. The Host selects **Create room**; the Client enters that exact room name and selects **Join room**. Complete lobby Ready on both. Photon connectivity is still required: offline STT and local file transfer do not make this an offline multiplayer game. Select the intended microphone and wait for **MIC LIVE** before speaking.

## Comparable performance samples

Use Development builds for diagnostics. **Debug** in the footer opens the normally hidden panel and releases FPS controls. Verbose STT/AI detail is independently collapsed by default. Performance sampling runs only while Debug is open; opening it starts a new sample. **Reset performance sample** clears counters. Close the panel and explicitly **Resume FPS** to capture the mouse again. Release contains no performance sampler or Debug button.

The panel reports average FPS/ms, worst frame and count above 33.33 ms over the displayed sample duration, plus managed heap usage sampled at most twice per second. This is not total process RAM or GPU memory. No forced collection, profiler recording, automatic logs or network traffic is added. It shows only local timing and public phase/role.

For a practical comparison, record a screenshot/note after 30 seconds (or 60 seconds in a sufficiently long phase), then repeat with the same build, resolution, phase, role/viewpoint, quality settings, panel state, frame cap/VSync and speech/service load. Keep both windows visible for a one-PC/two-process test. For the two-PC test, run one process on each PC. Record hardware, focus state, resolution, sample duration, FPS, average/peak ms, spikes, memory and which services were working. Compare like-for-like Host and Client roles; do not compare a capped 60 FPS run with an uncapped run. The temporary automated fixture used VSync off and a 60 FPS cap; final builds preserve existing production frame settings.

Run a separate real-speech sample with independent STT on both PCs and Host Ollama/backend active. That contention is deliberately absent from the automated synthetic performance samples. Short spikes from opening a panel or starting capture should be recorded, not erased from the result. FPS alone says nothing about hardware temperature or power consumption.

## Manual two-PC checklist (not claimed as performed)

- Confirm both version labels, startup/error states, microphones and service health; test 1920x1080 and 1366x768, then swap resolutions/roles.
- Test mouse capture, Escape release, Tab/panel navigation, keyboard activation and scrolling. Opening Debug/secondary panels must clear movement and look; closing must not recapture automatically. Only the current speaker may End Speech. Check the diagnostics and verbose expansion for overlap and readable text.
- Speak distinct Turkish phrases simultaneously. Confirm own transcripts, stage/counter labels, STT errors and scored results; no opponent transcript, finances, allegiance or locked votes may appear. Check first words, 15-second boundaries, early endings and role-change cleanup without saving raw audio.
- After six speeches and final evaluations, verify the 10-second summary, one-player Ready wait, both Ready statuses, synchronized 3-second countdown and next 15-second preparation. Verify reset at each of four gates and City 5's ElectionNightPending without a further Ready gate or winner.
- Record performance with and without active STT/AI work. Keep the 20-second deadline; report an exceeded deadline instead of extending it.
- Disconnect during a speech, Ready wait and countdown. Confirm cancellation/no winner, microphone cleanup, returned menu and no leftover session. Create/join a fresh room afterward to check resource cleanup and camera restoration.
- Repeat critical interaction/privacy checks in Release: same gameplay, own results and economy; no Debug/performance/test controls.

Use `TASK7_5_PHASE_E_VERIFICATION.md` for actual automated evidence and its limits. No election-night gameplay is included.
