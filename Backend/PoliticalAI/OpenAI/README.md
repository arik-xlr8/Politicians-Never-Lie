# OpenAI runtime — Phase 1.5

Current production provider: official `https://api.openai.com/v1/responses`, `store=false`, reasoning `none`.
Defaults: `OPENAI_SPEECH_MODEL=gpt-6.1-terra`, `OPENAI_ADVISOR_MODEL=gpt-6-luna`.
Only the Host backend reads `OPENAI_API_KEY`: Windows User environment first, process environment second.
Configure the key with Windows Environment Variables settings; never store it in a package, config or source file.
Client needs neither this key nor PoliticalAI. Every PC keeps independent Whisper Small CPU INT8 on 8765.

The Host backend binds loopback 5166. All speech routes require the existing ephemeral `X-PNL-Host-Key` gateway credential;
Commander/MCP keep their authenticated per-player capabilities, authorized snapshots and existing admission rules.
The gateway credential is distinct from the OpenAI key. Unity never receives or sends the OpenAI key.

Speech, counterpropaganda, final and runoff evaluations share the original strict score contract and unchanged rubric.
Two cloud speech requests can execute concurrently. The original 120-second cancellation deadline covers retries.
Only provider-rejected `rate_limit_exceeded` requests may retry (at most twice, respecting Retry-After/reset metadata).
Authentication, billing/quota, malformed/refused/incomplete outputs and ambiguous network failures never become scores.
No local LLM or external-provider fallback. Failed atomic turns retain the game's existing invalidation behavior.

Startup explicitly probes each configured model once. Successful results are cached for the backend process lifetime;
repeated health/lobby polling creates no paid calls. A real key/account/network failure blocks initial readiness.
Cached readiness cannot guarantee future cloud availability; later failures remain governed by the 120-second rule.
The assistant still runs only on explicit user requests; critical speech work cancels optional assistant inference.

`PNL_OPENAI_USAGE_LOG` is an optional Host-only metadata JSONL path used by verification. It records model, token counts
and latency, never keys, headers, prompts, speech text, private finances or votes. It is unset in ordinary packages.

New packaging entry point: `Tools/Deployment/Assemble-OpenAIPhase1_5.py`.
Legacy deployment scripts/reports are historical recipes for preserved prior versions, not this release's startup path.
No Ollama process, port 11434, local model download or GPU inference service is used by this release.

Verification: `PHASE_1_5_OPENAI_API_MIGRATION_VERIFICATION.md` in the repository root.

API references: [Responses](https://developers.openai.com/api/reference/resources/responses),
[structured outputs](https://developers.openai.com/api/docs/guides/structured-outputs),
[function calling](https://developers.openai.com/api/docs/guides/function-calling),
[rate limits](https://developers.openai.com/api/docs/guides/rate-limits).
