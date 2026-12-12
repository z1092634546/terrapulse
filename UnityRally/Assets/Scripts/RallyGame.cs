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
        AudioClip pop;
        static Color Tint(string hex)
        {
            Color result; ColorUtility.TryParseHtmlString("#"+hex,out result);
            return result;
        }
        static Sprite[] Atlas(string key)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);
            texture.LoadImage(Resources.Load<TextAsset>(key).bytes);
            int cols=texture.width/128, rows=texture.height/128;
            var sprites=new Sprite[cols*rows];
            for(int i=0;i<sprites.Length;i++)
                sprites[i]=Sprite.Create(texture,new Rect(i%cols*128,(rows-1-i/cols)*128,128,128),
                    new Vector2(.5f,15f/128),42,0,SpriteMeshType.FullRect);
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
            baseline=PlayerPrefs.GetInt("RallyCamera")==1;
            animal=PlayerPrefs.GetInt("RallyAnimal");
            sign=PlayerPrefs.GetInt("RallySign");
            selecting=!PlayerPrefs.HasKey("RallyAnimal");
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","PingFang SC","Noto Sans CJK SC","Arial Unicode MS","Arial"},20);
            if(Camera.main!=null) Camera.main.gameObject.SetActive(false);
            lens=new GameObject("Court camera").AddComponent<Camera>();
            lens.gameObject.AddComponent<AudioListener>();
            lens.clearFlags=CameraClearFlags.SolidColor;
            lens.backgroundColor=Tint("FAEAC6");
            speaker=gameObject.AddComponent<AudioSource>();
            float[] wave=new float[4410];
            for(int j=0;j<wave.Length;j++)wave[j]=.26f*Mathf.Sin(j*.081f)*Mathf.Exp(-j*.0013f);
            pop=AudioClip.Create("Bounce",wave.Length,1,44100,false);
            pop.SetData(wave,0);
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
            float net=pickle?.865f:.914f, span=w+.91f;
            for(int i=-1;i<=1;i+=2)Box(Ink,i*span,.54f,0,.14f,1.08f,.14f);
            for(int j=1;j<=4;j++)Box(Ink,0,j*net/5,0,2*span,.027f,.025f);
            for(float x=-span;x<span;x+=.29f)Box(Ink,x,net/2,0,.024f,net,.025f);
            Box(Milk,0,net,0,2*span,.09f,.07f);
            ball=Shape("F1FF32",Vector3.zero,Vector3.one*.38f,PrimitiveType.Sphere);
            shadow=Shape("185D53",Vector3.zero,new Vector3(.46f,.02f,.36f),PrimitiveType.Sphere);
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
                    int before=game.Shot;
                    if(Input.GetKeyDown(KeyCode.Space))Hit();
                    game.Step(Time.deltaTime);
                    if(game.Shot>before && game.Shot>1)speaker.PlayOneShot(pop);
                }
            }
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
                    if(game.Receiver==i && game.Age<game.Duration*.83f) frame=1+((int)(game.Age*9)%2);
                }
                float size=(pickle?.79f:1)*(pairs?.85f:1);
                float side=near?1:-1;
                float offset=baseline?.96f:1.26f;
                avatars[i].position=new Vector3(game.PlayerX[i]-side*offset*size,.08f,game.PlayerZ[i]-side*.35f);
                avatars[i].rotation=lens.transform.rotation;
                avatars[i].localScale=Vector3.one*size;
                pieces[i,0].sprite=tails[a];
                pieces[i,1].sprite=bodies[((pickle?8:0)+frame)*12+z];
                pieces[i,2].sprite=heads[a+(baseline&&near?16:0)];
            }
        }
        void Hit()
        {
            if(game.State==Round.Phase.Over){NewMatch();return;}
            if(game.State==Round.Phase.Ready)speaker.PlayOneShot(pop);
            game.Swing();
        }
        void SwitchView()
        {
            baseline=!baseline;
            PlayerPrefs.SetInt("RallyCamera",baseline?1:0);
        }
        readonly Rect[] tags=new Rect[4];
        void DrawIDs(float scale,float h)
        {
            var text=new GUIStyle(GUI.skin.label){font=font,fontSize=17,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            var saved=GUI.color;
            for(int i=0;i<(pairs?4:2);i++)
            {
                var avatar=avatars[i];
                Vector3 anchor=lens.WorldToScreenPoint(avatar.position+lens.transform.up*(2.55f*avatar.localScale.y));
                if(anchor.z<=0)continue;
                float x=(anchor.x-Screen.width*.5f)/scale+540;
                float y=(Screen.height-anchor.y)/scale;
                float width=text.CalcSize(new GUIContent(Names[i])).x+18;
                Rect r=new Rect(Mathf.Clamp(x-width/2,2,1078-width),Mathf.Clamp(y-31,66,h-104),width,28);
                // Shift close teammates' tags apart without hiding either name.
                if(i>=2 && r.Overlaps(tags[i-2]))
                {
                    Rect other=tags[i-2];
                    r.x=x<other.center.x?other.xMin-width-4:other.xMax+4;
                    r.x=Mathf.Clamp(r.x,2,1078-width);
                    if(r.Overlaps(other))r.y=other.yMin-30;
                }
                tags[i]=r;
                GUI.color=Tint(Ink);
                GUI.DrawTexture(r,Texture2D.whiteTexture);
                GUI.color=Color.white;
                text.normal.textColor=Tint(i%2==0?"FFD350":"C5CBD2");
                GUI.Label(r,Names[i],text);
            }
            GUI.color=saved;
        }
        void OnGUI()
        {
            if(game==null)return;
            float scale=Mathf.Min(Screen.width/1080f,Screen.height/640f);
            float h=Screen.height/scale;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1080*scale)/2,0,0),Quaternion.identity,Vector3.one*scale);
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
            GUI.Label(new Rect(8,10,160,54),"一拍即合",style);
            string score=pickle?"11 分制":m.Tie?"抢七":$"盘 {m.Sets[0]}–{m.Sets[1]}   局 {m.Games[0]}–{m.Games[1]}";
            GUI.Label(new Rect(245,10,590,54),pairs?$"双打练习    连续回球 {game.Rally}    最佳 {game.Best}":$"玩家  {m.Display(0)} : {m.Display(1)}  AI     {score}    {(m.Server==0?"玩家":"AI")}发球",style);
            if(GUI.Button(new Rect(854,10,110,54),baseline?"底线":"2.5D",style)) SwitchView();
            if(GUI.Button(new Rect(972,10,100,54),paused?"继续":"暂停",style))paused=!paused;
            if(GUI.Button(new Rect(8,h-68,145,55),pickle?"匹克球":"网球",style)){pickle=!pickle;NewMatch();}
            if(GUI.Button(new Rect(162,h-68,104,55),Levels[level],style)){level=(level+1)%4;NewMatch();}
            if(GUI.Button(new Rect(923,h-68,149,55),"换角色",style))selecting=true;
            if(GUI.Button(new Rect(765,h-68,145,55),pairs?"切回单打":"双打练习",style)){pairs=!pairs;NewMatch();}
            if(paused)return;
            if(game.Notice!="")GUI.Label(new Rect(18,82,208,42),game.Notice,style);
            GUI.backgroundColor=game.Window?Color.green:Tint(Red);
            string action=game.State==Round.Phase.Over?"再来一局":game.State==Round.Phase.Ready?(m.Server==0?"发球":"准备接发"):game.Window?"挥拍！":game.Receiver==2?"队友接球":"等待";
            if(GUI.Button(new Rect(400,h-70,280,58),action+"   SPACE",style)) Hit();
        }
    }
}
