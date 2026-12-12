using UnityEngine;
using System;
using System.Collections.Generic;

namespace Rally
{
    // FBX contains named skinned parts. All poses are relative to imported rest axes.
    // A one metre reference tripod is exported with every asset to handle FBX axis conversion.
    public sealed partial class RallyGame
    {
        readonly ClubRig[] models=new ClubRig[4];
        readonly Dictionary<string,Material> swatches=new Dictionary<string,Material>();
        readonly float[] tagHeights=new float[4];
        static readonly float[] Crown={1.61f,1.598f,1.68f,1.707f,1.71f,2.217f,1.62f,1.686f,1.70f,1.677f,1.503f,1.528f,1.505f,1.68f,1.561f,1.751f};
        Transform park;
        bool triedPark;
        float motionTime;

        static Transform Named(Transform[] nodes,string name)
        {
            foreach(Transform t in nodes) if(t.name==name||t.name==name.Replace('.','_'))return t;
            return null;
        }
        static bool Align(Transform parent)
        {
            var all=parent.GetComponentsInChildren<Transform>(true);
            Transform origin=Named(all,"RC_Origin"),up=Named(all,"RC_Up"),front=Named(all,"RC_Forward");
            if(!origin || !up || !front) return false;
            Vector3 zero=parent.InverseTransformPoint(origin.position);
            Vector3 top=parent.InverseTransformPoint(up.position)-zero;
            Vector3 direction=parent.InverseTransformPoint(front.position)-zero;
            if(top.sqrMagnitude<.0000001f||direction.sqrMagnitude<.0000001f)return false;
            parent.localRotation=Quaternion.Inverse(Quaternion.LookRotation(direction,top));
            parent.localScale=Vector3.one/top.magnitude;
            parent.localPosition=-(parent.localRotation*zero)/top.magnitude;
            return true;
        }
        Transform Import(string key,Transform parent)
        {
            GameObject source=Resources.Load<GameObject>("Rally3D/"+key);
            if(!source)return null;
            Transform root=new GameObject("Model "+key).transform;
            root.SetParent(parent,false);
            GameObject model=Instantiate(source,root,false);
            foreach(var animator in model.GetComponentsInChildren<Animator>(true))animator.enabled=false;
            if(!Align(root)){
                Debug.LogWarning("Rally3D "+key+" 缺少坐标参照点，已回退到原版显示。");
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
                return null;
            }
            foreach(Renderer r in root.GetComponentsInChildren<Renderer>(true)){
                var mm=r.sharedMaterials;
                for(int j=0;j<mm.Length;j++){
                    if(mm[j]==null)continue;
                    string name=mm[j].name;
                    int start=name.IndexOf("RC_",StringComparison.Ordinal);
                    if(start<0 || name.Length<start+9)continue;
                    string label=name.Substring(start);
                    Material mat;
                    if(!swatches.TryGetValue(label,out mat)){
                        Color color;
                        int first=label[3]=='#'?4:3;
                        if(label.Length<first+6||!ColorUtility.TryParseHtmlString("#"+label.Substring(first,6),out color))continue;
                        mat=new Material(mm[j]){name=label};
                        if(mat.HasProperty("_Color"))mat.color=color;
                        if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",color);
                        bool shiny=label.Contains("_Eye")||label.Contains("_Gloss");
                        if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",label.Contains("_Brass")?.61f:0);
                        if(mat.HasProperty("_Glossiness"))mat.SetFloat("_Glossiness",shiny?.8f:label.Contains("_Court")?.15f:.4f);
                        swatches.Add(label,mat);
                    }
                    mm[j]=mat;
                }
                r.sharedMaterials=mm;
            }
            return root;
        }
        bool PreparePark()
        {
            if(!triedPark){
                triedPark=true;
                park=Import("SportPark",transform);
                if(park!=null){
                    var sun=new GameObject("Club • sunshine").AddComponent<Light>();
                    sun.transform.SetParent(transform,false);
                    sun.type=LightType.Directional;
                    sun.transform.rotation=Quaternion.LookRotation(new Vector3(.6f,-1,.72f));
                    sun.color=new Color(1,.956f,.875f);
                    sun.intensity=1.16f;
                    sun.shadows=LightShadows.Soft;
                    sun.shadowStrength=.66f;
                    sun.shadowBias=.025f;
                    RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
                    RenderSettings.ambientSkyColor=new Color(.79f,.85f,.90f);
                    RenderSettings.ambientEquatorColor=new Color(.62f,.60f,.55f);
                    RenderSettings.ambientGroundColor=new Color(.5f,.44f,.39f);
                    lens.backgroundColor=Tint("ABDDE5");
                    lens.nearClipPlane=.38f;
                    lens.farClipPlane=115;
                    park.gameObject.SetActive(!selecting);
                }
            }
            if(!park)return false;
            park.localPosition=new Vector3(pickle?16.2f:bad?-16.2f:0,0,0);
            return true;
        }

        // The rest basis avoids assumptions about FBX pre-rotations or bone roll.
        struct Pivot
        {
            Transform node;
            Quaternion rest,basis;
            public Pivot(Transform t,Transform actor){
                node=t;rest=t?t.localRotation:Quaternion.identity;
                basis=t?Quaternion.Inverse(actor.rotation)*t.rotation:Quaternion.identity;
            }
            public void Pose(float x,float y,float z){
                if(node)node.localRotation=rest*Quaternion.Inverse(basis)*Quaternion.Euler(x,y,z)*basis;
            }
        }
        sealed class ClubRig
        {
            public readonly int animal;
            public readonly Transform model;
            public readonly bool valid;
            readonly Renderer[] kits=new Renderer[12],moods=new Renderer[9],sports=new Renderer[3];
            readonly Pivot chest,head,arm,fore,hand,other,elbow,legR,legL,footR,footL;
            readonly Pivot[] plume=new Pivot[6];
            int shirt=-1,face=-1,racket=-1;
            static void Register(string name,Renderer r,Renderer[] choices,string prefix){
                int at=name.IndexOf(prefix,StringComparison.Ordinal);
                if(at<0)return;
                int i;
                int index=at+prefix.Length;
                if(name.Length>=index+2 && int.TryParse(name.Substring(index,2),out i) && i>0 && i<=choices.Length)
                    choices[i-1]=r;
            }
            public ClubRig(RallyGame game,Transform actor,int id){
                animal=id;
                model=game.Import(Types[id],actor);
                if(!model)return;
                foreach(var renderer in model.GetComponentsInChildren<Renderer>(true)){
                    var skin=renderer as SkinnedMeshRenderer;
                    string key=renderer.name;
                    if(skin!=null && skin.sharedMesh!=null && !key.StartsWith("Kit_") && !key.StartsWith("Face_") && !key.StartsWith("Sport_"))
                        key=skin.sharedMesh.name;
                    Register(key,renderer,kits,"Kit_");
                    Register(key,renderer,moods,"Face_");
                    Register(key,renderer,sports,"Sport_");
                    // The head and racket occasionally leave the rest-pose bounds.
                    if(skin!=null)skin.updateWhenOffscreen=true;
                }
                Transform[] bones=model.GetComponentsInChildren<Transform>(true);
                if(Array.Exists(kits,m=>!m)||Array.Exists(moods,m=>!m)||Array.Exists(sports,m=>!m)||
                   !Named(bones,"Hand.R")||!Named(bones,"Head")){
                    Debug.LogWarning("Rally3D "+Types[id]+" 导入的换装网格或骨骼不完整，已回退到分层球员。");
                    model.gameObject.SetActive(false);
                    return;
                }
                chest=new Pivot(Named(bones,"Chest"),actor);
                head=new Pivot(Named(bones,"Head"),actor);
                arm=new Pivot(Named(bones,"Upper.R"),actor);
                fore=new Pivot(Named(bones,"Fore.R"),actor);
                hand=new Pivot(Named(bones,"Hand.R"),actor);
                other=new Pivot(Named(bones,"Upper.L"),actor);
                elbow=new Pivot(Named(bones,"Fore.L"),actor);
                legR=new Pivot(Named(bones,"Thigh.R"),actor);
                legL=new Pivot(Named(bones,"Thigh.L"),actor);
                footR=new Pivot(Named(bones,"Shoe.R"),actor);
                footL=new Pivot(Named(bones,"Shoe.L"),actor);
                for(int j=0;j<plume.Length;j++)plume[j]=new Pivot(Named(bones,"Tail.0"+(j+1)),actor);
                valid=true;
            }
            public void Dress(int k,int f,int s){
                if(shirt==k&&face==f&&racket==s)return;
                shirt=k;face=f;racket=s;
                for(int i=0;i<kits.Length;i++)kits[i].enabled=i==k;
                for(int i=0;i<moods.Length;i++)moods[i].enabled=i==f;
                for(int i=0;i<sports.Length;i++)sports[i].enabled=i==s;
            }
            public void Move(float time,float stride,float swing,float reach){
                float phase=time*15;
                float step=stride*Mathf.Sin(phase),breath=Mathf.Sin(time*3);
                chest.Pose(3*stride,-19*swing,1.8f*breath);
                head.Pose(-3*stride,11*swing,-2.1f*breath);
                arm.Pose(-7-9*reach,-13-42*swing,13+7*step+16*swing);
                fore.Pose(-2-5*reach,-12-9*swing,6+12*swing);
                hand.Pose(5,-10*swing,6*reach-16*swing);
                other.Pose(13*step,12+11*swing,-12-4*breath-12*swing);
                elbow.Pose(4,13,-12);
                legR.Pose(28*step,0,0);
                legL.Pose(-28*step,0,0);
                footR.Pose(-24*step,0,0);
                footL.Pose(24*step,0,0);
                for(int j=0;j<plume.Length;j++){
                    float wave=Mathf.Sin(4*time-.54f*j);
                    plume[j].Pose(1.5f*wave,2.6f*wave,1.4f*wave+step);
                }
            }
        }
        bool Show3D(int id,int species,int uniform)
        {
            var root=avatars[id];
            ClubRig model=models[id];
            if(model==null||model.animal!=species){
                if(model!=null&&model.model!=null){
                    model.model.gameObject.SetActive(false);
                    Destroy(model.model.gameObject);
                }
                model=models[id]=new ClubRig(this,root,species);
                for(int j=0;j<3;j++)pieces[id,j].enabled=!model.valid;
            }
            if(!model.valid)return false;
            model.Dress(uniform,id==0?player.Expression:0,bad?2:pickle?1:0);
            bool moving=game.State==Round.Phase.Flight;
            float stride=moving?Mathf.Clamp01(game.Speed[id]/4f):0;
            float hit=moving&&id==game.Striker?Mathf.Max(0,1-game.Age/.29f):0;
            float back=moving&&id==game.Receiver?Mathf.Clamp01(1-(game.Duration-game.Age)/.23f):0;
            float side=(id%2==0)?1:-1;
            float bob=.064f*stride*Mathf.Abs(Mathf.Sin(15*motionTime));
            root.localScale=Vector3.one*OnCourtScale;
            root.rotation=Quaternion.Euler(0,side>0?0:180,0);
            root.position=new Vector3(game.PlayerX[id]-side*1.12f,.02f+bob,game.PlayerZ[id]-side*.47f);
            tagHeights[id]=(Crown[species]+.04f)*OnCourtScale;
            model.Move(motionTime,stride,hit-.52f*back,(bad?.8f:.09f)+hit*.2f);
            return true;
        }
        void ReleaseSwatches(){
            foreach(var paint in swatches.Values)if(paint!=null)Destroy(paint);
        }
    }
}
