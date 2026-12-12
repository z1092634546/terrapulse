using UnityEngine;
using System.Collections.Generic;

namespace Rally
{
    public sealed partial class RallyGame : MonoBehaviour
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
        bool pairs,coop,dual,bad;
        readonly SpriteRenderer[,] pieces=new SpriteRenderer[4,3];
        Sprite[] tails,heads,bodies;
        Transform ball,shadow,ground,spot;
        Camera lens;
        Round game;
        bool pickle,paused;
        int level;
        int animal => player.Animal;
        int sign => player.Sign;
        bool selecting => panel != Panel.Court;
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
        void OnApplicationPause(bool value){ if(value){StopClip();if(!selecting)paused=true;} }
        void OnApplicationFocus(bool value){ if(!value && !selecting)paused=true; }
        static Color Tint(string hex)
        {
            Color result; ColorUtility.TryParseHtmlString("#"+hex,out result);
            return result;
        }
        // 128px cells, sole at row 116 (excluding shadow). Top rows include ears.
        const float HeightMetres=1.70f;
        // Enlarge the court sprites at their foot pivots, preserving the original stance.
        const float OnCourtScale=1.6f;
        static readonly int[] HeadTop={22,23,19,15,16,12,23,20,21,19,29,25,30,22,25,17};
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
            LoadClub();
            font=Font.CreateDynamicFontFromOSFont(new[]{"PingFang SC","Microsoft YaHei","Noto Sans CJK SC","Droid Sans Fallback","Arial Unicode MS","Arial"},20);
            if(Camera.main!=null) Camera.main.gameObject.SetActive(false);
            lens=new GameObject("Court camera").AddComponent<Camera>();
            lens.gameObject.AddComponent<AudioListener>();
            lens.clearFlags=CameraClearFlags.SolidColor;
            InitLook();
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
            for(int i=0;i<4;i++)tagHeights[i]=HeightMetres*OnCourtScale;
            #if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool(PreviewKey,false)){
                UnityEditor.SessionState.EraseBool(PreviewKey);
                PreviewPoster();
            }
            #endif
        }
        void NewMatch()
        {
            game=new Round(pickle,level,System.Environment.TickCount,pairs,bad,coop,dual);
            session=new PlayerRecord.Entry { Level=level, Pickle=pickle, Bad=bad, Coop=coop, WithFriend=dual && friendGame };
            confirmExit=tuning=false;
            paused=false;
            if(ground!=null) Destroy(ground.gameObject);
            ground=new GameObject("Club court").transform;
            float w=game.Width,L=game.Length,s=game.Service;
            float outer=pickle||bad?3.05f:5.485f;
            if(!PreparePark())
            {
                Box("B95532",0,-.37f,0,2*outer+6,.6f,2*L+6);
                Box("E99765",0,-.05f,0,2*outer+6,.09f,2*L+6);
                Box(bad?"545D96":pickle?"438EAD":"299384",0,0,0,2*outer,.02f,2*L);
                if(pickle) Box("75B6CC",0,.015f,0,2*w,.01f,2*s);
                for(int i=-1;i<=1;i+=2)
                {
                    Box(Milk,0,.03f,L*i,2*outer,.02f,.085f);
                    Box(Milk,w*i,.03f,0,.08f,.02f,2*L);
                    if(!pickle)Box(Milk,outer*i,.03f,0,.08f,.02f,2*L);
                    Box(Milk,0,.03f,s*i,2*(bad?outer:w),.02f,.08f);
                    if(bad)Box(Milk,0,.03f,5.94f*i,2*outer,.02f,.06f);
                    Box(Milk,0,.03f,i*(pickle||bad?(L+s)/2:s/2),.08f,.02f,pickle||bad?L-s:s);
                    float edge=(outer+2.6f)*i;
                    for(int j=-4;j<=4;j++) Box(Ink,edge,.65f,j*(L+2)/4,.07f,1.3f,.07f);
                    for(int j=1;j<=3;j++)Box(Ink,edge,j*.43f,0,.05f,.04f,2*L+4);
                    Box(Gold,edge-i,.46f,-i*L*.5f,.75f,.14f,3);
                    Box(Red,edge-i*.7f,.78f,-i*L*.5f,.12f,.66f,3);
                    for(int j=-1;j<=1;j+=2)Box(Ink,edge-i,.21f,-i*L*.5f+j,.46f,.42f,.15f);
                    for(int j=0;j<3;j++)
                        Shape(j==1?"508553":"78A34D",new Vector3(edge-i,.53f,i*(L-1+j)),Vector3.one*1.45f,PrimitiveType.Sphere);
                }
                float net=bad?1.524f:pickle?.865f:.914f, span=bad?outer:pickle?w+.305f:(pairs?outer:w)+.914f;
                for(int i=-1;i<=1;i+=2)Box(Ink,i*span,bad?.775f:.54f,0,.14f,bad?1.55f:1.08f,.14f);
                for(int j=1;j<=4;j++)Box(Ink,0,j*net/5,0,2*span,.027f,.025f);
                for(float x=-span;x<span;x+=.29f)Box(Ink,x,net/2,0,.024f,net,.025f);
                Box(Milk,0,net,0,2*span,.09f,.07f);
            }
            ball=Shape("F1FF32",Vector3.zero,Vector3.one*.24f,PrimitiveType.Sphere);
            if(bad)
            {
                // Cork points along the flight path. The feather skirt trails behind.
                for(int j=0;j<8;j++){
                    float angle=j*45;
                    var vane=Shape(Milk,Vector3.zero,Vector3.one,PrimitiveType.Sphere);
                    vane.SetParent(ball,false);
                    vane.localScale=new Vector3(.46f,.35f,1.56f);
                    vane.localRotation=Quaternion.Euler(0,0,angle)*Quaternion.Euler(24,0,0);
                    vane.localPosition=Quaternion.Euler(0,0,angle)*new Vector3(0,.41f,-.85f);
                }
            }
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
            else FramePoster();
        }
        void Update()
        {
            if(selecting)
            {
                if(Input.GetKeyDown(KeyCode.Escape)) BackFromClub();
            }
            else
            {
                if(Input.GetKeyDown(KeyCode.V)) SwitchView();
                if(IsPosterPreview){
                    if(Input.GetKeyDown(KeyCode.Escape))EndPosterPreview(false);
                    else if(Input.GetKeyDown(KeyCode.Space))EndPosterPreview(true);
                }else if(Input.GetKeyDown(KeyCode.Escape)){
                    if(tuning)Look.Save();
                    paused=!paused;confirmExit=tuning=false;
                }
                if(!paused&&!selecting)
                {
                    if(Input.GetKeyDown(KeyCode.Space))Hit();
                    if(dual && Input.GetKeyDown(KeyCode.F))Hit(2);
                    int before=game.Shot;
                    bool flying=game.State==Round.Phase.Flight;
                    float age=game.Age;
                    Vector3 lastPos=new Vector3(game.X,game.Y,game.Z);
                    game.Step(Time.deltaTime);
                    if(bad && flying){
                        Vector3 direction=new Vector3(game.X,game.Y,game.Z)-lastPos;
                        if(direction.sqrMagnitude>.00001f)ball.rotation=Quaternion.LookRotation(direction);
                    }
                    if(!bad && flying && age<game.Duration*.73f && game.Age>=game.Duration*.73f)Sound("Bounce");
                    if(game.Shot>before){
                        Impact();
                        if(coop && game.Rally>0){
                            if(record.Credit(session,game.Rally))Sound("Point");
                            SaveRecord();
                        }
                    }
                    if(flying && game.State!=Round.Phase.Flight)
                    {
                        if(coop && game.Rally==0)session.Rounds++;
                        if(game.PointWinner>=0)Sound(game.PointWinner==0?"Point":"Lost");
                        if(!coop && record.Finish(game.Score,level,session.WithFriend))SaveRecord();
                    }
                }
            }
            bool results=panel==Panel.Results;
            bool quiet=(selecting && !results) || paused;
            music.mute=!musicOn || quiet;
            music.volume=results?.14f:.31f;
            speaker.mute=!fxOn || quiet;
            if(results)AwardSound();
            if(park)park.gameObject.SetActive(!selecting);
            ground.gameObject.SetActive(!selecting);
            if(selecting) {
                foreach(var a in avatars)a.gameObject.SetActive(false);
                return;
            }
            if(!paused)motionTime+=Time.deltaTime;
            View();
            ball.position=new Vector3(game.X,game.Y,game.Z);
            shadow.position=new Vector3(game.X,.065f,game.Z);
            spot.gameObject.SetActive(game.State==Round.Phase.Flight && game.Age<game.Duration*(bad?1:.73f));
            spot.position=new Vector3(game.BounceX,.062f,game.BounceZ);
            for(int i=0;i<4;i++)
            {
                avatars[i].gameObject.SetActive(i<2||pairs);
                if(i>=2&&!pairs)continue;
                bool near=i%2==0;
                int a=near?animal:(animal==5?6:5),z=near?sign:(sign==4?10:4);
                if(i>=2){a=(animal+(i==2?4:8))%16; z=(sign+(i==2?3:6))%12;}
                if(Show3D(i,a,z))continue;
                tagHeights[i]=HeightMetres*OnCourtScale;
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
                avatars[i].localScale=Vector3.one*(size*OnCourtScale);
                pieces[i,0].sprite=tails[a];
                pieces[i,1].sprite=bodies[((bad?16:pickle?8:0)+frame)*12+z];
                int face=baseline&&near ? 9 : i==0 ? player.Expression : 0;
                pieces[i,2].sprite=heads[a+16*face];
            }
            GroundShadows();
            ring.enabled=game.Incoming;
            if(game.Incoming){
                var pos=avatars[game.Receiver].position;
                ring.transform.position=new Vector3(pos.x,.09f,pos.z);
                ring.transform.localScale=Vector3.one*OnCourtScale*(game.Window?.93f:1.05f+Mathf.Max(0,1-game.Age/game.Duration));
            }
        }
        void SaveRecord()
        {
            PlayerPrefs.SetString(RecordKey,JsonUtility.ToJson(record));
            PlayerPrefs.Save();
        }
        void Impact(){
            Sound(pickle?"Paddle":"Strings");
            if(game.Notice=="PERFECT")Sound("Perfect");
        }
        void Hit(int pad=1)
        {
            if(game.State==Round.Phase.Over){NewMatch();return;}
            int before=game.Shot;
            if(game.Incoming && game.PlayerFor(game.Receiver)==pad && !game.Queued)Sound("Swing");
            game.Swing(pad);
            if(game.Shot>before)Impact();
        }
        void SwitchView()
        {
            var v=Look;
            v.baseline=!baseline;
            ApplyLook(v);
        }
        readonly Rect[] tags=new Rect[4];
        void DrawIDs(float scale,float h)
        {
            var text=new GUIStyle(GUI.skin.label){font=font,fontSize=21,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            var saved=GUI.color;
            for(int i=0;i<(pairs?4:2);i++)
            {
                var avatar=avatars[i];
                Vector3 anchor=lens.WorldToScreenPoint(avatar.position+Vector3.up*tagHeights[i]);
                if(anchor.z<=0)continue;
                float x=(anchor.x-left)/scale;
                float y=(Screen.height-anchor.y-top)/scale;
                float width=text.CalcSize(new GUIContent(PlayerName(i))).x+18;
                Rect r=new Rect(Mathf.Clamp(x-width/2,2,canvasWidth-2-width),Mathf.Clamp(y-31,4,h-85),width,28);
                if(pairs){
                    var mate=avatars[i^2].position;
                    var head=lens.WorldToScreenPoint(mate+Vector3.up*tagHeights[i^2]);
                    var foot=lens.WorldToScreenPoint(mate);
                    float mateY=(Screen.height-head.y-top)/scale;
                    float height=(head.y-foot.y)/scale;
                    float mateX=(head.x-left)/scale;
                    float gap=width/2+.38f*height;
                    if(r.yMax>mateY && r.y<mateY+height && Mathf.Abs(x-mateX)<gap)
                        r.x=Mathf.Clamp(mateX+(x<mateX?-gap:gap)-width/2,2,canvasWidth-2-width);
                }
                if(r.y<102 && (r.x<315 || r.xMax>canvasWidth-315 ||
                    r.xMax>canvasWidth/2-145 && r.x<canvasWidth/2+145))r.y=102;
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
                text.normal.textColor=Tint(i%2==0 || coop?"B67B08":"636A74");
                float stroke=Mathf.Max(1.25f/scale,1.75f);
                for(int j=0;j<8;j++){
                    float angle=j*Mathf.PI/4;
                    var outline=r;
                    outline.position+=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*stroke;
                    GUI.Label(outline,PlayerName(i),text);
                }
                text.normal.textColor=Color.white;
                GUI.Label(r,PlayerName(i),text);
            }
            GUI.color=saved;
        }
    }
}
