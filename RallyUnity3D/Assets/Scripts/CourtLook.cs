using System;
using UnityEngine;

namespace Rally
{
    // Swatches are authored in display sRGB. Exposure is in photographic stops.
    public struct CourtLook
    {
        public float exposure, ink, shade, print;
        public bool baseline;
        public static CourtLook Poster => new CourtLook { ink=1, shade=.55f, print=.85f };
        public static CourtLook Read()
        {
            var v=Poster;
            v.exposure=PlayerPrefs.GetFloat("RallyEV",v.exposure);
            v.ink=PlayerPrefs.GetFloat("RallyInk",v.ink);
            v.shade=PlayerPrefs.GetFloat("RallyShade",v.shade);
            v.print=PlayerPrefs.GetFloat("RallyPrint",v.print);
            v.baseline=PlayerPrefs.GetInt("RallyCamera",0)==1;
            return v;
        }
        public void Save()
        {
            PlayerPrefs.SetFloat("RallyEV",exposure);
            PlayerPrefs.SetFloat("RallyInk",ink);
            PlayerPrefs.SetFloat("RallyShade",shade);
            PlayerPrefs.SetFloat("RallyPrint",print);
            PlayerPrefs.SetInt("RallyCamera",baseline ? 1 : 0);
            PlayerPrefs.Save();
        }

        // The canvas edition used a rotation of 1.02 radians and a vertical scale of .64.
        public const float Pitch=39.79182f, Yaw=-58.441695f;
        public static float HalfHeight(bool small,float aspect)
        {
            // The FBX includes run-off space. Reserve space for the fence, scoreboard
            // and bottom controls even when the view is resized during a rally.
            double w=small?5.8:8.7, d=small?10.3:15.5;
            double halfX=w*Math.Cos(1.02)+d*Math.Sin(1.02);
            double halfY=.64*(w*Math.Sin(1.02)+d*Math.Cos(1.02));
            return (float)Math.Max((halfX+.38)/Math.Max(.1,aspect),(halfY+1.04)/.80);
        }
    }

    public sealed partial class RallyGame
    {
        public static RallyGame Current {get;private set;}
        public CourtLook Look {get;private set;}
        public bool ViewingCourt => !selecting;
        // The Game view can lose focus when the controls are docked alongside it.
        // Keep the pause overlay off the court while the editor sliders have focus.
        public static bool PreviewingLook {get;set;}
        public bool IsPosterPreview {get;private set;}
        #if UNITY_EDITOR
        public const string PreviewKey="Rally.Club.PosterPreview";
        public bool InLobby => panel==Panel.Start;
        public void PreviewPoster()
        {
            if(!InLobby)return;
            var v=Look; v.baseline=false;
            ApplyLook(v,false);
            pickle=bad=coop=dual=false;
            pairs=true;
            panel=Panel.Court;
            NewMatch();
            IsPosterPreview=paused=true;
        }
        #endif
        void EndPosterPreview(bool play)
        {
            IsPosterPreview=paused=false;
            if(!play)panel=Panel.Start;
        }
        bool baseline => Look.baseline;
        Shader printShader;
        Material paper;
        Renderer[] parkParts;
        bool tuning;
        const string ClubInk="ClubInk";

        void InitLook()
        {
            Current=this;
            Look=CourtLook.Read();
            lens.allowHDR=false;
            lens.nearClipPlane=.38f;
            lens.farClipPlane=115;
            printShader=Resources.Load<Shader>(ClubInk);
            if(!printShader || !printShader.isSupported){
                printShader=null;
                Debug.LogWarning("ClubInk 无法使用，已启用纯色材质。");
            }
            var background=Resources.Load<Shader>("ClubPaper");
            if(background && background.isSupported){
                paper=new Material(background);
                var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
                quad.name="Club • paper";
                Destroy(quad.GetComponent<Collider>());
                quad.transform.SetParent(lens.transform,false);
                quad.transform.localPosition=Vector3.forward*80;
                quad.GetComponent<Renderer>().sharedMaterial=paper;
            }
            ApplyLook(Look,false);
        }
        public void ApplyLook(CourtLook v,bool save=true)
        {
            Look=v;
            if(save)v.Save();
            // The HUD is drawn later in IMGUI and remains independent of the scene exposure.
            Shader.SetGlobalVector("_RallyLook",new Vector4(
                Mathf.Pow(2,v.exposure/2.2f),v.ink,v.shade,v.print));
            lens.backgroundColor=Tint(baseline?"B6D4D3":"FAEBC9");
            UpdateCourtLayers();
        }
        void UpdateCourtLayers()
        {
            bool small=pickle||bad;
            Shader.SetGlobalVector("_RallyCourt",new Vector4(small?5.8f:8.7f,
                small?10.3f:15.5f,baseline?0:1,bad?2:pickle?1:0));
            if(parkParts==null)return;
            string court=bad?"Park_Badminton":pickle?"Park_Pickleball":"Park_Tennis";
            bool found=false;
            foreach(var part in parkParts){
                bool active=part.name.StartsWith(court,StringComparison.Ordinal);
                found|=active;
                part.enabled=baseline||active;
            }
            if(!found)foreach(var part in parkParts)part.enabled=true;
        }
        void FramePoster()
        {
            lens.transform.rotation=Quaternion.Euler(CourtLook.Pitch,CourtLook.Yaw,0);
            lens.orthographicSize=CourtLook.HalfHeight(pickle||bad,lens.aspect);
            // The paper's printed drop shadow follows the same projection as the mesh.
            lens.transform.position=lens.transform.up*.42f-lens.transform.forward*42;
            if(paper){
                var axis=lens.transform.right;
                paper.SetVector("_Frame",new Vector4(lens.orthographicSize*lens.aspect,
                    lens.orthographicSize,axis.x,axis.z));
            }
        }
        void GroundShadows()
        {
            var a=avatars[0].position;
            var b=avatars[1].position;
            var c=avatars[2].position;
            var d=avatars[3].position;
            Shader.SetGlobalVector("_RallyFeet01",new Vector4(a.x,a.z,b.x,b.z));
            Shader.SetGlobalVector("_RallyFeet23",pairs?new Vector4(c.x,c.z,d.x,d.z):Vector4.one*200);
        }
        Material PrintMaterial(string label,Color color,bool scenery)
        {
            // The original court and scoreboard share a palette. Keep the imported
            // animal, clothing and racket colours separate from the park's paints.
            bool surface=scenery && label.Contains("_Court");
            bool apron=surface && label.Contains("EB9266");
            if(scenery){
                if(apron)color=Tint("EF9767");
                else if(label.Contains("248E81"))color=Tint("319989");
                else if(label.Contains("3487AB"))color=Tint("458DB0");
                else if(label.Contains("68B2C7"))color=Tint("77B4C6");
                else if(label.Contains("5B6BAD"))color=Tint("5565A4");
                else if(label.Contains("FFF6DA"))color=Tint("FFF4D7");
                else if(label.Contains("ED9A38"))color=Tint("FFB739");
            }
            if(!printShader)return new Material(Resources.Load<Shader>("Court")){color=color,name=label};
            // A vector (not a Color property) prevents the engine from applying a
            // second sRGB conversion when the project's colour space is Linear.
            var m=new Material(printShader){name=label};
            m.SetVector("_Swatch",new Vector4(color.r,color.g,color.b,1));
            bool hairline=label.Contains("213333") || label.Contains("34685C") ||
                          label.Contains("FFF1CE") || label.Contains("F46927") ||
                          label.Contains("_Print") || label.Contains("_Eye");
            float stroke=surface||hairline?0:(scenery?1.22f:1.05f);
            m.SetVector("_Part",new Vector4(scenery?1:0,surface?1:0,apron?1:0,stroke));
            return m;
        }

        // Pause the match, leaving most of the court visible while tuning on a phone.
        float LookSlider(float x,float y,string name,float value,float min,float max)
        {
            var track=new Rect(x+116,y,198,52);
            var e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive);
            if(e.type==EventType.MouseDown && e.button==0 && track.Contains(e.mousePosition))
                GUIUtility.hotControl=id;
            if(GUIUtility.hotControl==id && (e.type==EventType.MouseDown||
                e.type==EventType.MouseDrag||e.type==EventType.MouseUp)){
                value=Mathf.Lerp(min,max,(e.mousePosition.x-track.x-10)/(track.width-20));
                value=Mathf.Round(value*20)/20;
                if(e.type==EventType.MouseUp)GUIUtility.hotControl=0;
                e.Use();
            }
            float p=track.x+10, w=(track.width-20)*Mathf.InverseLerp(min,max,value);
            Text(new Rect(x+6,y,110,52),name,20);
            Text(new Rect(x+318,y,70,52),value.ToString("0.00"),19,Pine);
            Fill(new Rect(p,y+22,track.width-20,8),"DEC8A1",4);
            if(w>0)Fill(new Rect(p,y+22,w,8),Pine,4);
            Card(Tile(p+w,y+26,27),Sun,14,2,2);
            return value;
        }
        void LookPanel()
        {
            float x=12,y=116;
            var v=Look;
            Card(new Rect(x,y,402,365),Paper,22,3,4);
            Text(new Rect(x+8,y+8,145,55),"画面调节",25);
            if(Button(new Rect(x+184,y+12,202,48),baseline?"底线  ⇄":"2.5D  ⇄",21,Sun))
                v.baseline=!baseline;
            v.exposure=LookSlider(x,y+68,"曝光 EV",v.exposure,-1.5f,.5f);
            v.shade=LookSlider(x,y+120,"明暗层次",v.shade,0,1);
            v.ink=LookSlider(x,y+172,"描边",v.ink,0,1.8f);
            v.print=LookSlider(x,y+224,"印刷纹理",v.print,0,1);
            if(Button(new Rect(x+16,y+293,173,54),"复古预设",22,Sun))v=CourtLook.Poster;
            if(!v.Equals(Look))ApplyLook(v,false);
            if(Button(new Rect(x+202,y+293,184,54),"保存并继续",22,Pine,Paper)){
                Look.Save();
                tuning=paused=false;
            }
        }
    }
}
