using System;
using UnityEngine;

public static class WarehouseFallChecks
{
    static void Require(bool ok,string reason){if(!ok)throw new Exception("FALL: "+reason);}
    public static void Verify()
    {
        Require(WarehouseFallPresentation.SettledTime<3,"Must settle before existing fade");
        Require(FinaleShotPresentation.FlashVisible(1.05f)&&!FinaleShotPresentation.FlashVisible(1.2f),"Flash changed");
        Require(FinaleShotPresentation.ImpactVisible(1.2f)&&!FinaleShotPresentation.ImpactVisible(1.6f),"Impact changed");
        var data=Resources.Load<PoliticianMotionData>("PoliticianMotion");
        Require(data!=null&&data.Valid,"Missing motion samples");
        for(int variant=0;variant<2;variant++)
        {
            var root=new GameObject("TEST root"); root.transform.SetPositionAndRotation(RallyWarehouse.Seat(false),Quaternion.Euler(0,180,0));
            var body=new GameObject("TEST body");body.transform.SetParent(root.transform,false);
            var identity=body.AddComponent<PoliticianAvatarPresentation>();
            typeof(PoliticianAvatarPresentation).GetProperty("AppearanceIndex").SetValue(identity,variant);
            var mesh=body.GetComponent<MeshFilter>();mesh.sharedMesh=data.poses[variant*48];var original=mesh.sharedMesh;
            body.GetComponent<Renderer>().enabled=false;
            var go=new GameObject("TEST fall");var fall=go.AddComponent<WarehouseFallPresentation>();
            try
            {
                fall.Present(false,100,2,body.transform);fall.Present(true,100,1,body.transform);
                fall.Present(true,100,float.NaN,body.transform);fall.Present(true,100,float.PositiveInfinity,body.transform);
                Require(!fall.Started,"Premature fall");
                for(int i=0;i<=150;i++)
                {
                    fall.Present(true,100,1.06f+i*.01f,body.transform);
                    float min=float.PositiveInfinity,max=float.NegativeInfinity;
                    foreach(var vertex in mesh.sharedMesh.vertices){var world=body.transform.TransformPoint(vertex);float y=world.y;min=Mathf.Min(min,y);max=Mathf.Max(max,y);Require(world.z<211.8f&&world.x<3&&world.x>0,"Outside clear floor footprint");}
                    Require(min>=WarehouseFallPresentation.FloorHeight-.001f,"Mesh penetrated floor "+min);
                    if(fall.Settled)Require(max<.7f&&Mathf.Abs(min-WarehouseFallPresentation.FloorHeight)<.001f,"Not grounded horizontal body");
                }
                var position=body.transform.position;var rotation=body.transform.rotation;
                fall.Present(true,99,1.1f,body.transform);fall.Present(true,101,1.1f,body.transform);fall.Present(true,100,1.2f,body.transform);
                Require(fall.Starts==1&&fall.Settled&&body.transform.position==position&&body.transform.rotation==rotation,"Replay/rewind");
                Require(root.transform.position==RallyWarehouse.Seat(false),"Network root moved");
                fall.Restore();Require(mesh.sharedMesh==original&&!body.GetComponent<Renderer>().enabled&&body.transform.localPosition==Vector3.zero&&body.transform.localRotation==Quaternion.identity,"Cleanup");
                var late=go.AddComponent<WarehouseFallPresentation>();
                late.Present(true,100,5,body.transform);
                Require(Vector3.Distance(body.transform.position,position)<.0001f&&Quaternion.Angle(body.transform.rotation,rotation)<.01f,"Late observer final pose mismatch");
                late.Present(false,100,0,body.transform);Require(late.Settled,"Inactive sample restored standing");late.Restore();
                Debug.Log("WAREHOUSE FALL CHECK PASS variant="+variant+" 151 floor samples, horizontal rest, no rewind/restart, root unchanged, restore");
            }
            finally {UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
