using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class Phase5AAssets
{
 public static void Inspect()
 {
  var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RallyVisualPhase1Build.People+"Prefabs/normal man c.prefab"));
  foreach(var a in go.GetComponentsInChildren<Animator>())a.enabled=false;
  AssetDatabase.LoadAssetAtPath<AnimationClip>(RallyVisualPhase1Build.People+"Prefabs/Animations/normal idle.anim").SampleAnimation(go,0);
  foreach(var t in go.GetComponentsInChildren<Transform>())Debug.Log("PHASE5A RIG "+t.name+" parent="+t.parent?.name+" at="+go.transform.InverseTransformPoint(t.position));
  UnityEngine.Object.DestroyImmediate(go);
 }
 public static void Prepare()
 {
  string path="Assets/Game/Art/Prefabs/Characters/Resources/FinaleHandPose.asset";
  var existing=AssetDatabase.LoadAssetAtPath<FinaleHandPoseData>(path);
  if(existing!=null && existing.firstPersonArms!=null && existing.firstPersonArms.Length==2 && existing.firstPersonArms.All(m=>m!=null))return;
  if(existing!=null)AssetDatabase.DeleteAsset(path);
  var go=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(RallyVisualPhase1Build.People+"Prefabs/normal man c.prefab"));
  foreach(var a in go.GetComponentsInChildren<Animator>())a.enabled=false;
  AssetDatabase.LoadAssetAtPath<AnimationClip>(RallyVisualPhase1Build.People+"Prefabs/Animations/normal idle.anim").SampleAnimation(go,0);
  var skin=go.GetComponentInChildren<SkinnedMeshRenderer>();var baked=new Mesh();skin.BakeMesh(baked);
  Func<Vector3,Vector3> toLocal=v=>go.transform.InverseTransformPoint(skin.transform.TransformPoint(v));
  var neutral=baked.vertices.Select(toLocal).ToArray();var bounds=new Bounds(neutral[0],Vector3.zero);foreach(var v in neutral)bounds.Encapsulate(v);
  float scale=1.72f/bounds.size.y;Vector3 offset=Vector3.up*bounds.min.y;
  var transforms=go.GetComponentsInChildren<Transform>();
  var upper=transforms.Single(t=>t.name=="UpperArm.R");var lower=transforms.Single(t=>t.name=="LowerArm.R");
  var hand=transforms.Single(t=>t.name=="Hand.R");var fingers=transforms.Single(t=>t.name=="Fingers.R");
  upper.rotation=Quaternion.FromToRotation(lower.position-upper.position,new Vector3(.09f,.26f,.25f))*upper.rotation;
  lower.rotation=Quaternion.FromToRotation(hand.position-lower.position,new Vector3(.015f,.09f,.22f))*lower.rotation;
  hand.rotation=Quaternion.FromToRotation(fingers.position-hand.position,new Vector3(0,-.16f,.015f))*hand.rotation;
  skin.BakeMesh(baked);var posed=baked.vertices.Select(toLocal).ToArray();
  // BakeMesh coordinates include the imported skin scale; derive the socket from the actual weighted palm vertices.
  var weights=skin.sharedMesh.boneWeights;int hi=Array.IndexOf(skin.bones,hand);Vector3 grip=Vector3.zero;float total=0;
  for(int v=0;v<weights.Length;v++)
  {
   var w=weights[v];float value=(w.boneIndex0==hi?w.weight0:0)+(w.boneIndex1==hi?w.weight1:0)+(w.boneIndex2==hi?w.weight2:0)+(w.boneIndex3==hi?w.weight3:0);
   grip+=((posed[v]-offset)*scale)*value;total+=value;
  }
  if(total<=0)throw new Exception("Imported right hand has no skin weights");grip/=total;
  Debug.Log("PHASE5A BAKE bounds="+bounds+" scale="+scale+" handWeights="+total+" grip="+grip);

  var data=ScriptableObject.CreateInstance<FinaleHandPoseData>();data.poses=new Mesh[2];data.firstPersonArms=new Mesh[2];data.hands=new Vector3[2];AssetDatabase.CreateAsset(data,path);
  for(int variant=0;variant<2;variant++)
  {
   var source=AssetDatabase.LoadAssetAtPath<Mesh>(PoliticianVisualChecks.Art+(variant==0?"PoliticianA":"PoliticianB")+".asset");
   var rest=source.vertices;var arm=new bool[rest.Length];float width=variant==0?1.13f:1.02f;
   for(int i=0;i<rest.Length;i++)
   {
    var point=rest[i];point.x/=width;float best=float.MaxValue;int nearest=0;
    for(int j=0;j<neutral.Length;j++){float d=(point-(neutral[j]-offset)*scale).sqrMagnitude;if(d<best){best=d;nearest=j;}}
    var weight=weights[nearest];
    Func<int,bool> rightArm=b=>skin.bones[b]==upper||skin.bones[b]==lower||skin.bones[b]==hand||skin.bones[b]==fingers;
    arm[i]=(rightArm(weight.boneIndex0)?weight.weight0:0)+(rightArm(weight.boneIndex1)?weight.weight1:0)+(rightArm(weight.boneIndex2)?weight.weight2:0)+(rightArm(weight.boneIndex3)?weight.weight3:0)>.4f;
    Vector3 delta=(posed[nearest]-neutral[nearest])*scale;delta.x*=width;rest[i]+=delta;
   }
   var mesh=UnityEngine.Object.Instantiate(source);mesh.name="Politician "+variant+" imported right-hand finale pose";mesh.vertices=rest;mesh.RecalculateNormals();mesh.RecalculateBounds();
   data.poses[variant]=mesh;data.hands[variant]=new Vector3(grip.x*width,grip.y,grip.z);AssetDatabase.AddObjectToAsset(mesh,data);
   var sleeve=UnityEngine.Object.Instantiate(mesh);sleeve.name="Politician "+variant+" rig-weighted right sleeve and hand";
   var triangles=mesh.triangles;var kept=new System.Collections.Generic.List<int>();
   for(int i=0;i<triangles.Length;i+=3)if(arm[triangles[i]]&&arm[triangles[i+1]]&&arm[triangles[i+2]]){kept.Add(triangles[i]);kept.Add(triangles[i+1]);kept.Add(triangles[i+2]);}
   if(kept.Count<60)throw new Exception("Incomplete imported arm weights");sleeve.triangles=kept.ToArray();data.firstPersonArms[variant]=sleeve;AssetDatabase.AddObjectToAsset(sleeve,data);
   Debug.Log("PHASE5A ARM variant="+variant+" triangles="+kept.Count/3);
   Debug.Log("PHASE5A HAND variant="+variant+" socket="+data.hands[variant]+" vertices="+rest.Length);
  }
  EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();UnityEngine.Object.DestroyImmediate(go);UnityEngine.Object.DestroyImmediate(baked);
 }
}

