using UnityEngine;

// Project-local baked views of the imported rig/animations. No NPC gameplay data.
[PreferBinarySerialization]
public sealed class RallyCrowdModels : ScriptableObject
{
    public const int Variants=6, States=2, Frames=16, Cohorts=3;
    public Mesh[] poses;
    public Material[] materials;
    public float[] durations;
    public string[] sources;
    public bool Valid => poses!=null && poses.Length==Variants*States*Frames && materials!=null && materials.Length==Variants && durations!=null && durations.Length==Variants*States;
    public Mesh Pose(int variant,int state,int frame) => poses[(variant*States+state)*Frames+frame];
}
