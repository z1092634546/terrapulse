using UnityEngine;
using System.Collections.Generic;

namespace Rally
{
    public sealed class RallyGame : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            new GameObject("Rally Club").AddComponent<RallyGame>();
        }
        const string Ink="292520", Milk="FFF2CF", Red="EB5036", Gold="FFBB3B";
        static readonly string[] Types="INTJ INTP ENTJ ENTP INFJ INFP ENFJ ENFP ISTJ ISFJ ESTJ ESFJ ISTP ISFP ESTP ESFP".Split(' ');
        static readonly string[] Signs="白羊 金牛 双子 巨蟹 狮子 处女 天秤 天蝎 射手 摩羯 水瓶 双鱼".Split(' ');
        static readonly string[] Levels={"初级","中级","高级","大师"};
        readonly Dictionary<string,Material> paints=new Dictionary<string,Material>();
        static readonly string[] Names={"岸边浪千叠","saxon","zxaura","小李飞刀"};
        readonly Transform[] avatars=new Transform[4];
        bool pairs;
        readonly SpriteRenderer[,] pieces=new SpriteRenderer[4,3];
        Sprite[] tails,heads,bodies;
        Transform ball,shadow,ground,spot;
        Camera lens;
        Round game;
        bool pickle,baseline,paused,selecting;
        int animal,sign,level;
        Font font;
        AudioSource speaker;
        AudioSource music;
        bool fxOn, musicOn;
        LineRenderer ring;
        float left,top,canvasWidth;
        readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
        void Sound(string id)
        {
            if(fxOn && sounds[id]!=null)speaker.PlayOneShot(sounds[id]);
        }
        void OnApplicationPause(bool value){ if(value && !selecting)paused=true; }
        void OnApplicationFocus(bool value){ if(!value && !selecting)paused=true; }
        static Color Tint(string hex)
        {
            Color result; ColorUtility.TryParseHtmlString("#"+hex,out result);
            return result;
        }
        // 128px cells, sole at row 116 (excluding shadow). Top rows include ears.
        const float HeightMetres=1.70f;
        static readonly int[] HeadTop={28,19,19,15,29,8,26,24,29,19,28,30,29,24,28,19};
        static Sprite[] Atlas(string key)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            texture.LoadImage(Resources.Load<TextAsset>(key).bytes);
            int cols=texture.width/128, rows=texture.height/128;
            var sprites=new Sprite[cols*rows];
            for(int i=0;i<sprites.Length;i++)
                sprites[i]=Sprite.Create(texture,new Rect(i%cols*128,(rows-1-i/cols)*128,128,128),
                    new Vector2(.5f,12f/128),42,0,SpriteMeshType.FullRect);
            return sprites;
        }
        Transform Shape(string hex,Vector3 pos,Vector3 scale,PrimitiveType type=PrimitiveType.Cube)
        {
            var item=GameObject.CreatePrimitive(type);
            Destroy(item.GetComponent<Collider>());
            item.transform.SetParent(ground,false);
            item.transform.localPosition=pos;
            item.transform.localScale=scale;
            if (!paints.ContainsKey(hex))
                paints[hex]=new Material(Resources.Load<Shader>("Court")){color=Tint(hex)};
            item.GetComponent<Renderer>().sharedMaterial=paints[hex];
            return item.transform;
        }
        void Box(string color,float x,float y,float z,float w,float h,float d)
        {
            Shape(color,new Vector3(x,y,z),new Vector3(w,h,d));
        }
        void Start()
        {
            if(Application.isMobilePlatform){
                Screen.autorotateToLandscapeLeft=Screen.autorotateToLandscapeRight=true;
                Screen.autorotateToPortrait=Screen.autorotateToPortraitUpsideDown=false;
                Screen.orientation=ScreenOrientation.AutoRotation;
            }
            baseline=PlayerPrefs.GetInt("RallyCamera",Application.isMobilePlatform?1:0)==1;
            animal=PlayerPrefs.GetInt("RallyAnimal");
            sign=PlayerPrefs.GetInt("RallySign");
            selecting=!PlayerPrefs.HasKey("RallyAnimal");
            font=Font.CreateDynamicFontFromOSFont(new[]{"PingFang SC","Microsoft YaHei","Noto Sans CJK SC","Droid Sans Fallback","Arial Unicode MS","Arial"},20);
            if(Camera.main!=null) Camera.main.gameObject.SetActive(false);
            lens=new GameObject("Court camera").AddComponent<Camera>();
            lens.gameObject.AddComponent<AudioListener>();
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Tint("FAEAC6");
            speaker=gameObject.AddComponent<AudioSource>();
            foreach(string id in new[]{"Bounce","Strings","Paddle","Swing","Point","Lost","Perfect"})
                sounds[id]=Resources.Load<AudioClip>("Audio/"+id);
            music=gameObject.AddComponent<AudioSource>();
            music.clip=Resources.Load<AudioClip>("Audio/Club");
            music.loop=true; music.volume=.31f;
            fxOn=PlayerPrefs.GetInt("RallyFX",1)==1;
            musicOn=PlayerPrefs.GetInt("RallyMusic",1)==1;
            if(music.clip!=null)music.Play();
            tails=Atlas("Tail");heads=Atlas("Head");bodies=Atlas("Body");
            for(int i=0;i<4;i++)
            {
                avatars[i]=new GameObject(Names[i]).transform;
                for(int j=0;j<3;j++)
                {
                    var sr=new GameObject("Layer "+j).AddComponent<SpriteRenderer>();
                    sr.transform.SetParent(avatars[i],false);
                    sr.sortingOrder=j;
                    sr.flipX=i%2==1;
                    pieces[i,j]=sr;
                }
            }
            NewMatch();
        }
        void NewMatch()
        {
            game=new Round(pickle,level,System.Environment.TickCount,pairs);
            paused=false;
            if(ground!=null) Destroy(ground.gameObject);
            ground=new GameObject("Club court").transform;
            float w=game.Width,L=game.Length,s=game.Service;
            float outer=pickle?w:5.485f;
            Box("B95532",0,-.37f,0,2*outer+6,.6f,2*L+6);
            Box("E99765",0,-.05f,0,2*outer+6,.09f,2*L+6);
            Box(pickle?"438EAD":"299384",0,0,0,2*outer,.02f,2*L);
            if(pickle) Box("75B6CC",0,.015f,0,2*w,.01f,2*s);
            for(int i=-1;i<=1;i+=2)
            {
                Box(Milk,0,.03f,L*i,2*outer,.02f,.085f);
                Box(Milk,w*i,.03f,0,.08f,.02f,2*L);
                if(!pickle)Box(Milk,outer*i,.03f,0,.08f,.02f,2*L);
                Box(Milk,0,.03f,s*i,2*w,.02f,.08f);
                Box(Milk,0,.03f,i*(pickle?(L+s)/2:s/2),.08f,.02f,pickle?L-s:s);
                float edge=(outer+2.6f)*i;
                for(int j=-4;j<=4;j++) Box(Ink,edge,.65f,j*(L+2)/4,.07f,1.3f,.07f);
                for(int j=1;j<=3;j++)Box(Ink,edge,j*.43f,0,.05f,.04f,2*L+4);
                Box(Gold,edge-i,.46f,-i*L*.5f,.75f,.14f,3);
                Box(Red,edge-i*.7f,.78f,-i*L*.5f,.12f,.66f,3);
                for(int j=-1;j<=1;j+=2)Box(Ink,edge-i,.21f,-i*L*.5f+j,.46f,.42f,.15f);
                for(int j=0;j<3;j++)
                    Shape(j==1?"508553":"78A34D",new Vector3(edge-i,.53f,i*(L-1+j)),Vector3.one*1.45f,PrimitiveType.Sphere);
            }
            float net=pickle?.865f:.914f, span=pickle?w+.305f:(pairs?outer:w)+.914f;
            for(int i=-1;i<=1;i+=2)Box(Ink,i*span,.54f,0,.14f,1.08f,.14f);
            for(int j=1;j<=4;j++)Box(Ink,0,j*net/5,0,2*span,.027f,.025f);
            for(float x=-span;x<span;x+=.29f)Box(Ink,x,net/2,0,.024f,net,.025f);
            Box(Milk,0,net,0,2*span,.09f,.07f);
            ball=Shape("F1FF32",Vector3.zero,Vector3.one*.24f,PrimitiveType.Sphere);
            shadow=Shape("185D53",Vector3.zero,new Vector3(.46f,.02f,.36f),PrimitiveType.Sphere);
            ring=new GameObject("Receiving ring").AddComponent<LineRenderer>();
            ring.transform.SetParent(ground,false);
            ring.useWorldSpace=false;ring.loop=true;ring.positionCount=48;
            ring.widthMultiplier=.09f;
            ring.sharedMaterial=ball.GetComponent<Renderer>().sharedMaterial;
            for(int j=0;j<48;j++){
                float a=j*Mathf.PI/24;
                ring.SetPosition(j,new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));
            }
            spot=Shape("FFE348",Vector3.zero,new Vector3(.82f,.02f,.82f),PrimitiveType.Cylinder);
        }
        void View()
        {
            float L=game.Length;
            lens.orthographic=!baseline;
            if(baseline)
            {
                lens.transform.position=new Vector3(0,L*.95f+2,-2.14f*L);
                lens.transform.LookAt(new Vector3(0,0,-.32f*L));
                lens.fieldOfView=Mathf.Max(49,2*Mathf.Rad2Deg*Mathf.Atan(.43f/lens.aspect));
            }
            else
            {
                lens.transform.rotation=Quaternion.Euler(38,-52,0);
                lens.transform.position=-lens.transform.forward*42;
                lens.orthographicSize=Mathf.Max(.68f*L+5.4f,(L+5)/lens.aspect);
            }
        }
        void Update()
        {
            if(!selecting)
            {
                if(Input.GetKeyDown(KeyCode.V)) SwitchView();
                if(Input.GetKeyDown(KeyCode.Escape))paused=!paused;
                if(!paused)
                {
                    if(Input.GetKeyDown(KeyCode.Space))Hit();
                    int before=game.Shot;
                    bool flying=game.State==Round.Phase.Flight;
                    float age=game.Age;
                    game.Step(Time.deltaTime);
                    if(flying && age<game.Duration*.73f && game.Age>=game.Duration*.73f)Sound("Bounce");
                    if(game.Shot>before)Impact();
                    if(flying && game.State!=Round.Phase.Flight)
                        Sound(game.PointWinner==0?"Point":game.PointWinner==1?"Lost":"Bounce");
                }
            }
            music.mute=!musicOn || selecting || paused;
            speaker.mute=!fxOn || selecting || paused;
            View();
            ball.position=new Vector3(game.X,game.Y,game.Z);
            shadow.position=new Vector3(game.X,.065f,game.Z);
            spot.gameObject.SetActive(game.State==Round.Phase.Flight && game.Age<game.Duration*.73f);
            spot.position=new Vector3(game.BounceX,.062f,game.BounceZ);
            for(int i=0;i<4;i++)
            {
                avatars[i].gameObject.SetActive(i<2||pairs);
                if(i>=2&&!pairs)continue;
                bool near=i%2==0;
                int a=near?animal:(animal==5?6:5),z=near?sign:(sign==4?10:4);
                if(i>=2){a=(animal+(i==2?4:8))%16; z=(sign+(i==2?3:6))%12;}
                int frame=0;
                if(game.State==Round.Phase.Flight)
                {
                    if(game.Striker==i && game.Age<.19f) frame=3;
                    else if(game.Speed[i]>.45f) frame=1+((int)(game.Age*10)%2);
                }
                float size=HeightMetres*42f/(116-HeadTop[a]);
                float side=near?1:-1;
                float offset=baseline?1.06f:1.28f;
                avatars[i].position=new Vector3(game.PlayerX[i]-side*offset*size,.08f+(frame==1||frame==2?.09f*Mathf.Abs(Mathf.Sin(game.Age*31.4f)):0),game.PlayerZ[i]-side*.35f);
                avatars[i].rotation=Quaternion.Euler(0,lens.transform.eulerAngles.y,0);
                avatars[i].localScale=Vector3.one*size;
                pieces[i,0].sprite=tails[a];
                pieces[i,1].sprite=bodies[((pickle?8:0)+frame)*12+z];
                pieces[i,2].sprite=heads[a+(baseline&&near?16:0)];
            }
            ring.enabled=game.Incoming;
            if(game.Incoming){
                var pos=avatars[0].position;
                ring.transform.position=new Vector3(pos.x,.09f,pos.z);
                ring.transform.localScale=Vector3.one*(game.Window?.93f:1.05f+Mathf.Max(0,1-game.Age/game.Duration));
            }
        }
        void Impact(){
            Sound(pickle?"Paddle":"Strings");
            if(game.Notice=="PERFECT")Sound("Perfect");
        }
        void Hit()
        {
            if(game.State==Round.Phase.Over){NewMatch();return;}
            int before=game.Shot;
            if(game.Incoming && !game.Queued)Sound("Swing");
            game.Swing();
            if(game.Shot>before)Impact();
        }
        void SwitchView()
        {
            baseline=!baseline;
            PlayerPrefs.SetInt("RallyCamera",baseline?1:0);
        }
        readonly Rect[] tags=new Rect[4];
        void DrawIDs(float scale,float h)
        {
            var text=new GUIStyle(GUI.skin.label){font=font,fontSize=21,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            var saved=GUI.color;
            for(int i=0;i<(pairs?4:2);i++)
            {
                var avatar=avatars[i];
                Vector3 anchor=lens.WorldToScreenPoint(avatar.position+Vector3.up*HeightMetres);
                if(anchor.z<=0)continue;
                float x=(anchor.x-left)/scale;
                float y=(Screen.height-anchor.y-top)/scale;
                float width=text.CalcSize(new GUIContent(Names[i])).x+18;
                Rect r=new Rect(Mathf.Clamp(x-width/2,2,canvasWidth-2-width),Mathf.Clamp(y-31,4,h-85),width,28);
                if(r.x<300 && r.y<168)r.x=302;
                if(game.State==Round.Phase.Ready && r.y<60 && r.xMax>canvasWidth/2-175 && r.x<canvasWidth/2+175)r.y=61;
                // Shift close teammates' tags apart without hiding either name.
                if(i>=2 && r.Overlaps(tags[i-2]))
                {
                    Rect other=tags[i-2];
                    r.x=x<other.center.x?other.xMin-width-4:other.xMax+4;
                    r.x=Mathf.Clamp(r.x,2,canvasWidth-2-width);
                    if(r.Overlaps(other))r.y=other.yMin-30;
                }
                tags[i]=r;
                // Stroke only the glyphs, with a consistent thickness in screen pixels.
                text.normal.textColor=Tint(i%2==0?"B67B08":"636A74");
                float stroke=Mathf.Max(1.25f/scale,1.75f);
                for(int j=0;j<8;j++){
                    float angle=j*Mathf.PI/4;
                    var outline=r;
                    outline.position+=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*stroke;
                    GUI.Label(outline,Names[i],text);
                }
                text.normal.textColor=Color.white;
                GUI.Label(r,Names[i],text);
            }
            GUI.color=saved;
        }
        void Cell(float x,float y,float w,float h,string label,string bg,string fg,int size=22)
        {
            var rect=new Rect(x,y,w,h);
            GUI.color=Tint(bg);GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=Color.white;
            var text=new GUIStyle(GUI.skin.label){font=font,fontSize=size,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            text.normal.textColor=Tint(fg);
            GUI.Label(rect,label,text);
        }
        void Broadcast(float mid,float h)
        {
            var m=game.Score;
            const string green="145748", ivory="FFF1CD", yellow="FFCF51";
            bool done=m.Winner>=0;
            bool result=game.State==Round.Phase.Break || done;
            if(pairs){
                Cell(10,10,284,35,"双打练习",Ink,ivory);
                Cell(10,45,284,44,$"回球 {game.Rally}     最佳 {game.Best}",green,yellow,25);
            }else{
                Cell(10,10,146,34,m.Situation,Ink,yellow,19);
                if(!pickle){
                    Cell(156,10,42,34,"盘",Ink,ivory,19);
                    Cell(198,10,42,34,"局",Ink,ivory,19);
                }
                Cell(pickle?156:240,10,pickle?138:54,34,pickle?"得分":m.Tie?"抢七":"分",Ink,ivory,19);
                for(int i=0;i<2;i++){
                    float y=44+42*i;
                    Cell(10,y,146,42,Names[i],green,i==0?yellow:ivory);
                    if(!done && m.Server==i)Cell(12,y,20,42,"●",green,yellow,16);
                    if(!pickle){
                        Cell(156,y,42,42,m.Sets[i].ToString(),ivory,Ink);
                        Cell(198,y,42,42,m.Games[i].ToString(),ivory,Ink);
                    }
                    Cell(pickle?156:240,y,pickle?138:54,42,m.Display(i),yellow,Ink,27);
                }
            }
            if(!done)Cell(10,pairs?89:128,284,38,(result?"下球 · ":"")+game.Serve,Ink,ivory,21);
            if(result){
                string what=done?"赢得比赛":game.Result=="GAME"?"拿下一局":game.Result=="SET"?"拿下一盘":"得分";
                string title=game.PointWinner>=0?Names[game.PointWinner]+" "+what:
                    pairs?$"连续回球 {game.Rally} 拍":game.Result=="SIDE OUT"?"换发球 · 比分不变":game.Result=="LET"?"擦网重发":"一发失误";
                string score=game.Result=="SET"?"局 "+m.LastSet+"    盘 "+m.Sets[0]+" – "+m.Sets[1]:
                    game.Result=="GAME"?"局   我方 "+m.Games[0]+" – "+m.Games[1]+" 对方":"我方 "+m.Display(0)+" – "+m.Display(1)+" 对方";
                float y=h*.41f;
                Cell(mid-230,y,460,58,title,Ink,yellow,30);
                Cell(mid-230,y+58,460,43,pairs?game.Reason:game.Reason+"     "+score,ivory,Ink,24);
                Cell(mid-230,y+101,460,42,done?"全场结束":"下一球   "+game.Serve,green,ivory);
            }else if(game.State==Round.Phase.Ready){
                Cell(mid-173,10,346,48,Names[m.Server]+"   "+game.Serve,green,ivory,24);
            }else if(game.Notice!="" && (game.Notice!="PERFECT" || game.Age<.65f))
                Cell(mid-100,12,200,42,game.Notice=="EARLY"?"挥拍过早":game.Notice=="LET IT BOUNCE"?"先等球落地":"PERFECT!",Ink,yellow);
        }
        void OnGUI()
        {
            if(game==null)return;
            Rect safe=Screen.safeArea;
            float scale=Mathf.Min(safe.width/1080f,safe.height/640f);
            if(scale<=0)return;
            float h=safe.height/scale;
            canvasWidth=safe.width/scale;
            float mid=canvasWidth/2;
            left=safe.x;top=Screen.height-safe.yMax;
            GUI.matrix=Matrix4x4.TRS(new Vector3(left+(selecting?mid-540:0)*scale,top,0),Quaternion.identity,Vector3.one*scale);
            var style=new GUIStyle(GUI.skin.button){font=font,fontSize=20,fontStyle=FontStyle.Bold};
            GUI.backgroundColor=Tint(Ink);
            if(selecting)
            {
                GUI.Box(new Rect(210,h/2-222,660,444),"",style);
                GUI.Label(new Rect(265,h/2-205,550,52),Types[animal]+" × "+Signs[sign]+"座",style);
                if(GUI.Button(new Rect(235,h/2-126,130,62),"◀ MBTI",style))animal=(animal+15)%16;
                if(GUI.Button(new Rect(715,h/2-126,130,62),"MBTI ▶",style))animal=(animal+1)%16;
                if(GUI.Button(new Rect(235,h/2-40,130,62),"◀ 星座",style))sign=(sign+11)%12;
                if(GUI.Button(new Rect(715,h/2-40,130,62),"星座 ▶",style))sign=(sign+1)%12;
                foreach(var layer in new[]{tails[animal],bodies[(pickle?96:0)+sign],heads[animal]})
                {
                    var r=layer.rect;var tex=layer.texture;
                    GUI.DrawTextureWithTexCoords(new Rect(408,h/2-154,264,264),tex,
                        new Rect(r.x/tex.width,r.y/tex.height,r.width/tex.width,r.height/tex.height));
                }
                if(GUI.Button(new Rect(385,h/2+130,310,61),"穿这套上场",style))
                {
                    PlayerPrefs.SetInt("RallyAnimal",animal);PlayerPrefs.SetInt("RallySign",sign);
                    PlayerPrefs.Save(); selecting=false;
                }
                return;
            }
            DrawIDs(scale,h);
            var m=game.Score;
            Broadcast(mid,h);
            float right=canvasWidth-10;
            if(GUI.Button(new Rect(right-218,10,106,62),baseline?"底线":"2.5D",style)) SwitchView();
            if(GUI.Button(new Rect(right-106,10,106,62),paused?"继续":"暂停",style))paused=!paused;
            if(paused){
                Cell(mid-235,h/2-125,470,250,"",Ink,Milk);
                if(GUI.Button(new Rect(mid-207,h/2-95,197,70),musicOn?"音乐 开":"音乐 关",style)){
                    musicOn=!musicOn;PlayerPrefs.SetInt("RallyMusic",musicOn?1:0);
                }
                if(GUI.Button(new Rect(mid+10,h/2-95,197,70),fxOn?"音效 开":"音效 关",style)){
                    fxOn=!fxOn;PlayerPrefs.SetInt("RallyFX",fxOn?1:0);
                }
                if(GUI.Button(new Rect(mid-207,h/2+13,197,70),"换角色",style)){selecting=true;paused=false;}
                if(GUI.Button(new Rect(mid+10,h/2+13,197,70),"重新开始",style))NewMatch();
                return;
            }
            if(GUI.Button(new Rect(8,h-76,120,66),pickle?"匹克球":"网球",style)){pickle=!pickle;NewMatch();}
            if(GUI.Button(new Rect(134,h-76,94,66),Levels[level],style)){level=(level+1)%4;NewMatch();}
            if(GUI.Button(new Rect(234,h-76,126,66),pairs?"切回单打":"双打练习",style)){pairs=!pairs;NewMatch();}
            if(game.State==Round.Phase.Break){
                if(GUI.Button(new Rect(right-190,h-116,190,100),"下一球",style))game.Next();
                return;
            }
            string action=game.State==Round.Phase.Over?"再来一局":game.State==Round.Phase.Ready?(m.Server==0?"发球":"准备接发"):game.Window?"挥拍！":game.Receiver==2?"队友接球":"等待";
            Cell(right-190,h-116,190,100,action,game.Window?"AAEC59":Red,game.Window?Ink:Milk,32);
            var e=Event.current;
            if(e.type==EventType.MouseDown && e.button==0 && GUIUtility.hotControl==0){Hit();e.Use();}
        }
    }
}
