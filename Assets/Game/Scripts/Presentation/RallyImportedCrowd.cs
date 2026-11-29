using UnityEngine;
using UnityEngine.Rendering;

// Batches all 100 public presentation positions into at most 36 instanced groups.
// Animation was sampled in the Editor; no per-NPC Animator, collider or network object.
public sealed class RallyImportedCrowd
{
    const int Groups=RallyCrowdModels.Variants*RallyCrowdModels.States*RallyCrowdModels.Cohorts;
    readonly RallyCrowdModels data;
    readonly Bounds worldBounds;
    readonly Matrix4x4[][] matrices=new Matrix4x4[Groups][];
    readonly int[] counts=new int[Groups];
    readonly MaterialPropertyBlock[] blocks=new MaterialPropertyBlock[Groups];
    public int DrawCalls { get; private set; }
    public RallyImportedCrowd(RallyCrowdModels models, Bounds? bounds = null)
    {
        data=models;
        worldBounds=bounds ?? new Bounds(new Vector3(0,1,-4),new Vector3(24,5,18));
        for(int i=0;i<Groups;i++){matrices[i]=new Matrix4x4[100];blocks[i]=new MaterialPropertyBlock();}
    }
    public void Begin(){System.Array.Clear(counts,0,counts.Length);DrawCalls=0;}
    public void Add(int npc,Vector3 at,Quaternion turn,int reaction,float time)
    {
        int variant=npc%RallyCrowdModels.Variants,state=reaction==2?1:0,cohort=npc/RallyCrowdModels.Variants%RallyCrowdModels.Cohorts;
        int group=(variant*RallyCrowdModels.States+state)*RallyCrowdModels.Cohorts+cohort;
        // Negative public reaction retains simple restrained body language, never an invented score.
        if(reaction==1)turn*=Quaternion.Euler(4,Mathf.Sin(time*3+npc)*7,0);
        matrices[group][counts[group]++]=Matrix4x4.TRS(at,turn,Vector3.one);
    }
    public void Draw(float time)
    {
        for(int i=0;i<Groups;i++)
        {
            if(counts[i]==0)continue;
            int pair=i/RallyCrowdModels.Cohorts,variant=pair/RallyCrowdModels.States,state=pair%RallyCrowdModels.States;
            float pose=Mathf.Repeat(time/data.durations[pair]+(i%RallyCrowdModels.Cohorts)/3f,1)*RallyCrowdModels.Frames;
            int frame=Mathf.FloorToInt(pose);blocks[i].SetFloat("_PoseBlend",pose-frame);
            var parameters=new RenderParams(data.materials[variant]) { matProps=blocks[i],worldBounds=worldBounds,shadowCastingMode=ShadowCastingMode.Off,receiveShadows=false };
            Graphics.RenderMeshInstanced(parameters,data.Pose(variant,state,frame),0,matrices[i],counts[i]);DrawCalls++;
        }
    }
}
