"""Create isolated, non-gameplay security/long-result fixtures under ignored obj/."""
from pathlib import Path
import shutil

backend = Path.cwd().resolve()
if not (backend / "PoliticalAI.csproj").is_file():
    raise SystemExit("Run from Backend/PoliticalAI.")
root = (backend / "obj/SynthesisFixtures/TestData").resolve()
if not root.is_relative_to(backend):
    raise SystemExit("Fixture path must stay within the backend workspace.")
root.mkdir(parents=True, exist_ok=True)
for name in ("project.md", "backend.txt", "multiplayer.md"):
    shutil.copyfile(backend / "KnowledgeBase/TestData" / name, root / name)
shutil.copyfile(backend / "Tests/Fixtures/prompt-injection.txt", root / "prompt-injection.txt")
paragraph = (
    "The longfixture diagnostic packet contains technical test facts. "
    "The project name is Politicians Never Lie. The game engine is Unity 6. "
    "The backend uses ASP.NET Core. Ollama provides the local language model. "
    "Photon Fusion handles multiplayer connectivity. "
    "The project includes an AI Strategic Commander. "
)
(root / "long-result.txt").write_text(
    "TEST DATA — NOT GAME RULES\n\n" + "\n\n".join(paragraph * 3 for _ in range(10)), encoding="utf-8")
print(root)
