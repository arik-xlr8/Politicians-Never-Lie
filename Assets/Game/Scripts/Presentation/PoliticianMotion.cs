using UnityEngine;

// Imported animation samples on the existing single visible mesh. Never touches the Fusion root.
public sealed class PoliticianMotion : MonoBehaviour
{
    RallyPlayer player;PoliticianAvatarPresentation identity;MeshFilter filter;Renderer visible;
    PoliticianMotionData data;Mesh original,animated;Vector3[][] poses,normals;Vector3[] vertices,shading;
    Vector3 previous;float travel,nextStep;int side;bool located;
    public int Footsteps {get;private set;}
    public int MotionState {get;private set;}
    public static bool Walking(float distance,float seconds,bool allowed)=>allowed&&seconds>0&&distance>.0005f&&distance<1.2f&&distance/seconds>.15f;
    void Awake()
    {
        player=GetComponentInParent<RallyPlayer>();identity=GetComponent<PoliticianAvatarPresentation>();
        filter=GetComponent<MeshFilter>();visible=GetComponent<Renderer>();
        data=Resources.Load<PoliticianMotionData>("PoliticianMotion");
    }
    void Initialize()
    {
        original=filter.sharedMesh;animated=Instantiate(original);animated.MarkDynamic();filter.sharedMesh=animated;
        vertices=animated.vertices;shading=animated.normals;poses=new Vector3[48][];normals=new Vector3[48][];
        for(int i=0;i<48;i++){var mesh=data.poses[identity.AppearanceIndex*48+i];poses[i]=mesh.vertices;normals[i]=mesh.normals;}
    }
    void LateUpdate()
    {
        if(player==null||!player.IsUsable||identity.AppearanceIndex<0)return;
        var match=PresentationAudio.Instance!=null?PresentationAudio.Instance.GetComponent<FusionLauncher>().ActiveMatch:null;
        Vector3 at=player.transform.position;float delta=located?Vector2.Distance(new Vector2(previous.x,previous.z),new Vector2(at.x,at.z)):0;
        previous=at;located=true;
        bool walking=Walking(delta,Time.deltaTime,match!=null&&match.CanMovePlayer(player.Object.InputAuthority));
        if(walking)
        {
            travel+=delta;
            if(travel>=1.5f&&Time.unscaledTime>=nextStep){travel=0;nextStep=Time.unscaledTime+.25f;Footsteps++;PresentationAudio.Instance?.Effect(9+(side++%2),at,.4f);}
        }
        else travel=0;
        if(data==null||!data.Valid||!visible.enabled)return; // Hidden own mesh has no animation work.
        if(animated==null)Initialize();
        bool speaking=match!=null&&((match.Phase==MatchPhase.RallySpeech&&(player.Role==RallyRole.Speaker||player.Role==RallyRole.Audience))||
            (match.Phase==MatchPhase.BalconySpeech&&player.Role==RallyRole.BalconyWinner)||
            (match.Phase==MatchPhase.RunoffSpeech&&match.RunoffSpeaker==player.Object.InputAuthority));
        MotionState=walking?1:speaking?2:0;
        float pose=Mathf.Repeat(Time.time/data.durations[MotionState],1)*16;int f=(int)pose;
        int a=MotionState*16+f,b=MotionState*16+(f+1)%16;float blend=pose-f,smooth=1-Mathf.Exp(-18*Time.deltaTime);
        for(int i=0;i<vertices.Length;i++)
        { vertices[i]=Vector3.Lerp(vertices[i],Vector3.Lerp(poses[a][i],poses[b][i],blend),smooth);shading[i]=Vector3.Lerp(shading[i],Vector3.Lerp(normals[a][i],normals[b][i],blend),smooth).normalized; }
        animated.vertices=vertices;animated.normals=shading;
        // Imported local poses stay within this conservative avatar-only culling volume.
        animated.bounds=new Bounds(new Vector3(0,.9f,0),new Vector3(2,2.5f,2));
    }
    void OnDestroy(){if(filter!=null&&original!=null)filter.sharedMesh=original;if(animated!=null)Destroy(animated);}
}
