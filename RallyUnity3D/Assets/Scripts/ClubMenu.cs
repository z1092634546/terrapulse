using UnityEngine;
using System.Collections.Generic;

namespace Rally
{
    // The lobby, player profile and court share a saved kit. Editing uses a
    // value copy. Neither navigation nor saving calls NewMatch or steps the ball.
    public sealed partial class RallyGame
    {
        enum Panel { Court, Start, Profile, Edit, Results }
        Panel panel, profileOrigin, editOrigin;
        Kit player, draft;
        int tab, historyPage, openingTab, historyFilter, editTab;
        string account,registered;
        float yaw,dragStart,dragAngle;
        Vector2 down;
        bool dragged,showAvatar;
        Turntable viewer;
        readonly Figure model=new Figure();
        // Cache uploads across IMGUI layout, paint and mouse events.
        sealed class Figure
        {
            Texture2D image;
            Kit last;
            float angle;
            byte[] pixels;
            public void Draw(Turntable viewer,Kit kit,float yaw,Rect rect,int size)
            {
                if(Event.current.type!=EventType.Repaint)return;
                if(image==null||angle!=yaw||last.Animal!=kit.Animal||last.Expression!=kit.Expression||
                   last.Sign!=kit.Sign||last.Pose!=kit.Pose){
                    if(image==null){
                        image=new Texture2D(size,size,TextureFormat.RGBA32,false);
                        image.wrapMode=TextureWrapMode.Clamp;
                        pixels=new byte[size*size*4];
                    }
                    viewer.Render(kit,yaw,size,pixels);
                    image.LoadRawTextureData(pixels);
                    image.Apply(false,false);
                    last=kit;angle=yaw;
                }
                GUI.DrawTexture(rect,image);
            }
            public void Dispose(){if(image!=null)UnityEngine.Object.Destroy(image);}
        }
        void DrawFigure(Figure figure,Kit kit,float angle,Rect area,int size)
        {
            if(viewer==null)viewer=new Turntable(Resources.Load<TextAsset>("Club/Turntable").bytes);
            figure.Draw(viewer,kit,angle,area,size);
        }
        // Unity feeds both touch and mouse events through the IMGUI pointer.
        // Capture a single drag so releasing outside the poster cannot tap a tab.
        bool HandleModel(Rect rect,bool profile)
        {
            Event e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive);
            if(e.type==EventType.MouseDown && e.button==0 && rect.Contains(e.mousePosition)){
                GUIUtility.hotControl=id; down=e.mousePosition; dragStart=yaw;
                dragged=false;e.Use();
            }else if(GUIUtility.hotControl==id){
                if(e.type==EventType.MouseDrag){
                    Vector2 delta=e.mousePosition-down;
                    if(delta.sqrMagnitude>64)dragged=true;
                    if(dragged){
                        dragAngle=dragStart+Mathf.PI*2*delta.x/rect.width;
                        yaw=Turntable.DragAngle(dragAngle,false);
                    }
                    e.Use();
                }else if(e.type==EventType.MouseUp){
                    GUIUtility.hotControl=0; e.Use();
                    if(dragged)yaw=Turntable.DragAngle(dragAngle,true);
                    if(profile&&!dragged&&rect.Contains(e.mousePosition)){OpenEditor();return true;}
                }
            }
            return false;
        }
        PlayerRecord record;
        const string RecordKey="RallyRecord1";
        const string Brown="301E14", Pine="125748", Paper="FFF6DF", Sun="FFCF52", Tomato="DC4228";
        static readonly string[] Dressing={"MBTI","星座","表情","动作","背景图案"};
        static readonly string[] Pages={"个人资料","历史对局","社交"};
        static readonly string[] Faces={"微笑","嘟嘴","偷瞄","大笑","歪嘴","一字嘴","搞怪","生气","流泪"};
        static readonly int[] TabIcons={0,1,2,11,3};
        static readonly string[] Prints={"落日放射","碧海棋盘","蜂蜜波点","薄荷条纹","靛蓝星光","草莓棋盘","海盐放射","紫罗兰"};
        static readonly int[] Elevation={97,91,110,123,119,151,94,104,105,109,72,86,67,99,86,114};
        readonly Dictionary<int,GUIStyle> fonts = new Dictionary<int,GUIStyle>();
        Sheet faces, shirts, badges, patterns, icons, cards;
        void LoadClub()
        {
            draft=player=new Kit(PlayerPrefs.GetInt("RallyAnimal",7),PlayerPrefs.GetInt("RallySign",10),
                PlayerPrefs.GetInt("RallyFace"),PlayerPrefs.GetInt("RallyPattern"),PlayerPrefs.GetInt("RallyPose"));
            account=PlayerPrefs.GetString("RallyAccount");
            registered=PlayerPrefs.GetString("RallyRegistered");
            if(string.IsNullOrEmpty(account)||string.IsNullOrEmpty(registered)){
                account="RC-"+System.Guid.NewGuid().ToString("N").Substring(0,8).ToUpperInvariant();
                registered=System.DateTime.Now.ToString("yyyy.MM.dd  HH:mm",System.Globalization.CultureInfo.InvariantCulture);
                PlayerPrefs.SetString("RallyAccount",account);
                PlayerPrefs.SetString("RallyRegistered",registered);
                PlayerPrefs.Save();
            }
            if(PlayerPrefs.HasKey(RecordKey)){
                try { record=JsonUtility.FromJson<PlayerRecord>(PlayerPrefs.GetString(RecordKey)); }
                catch(System.ArgumentException){ Debug.LogWarning("无法读取本机对局记录"); }
            }
            if(record==null || !record.Valid()) record=new PlayerRecord();
            faces=new Sheet("Heads",16,10);
            shirts=new Sheet("Shirts",6,2);
            badges=new Sheet("Badges",10,11,true);
            patterns=new Sheet("Prints",8,1);
            icons=new Sheet("Icons",8,2);
            cards=new Sheet("Cards",3,1);
            panel=Panel.Start;
        }
        void OpenProfile()
        {
            profileOrigin=panel;
            draft=player;
            openingTab=tab;
            panel=Panel.Profile; tab=historyPage=historyFilter=0; yaw=0;
        }
        void OpenEditor()
        {
            editOrigin=panel;editTab=tab;
            panel=Panel.Edit; draft=player; showAvatar=false;
            tab=0; yaw=0;
        }
        void BackFromClub()
        {
            if(panel==Panel.Results){LeaveResults(false);return;}
            if(panel==Panel.Start)return;
            if(panel==Panel.Edit){
                draft=player;panel=editOrigin;tab=editTab;
            }else{
                panel=profileOrigin;tab=openingTab;
            }
            yaw=0;
        }
        void SaveKit()
        {
            player=draft;
            PlayerPrefs.SetInt("RallyAnimal",player.Animal);
            PlayerPrefs.SetInt("RallySign",player.Sign);
            PlayerPrefs.SetInt("RallyFace",player.Expression);
            PlayerPrefs.SetInt("RallyPattern",player.Pattern);
            PlayerPrefs.SetInt("RallyPose",player.Pose);
            PlayerPrefs.Save();
            BackFromClub();
        }

        sealed class Sheet
        {
            readonly Texture2D texture;
            readonly int columns,rows;
            public Sheet(string name,int columns,int rows,bool mipmaps=false)
            {
                this.columns=columns; this.rows=rows;
                texture=new Texture2D(2,2,TextureFormat.RGBA32,mipmaps);
                texture.LoadImage(Resources.Load<TextAsset>("Club/"+name).bytes,true);
                texture.wrapMode=TextureWrapMode.Clamp;
                if(mipmaps)texture.filterMode=FilterMode.Trilinear;
            }
            public void Draw(int index,Rect area)
            {
                // Inset by half a texel to avoid sampling the neighbouring tile.
                float dx=.5f/texture.width,dy=.5f/texture.height;
                var uv=new Rect((float)(index%columns)/columns+dx,1-(index/columns+1f)/rows+dy,
                                1f/columns-2*dx,1f/rows-2*dy);
                // Cover a rectangular poster or swatch without stretching the motif.
                if (area.width!=area.height){
                    var center=uv.center;
                    if (area.width<area.height) uv.width*=area.width/area.height;
                    else uv.height*=area.height/area.width;
                    uv.center=center;
                }
                GUI.DrawTextureWithTexCoords(area,texture,uv);
            }
        }
        static Rect Tile(float centerX,float centerY,float size)
        {
            return new Rect(centerX-size/2,centerY-size/2,size,size);
        }
        static float FaceScale(int n,float height)
        {
            // The mane is wider than the other faces.
            return height/Mathf.Max(n==8?252:217,Elevation[n]+72);
        }
        void Face(int n,int expression,float x,float y,float scale)
        {
            faces.Draw(n+16*expression,Tile(x,y-32*scale,256*scale));
        }
        Kit CourtBadgeKit(int id,bool partner)
        {
            int species=id==1?(animal==5?6:5):(animal+4*(id-1))%16;
            int shirt=id==1?(sign==4?10:4):(sign+3*(id-1))%12;
            return new Kit(species,shirt,0,partner?3:5,id==1?5:id==2?1:3);
        }
        // Match RallyAvatar.layers. Only the tail and the long ears have
        // the extra margin baked into their tiles. Move all other layers together.
        void Badge(Rect area, Kit kit)
        {
            if(Event.current.type!=EventType.Repaint)return;
            int n=kit.Animal,p=kit.Pose;
            var circle=area;
            if(n==7)circle.x+=area.width*14/320;
            if(n==5)circle.y+=area.height*16/320;
            int family=n==1?1:n==12?2:n==15?3:0;
            badges.Draw(kit.Pattern,circle);
            if(n==7)badges.Draw(20,area);
            badges.Draw(8+kit.Sign,circle);
            if(p==2)badges.Draw(81+n,circle);
            badges.Draw(97+p,circle);
            badges.Draw(21+n,n==5?area:circle);
            badges.Draw(45+9*family+kit.Expression,circle);
            badges.Draw(37+p,circle);
        }
        static void Fill(Rect rect,string bg,float radius=0)
        {
            GUI.DrawTexture(rect,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,Tint(bg),0,radius);
        }
        void Text(Rect rect,string value,int size,string color=Brown)
        {
            if(!fonts.TryGetValue(size,out var style)){
                style=new GUIStyle(GUI.skin.label){font=font,fontSize=size,fontStyle=FontStyle.Bold,
                    padding=new RectOffset(),alignment=TextAnchor.MiddleCenter,wordWrap=false};
                fonts[size]=style;
            }
            style.normal.textColor=Tint(color);
            GUI.Label(rect,value,style);
        }
        static void Card(Rect r,string color,float radius=15,float width=2.5f,float shadow=3,string stroke=Brown)
        {
            if(shadow>0) Fill(new Rect(r.x,r.y+shadow,r.width,r.height),stroke,radius);
            Fill(r,stroke,radius);
            Fill(new Rect(r.x+width,r.y+width,r.width-width*2,r.height-width*2),color,radius-width);
        }
        void Symbol(int i,Rect rect,string color)
        {
            GUI.color=Tint(color);icons.Draw(i,rect);GUI.color=Color.white;
        }
        static bool Click(Rect r){return GUI.Button(r,GUIContent.none,GUIStyle.none);}
        bool Button(Rect r,string label,int size=24,string bg=Paper,string color=Brown,int symbol=-1)
        {
            Card(r,bg,r.height/2);
            if(symbol>=0){
                float w=size*1.3f;
                Symbol(symbol,Tile(r.center.x-(label.Length*size+8)/2,r.center.y,w),color);
                Text(new Rect(r.x+(w+8)/2,r.y,r.width,r.height),label,size,color);
            }else Text(r,label,size,color);
            return Click(r);
        }
        void Brand()
        {
            for(int i=0;i<3;i++)Fill(new Rect(i==1?12:18,32+10*i,34,4),Sun,2);
            Card(Tile(70,43,56),Sun,28,3,3);
            Symbol(15,Tile(70,43,58),Milk);
            Text(new Rect(104,14,185,64),"一拍即合",42,Brown);
            Text(new Rect(104,10,185,64),"一拍即合",42,Paper);
            Text(new Rect(296,15,176,60),"RALLY CLUB",25,Sun);
        }
        void ClubView(Rect safe)
        {
            GUI.matrix=Matrix4x4.identity;
            Fill(new Rect(0,0,Screen.width,Screen.height),Pine);
            float scale=Mathf.Min(safe.width/1180f,safe.height/630f);
            GUI.matrix=Matrix4x4.TRS(new Vector3(safe.center.x-590*scale,
                Screen.height-safe.center.y-315*scale,0),Quaternion.identity,Vector3.one*scale);
            Brand();
            bool profile=panel==Panel.Profile;
            if(panel==Panel.Start){ Lobby(); return; }
            if(Button(new Rect(1012,13,150,60),"返回",24,Paper,Brown,13)){
                BackFromClub();return;
            }

            Card(new Rect(14,90,1152,520),Paper,22,4,6);
            var poster=new Rect(19,95,404,510);
            Fill(poster,"FFF1C9");
            bool flat=!profile && showAvatar;
            GUI.color=new Color(1,1,1,flat?.12f:.61f);
            patterns.Draw(draft.Pattern,poster);
            GUI.color=Color.white;
            Fill(new Rect(423,92,3,515),Brown);
            Fill(new Rect(19,95,404,65),"FFF1C9BC");
            Fill(new Rect(19,536,404,69),"FFF1C9CD");
            if(profile)Text(new Rect(20,96,402,61),"—  玩家主页  —",25);
            else{
                Card(new Rect(110,101,222,53),Paper,26);
                for(int i=0;i<2;i++){
                    var button=new Rect(116+106*i,107,104,41);
                    bool selected=flat==(i==1);
                    if(selected)Fill(button,Pine,21);
                    Text(button,i==0?"全身":"头像",22,selected?Paper:Brown);
                    if(Click(button)){showAvatar=i==1;return;}
                }
            }
            if(flat)Badge(Tile(221,347,362),draft);
            else{
                if(HandleModel(poster,profile))return;
                DrawFigure(model,draft,yaw,Tile(221,347,358),512);
            }
            if(profile){
                Card(Tile(381,185,50),Paper,25);
                Symbol(9,Tile(381,185,30),Brown);
            }
            Text(new Rect(20,537,402,64),"★  "+Types[draft.Animal]+" × "+Signs[draft.Sign]+"座  ★",28);
            var labels=profile?Pages:Dressing;
            Fill(new Rect(450,112,690,62),"EFDFBD",17);
            float tabWidth=682f/labels.Length;
            for(int i=0;i<labels.Length;i++){
                var rect=new Rect(454+i*tabWidth,116,tabWidth,54);
                if(i==tab)Fill(rect,Pine,14);
                string color=i==tab?Paper:"695036";
                Symbol(profile?i+4:TabIcons[i],Tile(rect.center.x-(profile?13:11)*labels[i].Length,143,profile?32:25),color);
                Text(new Rect(rect.x+21,116,rect.width,54),labels[i],profile?23:19,color);
                if(Click(rect)){tab=i;if(profile)historyPage=historyFilter=0;return;}
            }
            if(profile)DrawProfile();
            else DrawOptions();
        }
        void DrawOptions()
        {
            int count=tab==0?16:tab==1?12:tab==2?9:8, cols=tab==2?3:4;
            int selected=tab==0?draft.Animal:tab==1?draft.Sign:tab==2?draft.Expression:tab==3?draft.Pose:draft.Pattern;
            float dx=700f/cols,dy=336f/(count/cols);
            for(int i=0;i<count;i++){
                float x=450+i%cols*dx, y=192+i/cols*dy;
                var r=new Rect(x,y,dx-10,dy-10);
                bool active=i==selected;
                Card(r,active?"FFDF8B":"FFFAF0",14,active?3:2,active?4:2,active?Brown:"DFC8A1");
                if(tab==3){
                    var option=draft;
                    option.Pose=i;
                    Badge(Tile(r.center.x,r.center.y,r.height-8),option);
                }else if(tab==4){
                    patterns.Draw(i,new Rect(x+12,y+12,r.width-24,r.height-59));
                    Text(new Rect(x,r.yMax-45,r.width,41),Prints[i],22);
                }else{
                    float center=x+r.width*.26f,h=r.height*.86f;
                    if(tab==1) shirts.Draw(i,Tile(center,r.center.y,h));
                    else{
                        int n=tab==0?i:draft.Animal;
                        float k=FaceScale(n,h);
                        Face(n,tab==0?0:i,center,r.center.y+(Elevation[n]-64)*.5f*k,k);
                    }
                    string label=tab==0?Types[i]:tab==1?Signs[i]+"座":Faces[i];
                    Text(new Rect(x+r.width*.47f,y,r.width*.51f,r.height),label,tab==1?21:23);
                }
                if(active){
                    Card(Tile(r.xMax-7,y+7,28),Tomato,14,1.7f,0);
                    Symbol(10,Tile(r.xMax-7,y+7,23),Paper);
                }
                if(Click(r)){
                    if(tab==0)draft.Animal=i;
                    if(tab==1)draft.Sign=i;
                    if(tab==2)draft.Expression=i;
                    if(tab==3)draft.Pose=i;
                    if(tab==4)draft.Pattern=i;
                    if(tab==2||tab==3)yaw=0;
                    return;
                }
            }
            if(Button(new Rect(450,538,210,55),"随机搭配",23,Paper,Brown,7)){
                draft=new Kit(Random.Range(0,16),Random.Range(0,12),Random.Range(0,9),Random.Range(0,8),Random.Range(0,8));
                yaw=0;
            }
            var save=new Rect(800,538,340,55);
            if(Button(save,"保存形象",26,Tomato,Paper)){SaveKit();return;}
            Symbol(8,Tile(1085,565,36),Paper);
        }
        void DrawProfile()
        {
            if(tab==1){DrawHistory();return;}
            if(tab==2){DrawSocial();return;}
            string[] keys={"ID","游戏帐号","等级","最佳得分","游戏对局次数","注册时间"};
            string[] values={Names[0],account,"LV. "+record.Rank,record.HighScore+" 分",record.GamesPlayed+" 场",registered};
            Card(new Rect(450,193,690,126),"FFE297",18,2.5f,0);
            Fill(new Rect(460,451,670,2),"E5C896");
            for(int i=0;i<6;i++){
                float x=450+i%2*345,y=193+i/2*132;
                if(i%2==0)Fill(new Rect(794,y+26,1.5f,74),"BE9958");
                Text(new Rect(x,y+18,345,36),keys[i],21,"775433");
                Text(new Rect(x,y+51,345,54),values[i],i==5?23:28,i>1?Pine:Brown);
            }
        }
        void DrawSocial()
        {
            if(record.Recent.Count==0){
                Text(new Rect(450,302,690,62),"还没有同场球友",30);
                Text(new Rect(450,368,690,52),"完成对局后，在这里查看队友和对手。",21,"775A39");
                return;
            }
            Text(new Rect(450,188,124,48),"最近同场",24,Pine);
            int row=0;
            foreach(int id in new[]{2,1,3}){
                int count=0, who=id;
                foreach(var entry in record.Recent)if(entry.WithPlayer(id)){
                    if(count==0&&entry.Coop)who=1;
                    count++;
                }
                if(count==0)continue;
                float y=244+row++*118;
                var r=new Rect(450,y,690,104);
                Card(r,"FFFAF0",14,2,2,"DFC8A1");
                Badge(Tile(508,r.center.y,98),CourtBadgeKit(who,id==2));
                Text(new Rect(557,y,145,104),Names[id],24);
                Text(new Rect(703,y,208,104),(id==2?"队友":"对手")+$" · {count} 场",21,"775433");
                Text(new Rect(939,y,143,104),"查看对局",21,Pine);
                Symbol(8,Tile(1096,r.center.y,32),Pine);
                if(Click(r)){historyFilter=id;historyPage=0;tab=1;return;}
            }
        }
        void DrawHistory()
        {
            const int perPage=4;
            var entries=historyFilter==0?record.Recent:record.Recent.FindAll(e=>e.WithPlayer(historyFilter));
            int count=entries.Count, pages=(count+perPage-1)/perPage;
            if(count==0){
                Text(new Rect(450,302,690,62),"还没有对局记录",30);
                Text(new Rect(450,368,690,52),"完成比赛或接回合作来球后，这里会显示记录。",21,"775A39");
                return;
            }
            for(int i=0;i<perPage && historyPage*perPage+i<count;i++){
                var e=entries[historyPage*perPage+i];
                float y=192+i*81;
                var stamp=Tile(484,y+33,53);
                Fill(stamp,e.Coop?Pine:e.Practice?"397398":e.A>e.B?Pine:"A73D25",27);
                Text(stamp,e.Result,21,Paper);
                string sport=Sports[e.Bad?2:e.Pickle?1:0]+(e.Coop?"连拍":e.Practice||e.Doubles?"双打":"单打");
                Text(new Rect(520,y,e.WithFriend?190:224,34),sport+" · "+Levels[e.Level],22);
                if(e.WithFriend){
                    var badge=Tile(722,y+17,28);
                    Card(badge,Sun,6,1.5f,0,"A76521");
                    Text(badge,"友",19);
                }
                Text(new Rect(520,y+32,224,29),e.Coop?$"最佳 {e.A} 拍 · 共 {e.Returns} 拍":e.Practice?$"和 {Names[2]} · {e.Rounds} 回合":"对手 "+Names[1],18,"775A39");
                bool rated=e.Coop && e.Stars>0 && e.Stars<=4;
                Text(new Rect(740,y,194,rated?34:62),e.Score,e.Coop?18:23);
                if(rated){
                    if(prizes==null)prizes=new Sheet("Prizes",4,1);
                    for(int j=0;j<e.Stars;j++)
                        prizes.Draw(j==3?2:1,Tile(837+23*(j-(e.Stars-1)*.5f),y+48,23));
                }
                Text(new Rect(931,y,204,62),e.Date,20,"775A39");
                Fill(new Rect(453,y+73,676,1.5f),"DDC8A3");
            }
            if(historyFilter!=0 && Button(new Rect(455,536,166,49),Names[historyFilter]+" ×",20,Sun)){
                historyFilter=historyPage=0;return;
            }
            float x=historyFilter==0?583:674;
            if(historyPage>0 && Button(new Rect(x,536,133,49),"上一页",20)) historyPage--;
            Text(new Rect(x+147,535,130,52),$"{historyPage+1} / {pages}",22);
            if(historyPage+1<pages && Button(new Rect(x+291,536,133,49),"下一页",20)) historyPage++;
        }
    }
}
