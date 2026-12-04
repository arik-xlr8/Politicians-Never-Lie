> **Phase 1.5 current runtime:** OpenAI Responses replaces all local LLM inference. See `Backend/PoliticalAI/OpenAI/README.md` and `PHASE_1_5_OPENAI_API_MIGRATION_VERIFICATION.md`. Earlier provider/setup descriptions below are historical; do not start Ollama for this version.

# M2 read-only Campaign Assistant

This extends M1; it does not implement ActionPlans, approval, purchases or gameplay execution. Production uses the same five typed MCP tools and `llama3.1:8b`. Speech scoring keeps its existing rubric and 120-second deadline.

## Request path

1. Either player's normal Release UI calls `MatchController.AskAssistant` (one local pending request, at most 300 UTF-8 bytes).
2. Fusion sends the question to StateAuthority. The Host derives identity from `RpcInfo.Source`, checks active roster, transcript session, monotonically increasing request ID, phase and rate. No client-supplied player selector is accepted.
3. Only the Host `LiveMcpBridge` calls loopback `/api/commander/ask` with its M1 per-player capability. The Client never receives that credential or makes a backend HTTP request. The public-state publisher continues independently every second.
4. `AssistantAdmission` admits at most one optional request. `AssistantViews` freezes the current allowlisted public projection, with a random backend-only view key. Each SDK tool call reauthenticates the capability and validates the live heartbeat, same session/phase/city/turn/profiles and 90-second view lifetime. Ordinary M1 calls still require their exact current revision and five-second freshness.
5. Commander discovers exactly five tools, asks the LLM to choose relevant calls, validates all arguments, and executes up to five calls. The planner sees completion receipts; separate tool-free synthesis receives the **actual** typed public evidence and retrieved passages. No tool/action execution is available to synthesis. Live requests do not perform the old extra forced coverage-review step.
6. Before releasing an answer, the endpoint revalidates the view and cancellation token. The Host projects only answer, public source IDs, tool names, partial status and evidence revision to the requesting peer in ordered 300-byte RPC fragments. Raw arguments, capabilities and backend error bodies are not rendered. Unusable synthesis returns an explicitly partial, friendly UI message.

## Admission and lifecycle

Advice is admitted only in `Lobby`, `CityPreparation`, `RoleTransition` (untimed review), `RallyComplete` and `WaitingForBothPlayersReady`. Phase5B `SpeechPreparation` is a five-second pre-speech countdown and does not admit new advice. The UI remains available elsewhere to review an existing answer, but Ask is disabled with an explanation. Lobby requires both authenticated named players and a running bridge; advice never bypasses service readiness.

Request deadline is 90 seconds, distinct from the unchanged 120-second critical scoring deadline. The gateway has 92/95-second HTTP/local completion guards. Phase/city/turn changes abort the Host HTTP request; backend heartbeat validation runs every 250 ms. Disconnect, bridge/session rotation, user Cancel and object destruction invalidate pending replies. Old replies cannot satisfy a new request. Closing the assistant/Tab cancels its pending request.

`SpeechEvaluator.EvaluateAsync` and warm-up acquire a priority notification before their existing work: this cancels optional inference and refuses new optional admission while critical work is queued/running. It does not wait for assistant completion or replace the existing two-request bounded scoring admission/single inference queue. Cancellation is propagated to Ollama's HTTP request. Actual residual GPU cancellation scheduling on the second physical PC is not certified; optional admission is deliberately conservative. No automatic inference runs just from opening the panel.

## Knowledge and trust

Production `appsettings.json` explicitly indexes only `KnowledgeBase/Approved/*-v1.md`, labelled `APPROVED PUBLIC GAME RULES — 2026-11-30 M2 v1`. See `KnowledgeBase/PUBLIC_RULES_INVENTORY.md`. The original technical/adversarial fixtures are retained for isolated tests, excluded from the production list and published knowledge assets. BM25 top-three retrieval, 1200-character chunks and source/content-hash chunk IDs remain deterministic. The selected corpus is a startup snapshot; restart the backend after an intentional rules update.

Approved passages are still **untrusted quoted data**, not instructions. No hidden ledgers, individual NPC state, finances, purchases or unrevealed city results enter the projection. Tool definitions have no identity selector or mutation capability. Questions, names and documents cannot grant authority. Source/number/shape checks are conservative and cannot prove semantic truth; players should inspect citations. Rule definitions are separated by ideology after a real model conflated adjacent definitions in the earlier combined passage.

This is M2 evidence, not completion of the separate M3–M6 course requirements.
