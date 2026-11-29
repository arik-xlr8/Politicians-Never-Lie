using UnityEngine;

// The disposable runner is a root object so Fusion can retain it across scene loads.
// This local reference preserves ownership without relying on transform parenting.
public sealed class RallySessionLink : MonoBehaviour
{
    public FusionLauncher Launcher { get; set; }
}
