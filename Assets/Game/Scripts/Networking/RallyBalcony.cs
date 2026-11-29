using UnityEngine;

// Visual-only audience. No campaign NPC state, evaluation or voting component.
public sealed class RallyBalcony : MonoBehaviour
{
    Material stone, blue, skin;
    readonly Transform[] arms = new Transform[100];
    bool celebrating;
    FinaleBalconyPresentation presentation;
    public static Vector3 Seat(bool winner) => new Vector3(winner ? -1 : 3, 4.05f, 142.6f);
    public static Vector3 Constrain(Vector3 p)
    { p.x=Mathf.Clamp(p.x,-6,6);p.z=Mathf.Clamp(p.z,138,143);if(p.y<3.75f||p.y>4.5f)p.y=4.05f;return p; }
    Material Make(Color c) { var m=new Material(Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard"));m.color=c;return m; }
    Transform Shape(string name, PrimitiveType shape, Vector3 pos, Vector3 scale, Material m, bool solid=false)
    {
        var g=GameObject.CreatePrimitive(shape);g.name=name;g.transform.SetParent(transform,false);g.transform.position=pos;g.transform.localScale=scale;
        g.GetComponent<Renderer>().sharedMaterial=m;if(!solid)Destroy(g.GetComponent<Collider>());return g.transform;
    }
    void Awake()
    {
        stone=Make(new Color(.81f,.82f,.79f));blue=Make(new Color(.22f,.44f,.58f));skin=Make(new Color(.70f,.50f,.37f));
        Shape("Balcony platform",PrimitiveType.Cube,new Vector3(0,3.75f,141),new Vector3(14,.5f,8),stone,true);
        Shape("Front railing",PrimitiveType.Cube,new Vector3(0,4.65f,144.5f),new Vector3(14,.12f,.16f),blue,true);
        Shape("Celebration plaza",PrimitiveType.Cube,new Vector3(0,-.3f,157),new Vector3(28,.5f,28),stone,true);
        Shape("Victory lectern",PrimitiveType.Cube,new Vector3(-1,4.45f,144),new Vector3(1.2f,.9f,.6f),blue,true);
        for(int i=0;i<100;i++)
        {
            Vector3 pos=new Vector3((i%10-4.5f)*1.8f,0,149+i/10*1.7f);
            Shape("Celebrating spectator",PrimitiveType.Capsule,pos+Vector3.up*.8f,new Vector3(.55f,.7f,.55f),blue);
            Shape("Head",PrimitiveType.Sphere,pos+Vector3.up*1.7f,Vector3.one*.42f,skin);
            arms[i]=Shape("Raised cheering arms",PrimitiveType.Cube,pos+Vector3.up*1.5f,new Vector3(1.1f,.15f,.15f),skin);
        }
        var art=Resources.Load<GameObject>("VictoryBalconyArt");
        if(art!=null)
        {
            foreach(var renderer in GetComponentsInChildren<Renderer>())renderer.enabled=false;
            presentation=Instantiate(art,transform,false).GetComponent<FinaleBalconyPresentation>();
        }
    }
    public void SetCelebrating(bool active,int start,int tick,int rate)
    {
        celebrating=active; // Applause is mixed by the local presentation audio manager.
        if(presentation!=null) { presentation.Celebrate(active,(tick-start)/(float)rate);return; }
        if(!active)return;
        float t=(tick-start)/(float)rate;
        for(int i=0;i<arms.Length;i++)arms[i].localRotation=Quaternion.Euler(0,0,Mathf.Sin(t*9+i*1.7f)*35);
    }
    void OnDestroy() { Destroy(stone);Destroy(blue);Destroy(skin); }
}
