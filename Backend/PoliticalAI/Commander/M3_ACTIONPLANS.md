> **Phase 1.5 current runtime:** OpenAI Responses replaces all local LLM inference. See `Backend/PoliticalAI/OpenAI/README.md` and `PHASE_1_5_OPENAI_API_MIGRATION_VERIFICATION.md`. Earlier provider/setup descriptions below are historical; do not start Ollama for this version.

# M3 phone ActionPlans

One action type, `phone_purchase`, selects one existing option (0–4). No new MCP tool or economy operation. The official MCP inventory remains the five M1 tools. M2 read-only advice keeps its original phase policy.

## Runtime

1. During **ElectionCounting**, a player opens the existing Campaign Assistant and presses **Phone proposal**. Fusion `RpcInfo.Source` supplies identity; no player selector is accepted. At least five seconds of counting must remain.
2. Host calls authenticated loopback `/api/commander/propose-phone`. The existing Commander dynamically retrieves public evidence through MCP. Proposal mode skips the ordinary prose-answer synthesis; the next tool-free Ollama call directly emits the strict draft JSON Schema in `PhonePlans.cs` from the retrieved phone-rule passage. Normal advice is unchanged. Model, speech rubric and five MCP tools remain unchanged.
3. Only a valid draft citing the actual retrieved `phone-v1` chunk becomes a plan. Backend supplies GUID, authenticated actor/session, public evidence revision, city, applicable `PhoneSpending` phase and expiry. The model cannot supply these fields. Unknown/duplicate fields, coercions, missing/null values, action count other than one, unknown types/options, bad confidence, excessive text and unsupported citations fail closed.
4. Host independently validates the typed envelope, stores its canonical JSON/hash in private memory, and targets only its owner. It captures Fusion session, election start tick, city, original own balance and an authoritative tick expiry. Nothing executes on delivery.
5. Player can Reject immediately. Approval is enabled only after entering the existing 15-second spending phase and using **their own phone with E**. Phone menu → AI proposal / review → APPROVE or REJECT. No extra inference happens on approval. TAB/phone closure releases the existing interaction normally.
6. UI sends only ID/hash/revision/decision. Host re-derives the caller, verifies the exact pending record, consumes it once, rechecks session/city/count epoch/expiry/backend lease identity, current phase, live phone interaction/range and unchanged own purchase state. It then calls `TryAuthorizedPhonePurchase`, the exact shared implementation used by the ordinary purchase RPC. The existing ledger checks costs, masks, deadline and effect cap; existing owner-targeted receipts/public phone use are retained. No model/UI ledger writes.

## Revision semantics

The backend evidence revision is an immutable source reference, not a requirement to freeze the 1 Hz heartbeat. Approval must present the exact revision and hash stored with its pending plan. Backend session must still match and its latest published revision must be at least that revision. The Host additionally checks the action's semantic state: same Fusion session, same election city/start epoch, unchanged owner balance and no purchase in that city's window. Counting→spending is the sole intended phase progression; later cities, deadlines and other spending invalidate eligibility. Reject/failed approval/execute all consume the matching pending record. Unknown/wrong-owner IDs do not consume another player's record.

## Scheduling and privacy

Optional inference uses the same M2 admission gate. Speech evaluation/warm-up cancels it and takes priority. Planning deadline is min(22 seconds, sampled count time minus one second); the gateway has a 24-second HTTP guard. Phase/city/session change cancels or drops responses. Neither counting nor spending is paused or extended. Only one optional request can run globally; both peers may not get a proposal in the same short window. Ordinary phone actions always remain usable.

The LLM sees only existing public tools and approved rule passages. It sees no balance (including the owner's), purchases, hidden votes or NPC state. Known cost/effect text in the approval UI comes from `PhoneSpendingLedger.Action`, not generated prose. Confidence is model-reported, not a calibrated probability. Explanations may be imperfect and should not be treated as execution authority.

No execution MCP endpoint exists. Pending plans are Host-local, never Networked fields, never persisted. Target-only reply/decision RPCs preserve private intention. Wrong actor, stale session, replay, disconnect and new-match cleanup are tested separately from ordinary phone ledger tests.

Host startup still requires the same ephemeral `PNL_MCP_HOST_KEY` for backend and Host game. Client gets no key and uses Fusion, never its localhost for the Host backend. See `M2_RUNTIME.md` and the root M3 verification report for builds, evidence and demonstrations. Prior One-Click packages are not updated.
