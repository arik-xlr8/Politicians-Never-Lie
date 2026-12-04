using UnityEngine;

// Cosmetic grip on a pose baked from the existing imported rig. One mesh + socket, no new Animator or RPC.
[DefaultExecutionOrder(9000)]
public sealed class HeldFinalePistol : MonoBehaviour
{
    RallyPlayer owner; Transform body,socket,gun; MeshFilter filter; Mesh savedMesh,viewMesh;
    PoliticianMotion motion; bool motionEnabled; GameObject viewArm; FinaleHandPoseData data;
    public bool Attached => socket!=null;
    public Transform Hand => socket;
    public void Present(RallyPlayer winner,Transform pistol,bool active,float elapsed)
    {
        if(winner==null||!winner.IsUsable)return;
        if(owner==null)
        {
            body=winner.transform.Find("Visible Avatar");var identity=body?.GetComponent<PoliticianAvatarPresentation>();
            data=Resources.Load<FinaleHandPoseData>("FinaleHandPose");
            if(identity==null||identity.AppearanceIndex<0||data==null)return;
            owner=winner;gun=pistol;filter=body.GetComponent<MeshFilter>();savedMesh=filter.sharedMesh;
            motion=body.GetComponent<PoliticianMotion>();motionEnabled=motion!=null&&motion.enabled;if(motion!=null)motion.enabled=false;
            filter.sharedMesh=data.poses[identity.AppearanceIndex];
            socket=new GameObject("Finale right hand socket").transform;socket.SetParent(body,false);socket.localPosition=data.hands[identity.AppearanceIndex];
            // Existing pistol has a scaled body; use an unscaled parent so the imported grip stays coherent.
            gun.SetParent(socket,true);gun.localScale*=.45f;gun.localPosition=new Vector3(0,.10f,.1125f);gun.localRotation=Quaternion.identity;gun.gameObject.SetActive(true);
            if(owner.HasInputAuthority)
            {
                // Own full body remains hidden. Render only the existing posed right sleeve/hand in first person.
                viewArm=new GameObject("Local winner sleeve and hand");viewArm.transform.SetParent(body,false);
                // First-person sleeve/hand offset keeps the existing grip above the HUD and away from near clipping.
                // Remote hand pose, network root and camera remain unchanged.
                var firstPersonOffset=new Vector3(0,.12f,.25f);viewArm.transform.localPosition=firstPersonOffset;socket.localPosition+=firstPersonOffset;
                // The baked view contains only vertices weighted to the imported right-arm/hand bones.
                viewMesh=Instantiate(data.firstPersonArms[identity.AppearanceIndex]);
                viewArm.AddComponent<MeshFilter>().sharedMesh=viewMesh;
                viewArm.AddComponent<MeshRenderer>().sharedMaterial=body.GetComponent<Renderer>().sharedMaterial;
            }
        }
        // Authoritative epoch drives the existing recoil, flash, sound and fall; UI input never animates locally.
        float recoil=active&&elapsed>=1&&elapsed<1.4f ? 12*(1-(elapsed-1)/.4f) : 0;
        socket.localRotation=Quaternion.Euler(-recoil,0,0);
    }
    void LateUpdate(){if(owner!=null&&motion!=null)motion.enabled=false;}
    void OnDestroy()
    {
        if(filter!=null)filter.sharedMesh=savedMesh;if(motion!=null)motion.enabled=motionEnabled;
        if(viewArm!=null)Destroy(viewArm);if(viewMesh!=null)Destroy(viewMesh);
        if(socket!=null)Destroy(socket.gameObject);
    }
}
