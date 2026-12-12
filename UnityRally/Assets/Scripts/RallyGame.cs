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
        readonly Transform[] avatars=new Transform[2];
        readonly SpriteRenderer[,] pieces=new SpriteRenderer[2,3];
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
            for(int i=0;i<2;i++)
            {
                avatars[i]=new GameObject(i==0?"You":"AI").transform;
                for(int j=0;j<3;j++)
                {
                    var sr=new GameObject("Layer "+j).AddComponent<SpriteRenderer>();
                    sr.transform.SetParent(avatars[i],false);
                    sr.sortingOrder=j;
                    sr.flipX=i==1;
                    pieces[i,j]=sr;
                }
            }
            NewMatch();
        }
        void NewMatch()
        {
            game=new Round(pickle,level,System.Environment.TickCount);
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
                lens.fieldOfView=Mathf.Max(44,2*Mathf.Rad2Deg*Mathf.Atan(.43f/lens.aspect));
            }
            else
            {
                lens.transform.rotation=Quaternion.Euler(38,-52,0);
                lens.transform.position=-lens.transform.forward*42;
                lens.orthographicSize=Mathf.Max(.64f*L+4.6f,(L+5)/lens.aspect);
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
            for(int i=0;i<2;i++)
            {
                bool near=i==0;
                int a=near?animal:(animal==5?6:5),z=near?sign:(sign==4?10:4);
                int frame=0;
                if(game.State==Round.Phase.Flight)
                {
                    if(game.Hitter==i && game.Age<.19f) frame=3;
                    if(game.Hitter!=i && game.Age<game.Duration*.83f) frame=1+((int)(game.Age*9)%2);
                }
                float size=pickle?.79f:1;
                float side=near?1:-1;
                float offset=baseline?.96f:1.26f;
                avatars[i].position=new Vector3(game.PlayerX[i]-side*offset*size,.08f,-side*(game.Length+.35f));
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
            var m=game.Score;
            GUI.Label(new Rect(8,10,160,54),"一拍即合",style);
            string score=pickle?"11 分制":m.Tie?"抢七":$"盘 {m.Sets[0]}–{m.Sets[1]}   局 {m.Games[0]}–{m.Games[1]}";
            GUI.Label(new Rect(245,10,590,54),$"玩家  {m.Display(0)} : {m.Display(1)}  AI     {score}    {(m.Server==0?"玩家":"AI")}发球",style);
            if(GUI.Button(new Rect(854,10,110,54),baseline?"底线":"2.5D",style)) SwitchView();
            if(GUI.Button(new Rect(972,10,100,54),paused?"继续":"暂停",style))paused=!paused;
            if(GUI.Button(new Rect(8,h-68,145,55),pickle?"匹克球":"网球",style)){pickle=!pickle;NewMatch();}
            if(GUI.Button(new Rect(162,h-68,104,55),Levels[level],style)){level=(level+1)%4;NewMatch();}
            if(GUI.Button(new Rect(923,h-68,149,55),"换角色",style))selecting=true;
            if(paused)return;
            if(game.Notice!="")GUI.Label(new Rect(401,70,278,42),game.Notice,style);
            GUI.backgroundColor=game.Window?Color.green:Tint(Red);
            string action=game.State==Round.Phase.Over?"再来一局":game.State==Round.Phase.Ready?(m.Server==0?"发球":"准备接发"):game.Window?"挥拍！":"等待";
            if(GUI.Button(new Rect(400,h-70,280,58),action+"   SPACE",style)) Hit();
        }
    }
}
