using Fusion;
using UnityEngine;

// Local placeholder stage, driven only by the replicated action epoch. No combat components.
public sealed class RallyWarehouse : MonoBehaviour
{
    Font signFont; Material wall, wood, metal, accent; Transform prop, flag; TextMesh cue, observerCue, bang;
    readonly System.Collections.Generic.List<TextMesh> signs = new System.Collections.Generic.List<TextMesh>();
    FinaleShotPresentation shotPresentation; Transform losingAvatar;
    HeldFinalePistol heldPistol; RallyPlayer winningPlayer;
    public static Vector3 InteractionPoint => new Vector3(0, .1f, 205);
    public static Vector3 Seat(bool winner) => new Vector3(winner ? 0 : 1.5f, .1f, winner ? 201 : 209);
    public static Vector3 Constrain(Vector3 p, bool winner)
    {
        if (!winner) return Seat(false);
        p.x = Mathf.Clamp(p.x,-5,5); p.z = Mathf.Clamp(p.z,200,206.5f);
        if (p.y < -.1f || p.y > .5f) p.y = .1f;
        return p;
    }
    Material Make(Color c) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard")); m.color=c; return m; }
    Transform Box(string name,Vector3 pos,Vector3 size,Material material,bool solid=true)
    {
        var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(transform,false);g.transform.position=pos;g.transform.localScale=size;
        g.GetComponent<Renderer>().sharedMaterial=material;if(!solid)Destroy(g.GetComponent<Collider>());return g.transform;
    }
    TextMesh Sign(string text,Vector3 pos,float size)
    {
        var g=new GameObject("Theatre sign");g.transform.SetParent(transform,false);g.transform.position=pos;g.transform.rotation=Quaternion.identity;
        var t=g.AddComponent<TextMesh>();t.font=signFont;t.GetComponent<Renderer>().sharedMaterial=signFont.material;t.text=text;t.fontSize=64;t.characterSize=size;t.anchor=TextAnchor.MiddleCenter;t.color=Color.white;signs.Add(t);return t;
    }
    void Awake()
    {
        // Keep animated world labels on their own atlas, separate from the IMGUI HUD font.
        signFont=Font.CreateDynamicFontFromOSFont(new[]{"Arial","Liberation Sans"},64);
        wall=Make(new Color(.72f,.76f,.75f));wood=Make(new Color(.48f,.32f,.21f));metal=Make(new Color(.22f,.29f,.32f));accent=Make(new Color(.94f,.67f,.34f));
        Box("Warehouse floor",new Vector3(0,-.25f,205),new Vector3(14,.5f,14),wall);
        Box("Front wall",new Vector3(0,3,198),new Vector3(14,6,.4f),wall);
        Box("Roof",new Vector3(0,6,205),new Vector3(14,.3f,14),wall);
        Box("Back wall",new Vector3(0,3,212),new Vector3(14,6,.4f),wall);
        Box("Side wall",new Vector3(-7,3,205),new Vector3(.4f,6,14),wall);
        Box("Side wall",new Vector3(7,3,205),new Vector3(.4f,6,14),wall);
        Box("Prop stand",new Vector3(0,.55f,205),new Vector3(1.3f,1.1f,.7f),wood);
        prop=Box("Theatrical prop pistol - no weapon logic",new Vector3(0,1.3f,205),new Vector3(.2f,.2f,.8f),metal,false);
        var grip=Box("Prop grip",new Vector3(0,1.08f,204.75f),new Vector3(.18f,.4f,.2f),metal,false);
        grip.SetParent(prop,true);
        heldPistol=gameObject.AddComponent<HeldFinalePistol>();
        prop.gameObject.SetActive(false);
        flag=Box("BANG flag",new Vector3(0,1.65f,205.6f),new Vector3(1.8f,.8f,.05f),accent,false);flag.gameObject.SetActive(false);
        bang=Sign("BANG!",new Vector3(0,1.65f,205.56f),.045f);bang.transform.SetParent(flag,true);
        Sign("SON BİR SEÇİM VAADİ",new Vector3(0,3.6f,211.7f),.045f);
        cue=Sign("İŞARETLİ ALANA YAKLAŞ · SOL TIK",new Vector3(0,2.6f,211.6f),.035f);
        observerCue=Sign("SON PERDE · İZLEYİCİ",new Vector3(0,3,198.3f),.04f);observerCue.transform.rotation=Quaternion.Euler(0,180,0);
        for(int i=0;i<4;i++)Box("Crate",new Vector3(-5+i%2*1.3f,.65f,207+i/2*1.4f),new Vector3(1.2f,1.3f,1.2f),wood);
        Box("Observer mark",new Vector3(1.5f,.02f,209),new Vector3(1.5f,.02f,1.5f),accent,false);
        var light=new GameObject("Stage light");light.transform.SetParent(transform,false);light.transform.position=new Vector3(0,5,205);
        var lamp=light.AddComponent<Light>();lamp.type=LightType.Point;lamp.range=16;lamp.intensity=3;lamp.color=new Color(1,.87f,.67f);
        shotPresentation=gameObject.AddComponent<FinaleShotPresentation>();
        var art=Resources.Load<GameObject>("WarehouseArt");
        if(art!=null)
        {
            // Replace static decoration only. Original colliders, signs, toy prop and action remain intact.
            foreach(var renderer in GetComponentsInChildren<MeshRenderer>())
                if(renderer.GetComponent<TextMesh>()==null && renderer.transform!=prop && renderer.transform!=flag && renderer.name!="Prop grip") renderer.enabled=false;
            Instantiate(art,transform,false);
        }
    }
    public void Present(MatchController match, Camera view)
    {
        if(view!=null)
        {
            // TextMesh renders both faces; one local billboard prevents mirrored overlapping letters.
            var toward=view.transform.position-flag.position;
            bang.transform.position=flag.position+toward.normalized*.06f;
            bang.transform.rotation=Quaternion.LookRotation(-toward);
            foreach(var sign in signs)sign.GetComponent<Renderer>().enabled=Vector3.Dot(view.transform.position-sign.transform.position,-sign.transform.forward)>0;
        }
        bool active=match.Phase==MatchPhase.WarehouseAction;
        float t=active?(match.Runner.Tick.Raw-match.WarehouseActionTick)/(float)match.Runner.TickRate:0;
        flag.gameObject.SetActive(false);
        if(losingAvatar==null)
            foreach(var player in match.Runner.GetAllBehaviours<RallyPlayer>())
                if(player.Object.InputAuthority!=match.ElectionWinner)losingAvatar=player.transform.Find("Visible Avatar");
        if(winningPlayer==null)
            foreach(var player in match.Runner.GetAllBehaviours<RallyPlayer>())
                if(player.Object.InputAuthority==match.ElectionWinner)winningPlayer=player;
        heldPistol.Present(winningPlayer,prop,active,t);

        shotPresentation.Present(active,match.WarehouseActionTick,t,prop,losingAvatar);
        if(active)
        {
            string message=t<1?"SON SEÇİM VAADİ...": "SON SÖZ SÖYLENDİ.";
            if(cue.text!=message)cue.text=message;
            if(observerCue.text!=message)observerCue.text=message;
        }
    }
    void OnDestroy(){Destroy(signFont);Destroy(wall);Destroy(wood);Destroy(metal);Destroy(accent);}
}
