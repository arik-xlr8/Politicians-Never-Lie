using UnityEngine;

[PreferBinarySerialization]
public sealed class PoliticianMotionData : ScriptableObject
{
    public const int Frames=16,States=3;
    public Mesh[] poses;
    public float[] durations;
    public bool Valid=>poses!=null&&poses.Length==2*States*Frames&&durations!=null&&durations.Length==States;
}
