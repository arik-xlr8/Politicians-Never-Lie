# Exact bundled dependency inventory

Private local testing only. This is an inventory and documented redistribution basis, not public-release clearance. See unresolved conditions below.

## Top-level components

| Component | Version / origin | Included license / restrictions |
|---|---|---|
| Unity game | Unity 6000.3.9f1; OneClick.1 | Compiled player only; existing Unity, Photon Fusion and Asset Store terms. No editable third-party asset packs. |
| CPython | Official embeddable 3.12.3 win-amd64 | PSF/Python notices in Python-LICENSE.txt; no system install/pip used at runtime. |
| Whisper Small | Systran snapshot 536b0662742c02347bc0e980a01041f333bce120 | MIT; materialized existing cached model, no changed model. |
| .NET / ASP.NET | Self-contained 9.0.6 win-x64 | MIT plus runtime third-party notices. No system framework required. |
| Ollama | Official standalone Windows ZIP 0.40.18 | MIT plus bundled llama.cpp, Go, GPU/native notices. |
| Llama | Existing llama3.1:8b, 4,920,738,944-byte primary weights | Llama 3.1 Community License and AUP; NOTICE and Built with Llama attribution included. Not MIT. |
| MSVC runtime | App-local 14.44.35211.0 from official Ollama ZIP | Microsoft Visual C++ redistribution conditions; installed licensed VS Community REDIST list retained. Not an open-source blanket permission. |
| FFmpeg native DLLs in PyAV | Runtime reports 9.0.2 / LGPL version 3 or later | LGPLv3 text, exact upstream release source tarball, configuration recorded. External codec/native source provenance needs public-release review. |
| NVIDIA CUDA libraries | Unchanged official Ollama archive libraries | NVIDIA CUDA EULA retained; driver is an OS prerequisite, not bundled. |

## Python packages (exact existing tested environment)

| Name | Version | Package metadata license |
|---|---|---|
| anyio | 4.16.0 | MIT |
| av | 19.0.2 | BSD-3-Clause |
| click | 8.5.1 | BSD-3-Clause |
| colorama | 0.4.6 | See included upstream license; metadata unspecified |
| ctranslate2 | 4.9.1 | MIT |
| faster-whisper | 1.2.1 | MIT |
| filelock | 4.3.1 | MIT |
| flatbuffers | 25.12.19 | Apache 2.0 |
| fsspec | 2026.9.0 | BSD-3-Clause |
| h11 | 0.16.0 | MIT |
| hf-xet | 1.8.0 | Apache-2.0 |
| httpcore2 | 2.16.2 | BSD-3-Clause |
| httpx2 | 2.16.2 | BSD-3-Clause |
| huggingface_hub | 2.5.0 | Apache-2.0 |
| idna | 3.20 | BSD-3-Clause |
| numpy | 2.5.5 | BSD-3-Clause AND 0BSD AND MIT AND Zlib AND CC0-1.0 |
| onnxruntime | 1.32.0 | MIT License |
| packaging | 26.4 | Apache-2.0 OR BSD-2-Clause |
| protobuf | 7.36.2 | 3-Clause BSD License |
| PyYAML | 6.0.4 | MIT |
| tokenizers | 0.23.3 | See included upstream license; metadata unspecified |
| tqdm | 4.70.1 | MPL-2.0 AND MIT |
| truststore | 0.10.5 | MIT |
| typing_extensions | 4.16.0 | PSF-2.0 |

Full upstream URLs and notice paths: `python-dependencies.json`. Source modules ship unchanged in the runtime; native DLLs retain their own notices. CTranslate2, FlatBuffers and Tokenizers notices supplement missing wheel metadata.

## Backend NuGet dependencies

| Name | Version | NuGet declared license |
|---|---|---|
| Microsoft.AspNetCore.OpenApi | 9.0.6 | MIT |
| Microsoft.Extensions.AI.Abstractions | 10.11.0 | MIT |
| Microsoft.Extensions.Caching.Abstractions | 10.0.14 | MIT |
| Microsoft.Extensions.Configuration.Abstractions | 10.0.14 | MIT |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.14 | MIT |
| Microsoft.Extensions.Diagnostics.Abstractions | 10.0.14 | MIT |
| Microsoft.Extensions.FileProviders.Abstractions | 10.0.14 | MIT |
| Microsoft.Extensions.Hosting.Abstractions | 10.0.14 | MIT |
| Microsoft.Extensions.Logging.Abstractions | 10.0.14 | MIT |
| Microsoft.Extensions.Options | 10.0.14 | MIT |
| Microsoft.Extensions.Primitives | 10.0.14 | MIT |
| Microsoft.OpenApi | 1.6.17 | MIT |
| ModelContextProtocol | 2.4.0 | Apache-2.0 |
| ModelContextProtocol.AspNetCore | 2.4.0 | Apache-2.0 |
| ModelContextProtocol.Core | 2.4.0 | Apache-2.0 |
| System.Diagnostics.DiagnosticSource | 10.0.14 | MIT |
| System.IO.Pipelines | 10.0.13 | MIT |
| System.Net.ServerSentEvents | 10.0.14 | MIT |
| System.Text.Encodings.Web | 10.0.13 | MIT |
| System.Text.Json | 10.0.13 | MIT |

Exact nuspecs/copyrights and available notices are retained under `NuGet`; full records in `nuget-dependencies.json`. Apache-2.0, MIT, runtime and ASP.NET notices are included separately where the NuGet archive only declares a license expression.

## Provenance / redistribution references

- Python official archive: https://www.python.org/ftp/python/3.12.3/python-3.12.3-embed-amd64.zip
- Ollama standalone support: https://github.com/ollama/ollama/blob/main/docs/windows.mdx
- Exact Ollama archive: https://github.com/ollama/ollama/releases/download/v0.40.18/ollama-windows-amd64.zip
- Ollama MIT: https://github.com/ollama/ollama/blob/main/LICENSE
- Llama license/AUP: https://github.com/meta-llama/llama-models/tree/main/models/llama3_1
- Whisper MIT: https://huggingface.co/Systran/faster-whisper-small/blob/main/README.md
- FFmpeg license and compliance: https://ffmpeg.org/legal.html
- FFmpeg source included: https://ffmpeg.org/releases/ffmpeg-9.0.2.tar.xz
- MSVC redistribution: https://learn.microsoft.com/en-us/cpp/windows/redistributing-visual-cpp-files?view=msvc-170
- NVIDIA CUDA terms: https://docs.nvidia.com/cuda/eula/index.html

## Unresolved conditions — no public/Steam distribution clearance

Existing phone/ambient/crowd audio provenance remains UNVERIFIED (see GAME_AUDIO_CREDITS.txt); Vincent Sevedge CC BY 3.0 attribution is retained. The user expressly authorized these assets for private local testing only.
FFmpeg reports LGPLv3 but its configure string also names x264/x265 and other codecs. We have not independently rebuilt or audited all transitive native components, their exact source revisions, patent terms or relinking obligations. Including the FFmpeg source archive alone is NOT claimed to close every native source-distribution obligation.
NVIDIA and Microsoft redistribution eligibility/conditions, Llama license/AUP obligations, Unity/Fusion/Asset Store entitlements and all native transitive licenses require a dedicated public-release audit. These are not assumed to be covered by Ollama MIT or PyAV BSD. The current folders are same-owner private local test artifacts, not publicly cleared redistributables.
If redistribution approval for a bundled component cannot be obtained, keep it out of the public package. A separately approved installer/user-provided runtime with identity-checked reuse is the fallback; that fallback is NOT fully self-contained and must be labeled accordingly. No fallback installation or alternate model was silently substituted here.
