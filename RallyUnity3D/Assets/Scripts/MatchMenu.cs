using UnityEngine;

namespace Rally
{
    public sealed partial class RallyGame
    {
        static readonly string[] Sports={"网球","匹克球","羽毛球"};
        static readonly string[] Modes={"单打","双打","合作"};
        static readonly string[] Captions={"TENNIS","PICKLEBALL","BADMINTON"};
        int sport,mode=2;
        bool localPair,confirmExit;
        bool friendGame=true;
        PlayerRecord.Entry session;
        string PlayerName(int id) => coop && id==1?Names[2]:Names[id];
        void DifficultySlider(Rect area)
        {
            // Take the whole row, including the labels, as a single touch target.
            var e=Event.current;
            int id=GUIUtility.GetControlID(FocusType.Passive);
            float step=area.width/Levels.Length;
            if(e.type==EventType.MouseDown && e.button==0 && area.Contains(e.mousePosition))
                GUIUtility.hotControl=id;
            if(GUIUtility.hotControl==id && (e.type==EventType.MouseDown ||
                e.type==EventType.MouseDrag || e.type==EventType.MouseUp)){
                level=Mathf.Clamp(Mathf.FloorToInt((e.mousePosition.x-area.x)/step),0,Levels.Length-1);
                if(e.type==EventType.MouseUp)GUIUtility.hotControl=0;
                e.Use();
            }

            float x=area.x+step*.5f,y=area.y+24;
            Card(new Rect(x,y-6,step*(Levels.Length-1),12),"97C0A8",5,3,0);
            if(level>0)Fill(new Rect(x,y-3,step*level,6),Sun);
            for(int i=0;i<Levels.Length;i++){
                float center=x+i*step;
                if(i==level){
                    Card(Tile(center,y,39),Sun,20,3,3);
                    Fill(Tile(center-6,y-7,8),Paper,4);
                }else Card(Tile(center,y,20),Paper,10,3,0);
                Text(new Rect(center-step/2,area.y+46,step,38),Levels[i],23,i==level?Sun:Paper);
            }
        }

        void Lobby()
        {
            Text(new Rect(478,13,451,60),$"★ LV. {record.Rank}    {record.Points} 积分   ·   {record.XP} XP",23,Sun);
            var id=new Rect(998,13,164,60);
            Card(id,Paper,30,2.5f,0);
            Text(id,Names[0],24);
            // Match the painted height, including the rabbit's extended ear.
            float diameter=id.height*320/(player.Animal==5?310:277.5f);
            Badge(Tile(id.x-50,id.center.y,diameter),player);
            if(Click(new Rect(id.x-85,id.y,id.width+85,id.height))){OpenProfile();return;}

            for(int i=0;i<Sports.Length;i++){
                bool active=sport==i;
                var area=new Rect(14+390*i,95,371,313);
                Card(area,active?"FFDC74":Paper,20,4,6);
                cards.Draw(i,Tile(area.center.x,area.y+111,207));
                Text(new Rect(area.x,area.yMax-102,area.width,60),Sports[i],39);
                Text(new Rect(area.x,area.yMax-51,area.width,38),Captions[i],20,"76512D");
                if(active){
                    var tick=Tile(area.xMax-34,area.y+34,40);
                    Card(tick,Pine,20,2,0);Symbol(10,tick,Paper);
                }
                if(Click(area))sport=i;
            }

            DifficultySlider(new Rect(14,428,371,84));
            var cycle=new Rect(466,434,248,74);
            Card(cycle,Sun,37,3,4);
            Text(new Rect(cycle.x,cycle.y,cycle.width-58,cycle.height),Modes[mode],31);
            Symbol(12,Tile(cycle.center.x+50,cycle.center.y,40),Brown);
            if(Click(cycle))mode=(mode+1)%Modes.Length;

            Card(new Rect(794,434,371,74),Paper,37);
            for(int i=0;i<2;i++){
                bool active=localPair==(i==1);
                var r=new Rect(802+i*179,442,176,58);
                if(active)Fill(r,Pine,29);
                Text(r,i==0?"单人 + AI":"双人同屏",24,active?Paper:Brown);
                if(Click(r))localPair=i==1;
            }

            for(int x=14;x<1160;x+=18)Fill(new Rect(x,528,10,2),"669280");
            string hint=localPair?"1P 右侧 / 空格   ·   2P 左侧 / F   ·   "+(mode==2?"合作连拍":mode==1?"同队对抗 AI":"隔网对抗"):
                mode==2?"与 AI 队友合作，每 10 拍奖励 50 分和 10 经验。":
                mode==1?"与 zxaura 组队对抗 AI，自动发球和跑位。":"挑战 AI，看到提示时点球场或按空格挥拍。";
            Text(new Rect(14,542,localPair?590:754,70),hint,23,Paper);
            if(localPair){
                var box=Tile(635,577,29);
                Card(box,friendGame?Sun:Paper,6,2,0);
                if(friendGame)Symbol(10,box,Brown);
                Text(new Rect(656,542,86,70),"好友局",23,Sun);
                if(Click(new Rect(609,542,144,70)))friendGame=!friendGame;
            }
            var start=new Rect(794,542,371,70);
            Card(start,Tomato,35,3,4);
            Text(new Rect(start.x,start.y,start.width-58,start.height),"开始运动",31,Paper);
            Symbol(8,Tile(start.center.x+90,start.center.y,42),Paper);
            if(Click(start)){
                pickle=sport==1; bad=sport==2;
                pairs=mode==1; coop=mode==2; dual=localPair;
                panel=Panel.Court; NewMatch();
            }
        }

        string NextServe => coop?"队友送球":(pairs?Names[game.Score.Sender]:game.Score.Server==0?"我方":"对方")+game.Serve;
        void Broadcast(float mid,float h)
        {
            var m=game.Score;
            bool done=m.Winner>=0, result=game.State==Round.Phase.Break || done;
            for(int i=0;i<2;i++){
                bool near=i==0;
                float edge=near?12:canvasWidth-12;
                float signX=near?1:-1;
                bool serving=!coop && !done && m.Server==i;
                string score=coop?((game.Rally+1-i)/2).ToString():m.Display(i);
                string detail=coop?(near?"我的回球":"队友回球"):
                    pickle?(serving?(pairs?$"第 {m.ServiceNumber} 发球员":"发球"):"11 分制"):
                    bad?$"{m.Games[i]} 局":$"{m.Sets[i]} 盘    {m.Games[i]} 局";
                string bg=coop?Pine:near?"215A99":"BD3C29";
                var sub=new Rect(edge+signX*157-101,61,202,38);
                Fill(sub,Brown,18);Text(sub,detail,20,Sun);
                Card(new Rect(edge+(near?22:-301),14,279,56),bg,24);
                if(serving)Fill(Tile(edge+signX*210,42,12),Sun,6);
                var points=new Rect(edge+signX*259-36,20,72,44);
                bool flash=result && game.PointWinner==i && game.Age<.9f;
                Fill(points,flash?Sun:near&&!coop?"143D6C":coop?"0F443C":"8D2516",16);
                Text(points,score,30,flash?Brown:Paper);
                Text(new Rect(edge+signX*142-70,12,140,58),pairs?(near?"我方":"对方"):PlayerName(i),23,Paper);
                var badge=Tile(edge+signX*38,42,84);
                Badge(badge,near?player:CourtBadgeKit(1,coop));
                if(near && !paused && Click(badge)){OpenProfile();return;}
            }
            var center=new Rect(mid-130,11,260,52);
            Card(center,Brown,22);
            Text(center,$"第 {game.RoundNumber} 回合",28,Sun);
            string hint=done?(m.Winner==0?"我方获胜":"对方获胜"):game.State==Round.Phase.Ready?(game.Hold?"挥拍继续":NextServe):
                coop?$"{game.Rally} / {(game.Rally/10+1)*10} 拍   ·   {session.B} 分":
                result?m.Situation:game.InShots==0?NextServe:$"本分已打 {game.InShots} 拍";
            if(coop && !result && game.Rally>0 && game.Rally%10==0)
                hint=$"{game.Rally} 拍  +50 分  +10 XP";
            var bar=new Rect(mid-139,59,278,37);
            Card(bar,Paper,16,2,0);Text(bar,hint,20);
            if(coop){
                Fill(new Rect(mid-98,96,196,6),Brown,3);
                if(game.Rally>0)Fill(new Rect(mid-96,97,(game.Rally-1)%10*19.2f+19.2f,4),Sun,2);
            }
            if(paused)return;
            if(result){
                float t=game.Age/.9f;
                if(t<1)PopText(game.PointText,mid,h*.49f-24*t,t,49,game.PointText=="出界"?"FF9271":Sun);
            }else if(game.Notice!=""){
                // A shot belongs to the striker, even after the target switches to the other side.
                var tag=tags[game.RatedHit?game.Striker:game.Receiver];
                float t=game.RatedHit?game.Age/.76f:0;
                if(t>=1)return;
                string message=game.RatedHit?game.Notice+"!":game.Notice=="EARLY"?"挥拍过早":
                    game.Notice=="WAIT"?"稍等一下":"先等球落地";
                float x=tag.center.x, y=tag.yMin-23-17*t;
                if(tag.yMin<146){
                    x+=(x>mid?-1:1)*(tag.width/2+92);
                    y=tag.center.y-12*t;
                }
                PopText(message,Mathf.Clamp(x,95,canvasWidth-95),Mathf.Max(124,y),t,30,"FFE758");
            }
        }

        void PopText(string message,float x,float y,float t,int size,string color)
        {
            if(message.Length==0)return;
            float scale=t<.12f?.72f+3*t:1+.08f*Mathf.Clamp01(1-(t-.12f)/.16f);
            int fontSize=Mathf.RoundToInt(size*scale);
            var saved=GUI.color;
            GUI.color=new Color(1,1,1,Mathf.Clamp01((1-t)*3.4f));
            for(int i=0;i<8;i++){
                float a=i*Mathf.PI/4;
                float stroke=fontSize*.095f;
                Text(new Rect(x-155+stroke*Mathf.Cos(a),y-38+stroke*Mathf.Sin(a),310,80),message,fontSize,Brown);
            }
            Text(new Rect(x-155,y-40,310,80),message,fontSize,color);
            GUI.color=saved;
        }

        void Rest(float mid,float h)
        {
            if(tuning){LookPanel();return;}
            float y=h*.5f-189;
            Card(new Rect(mid-383,y,766,385),Paper,24,4,6);
            Text(new Rect(mid-378,y+14,756,58),confirmExit?"结束本次运动？":"中场休息",34);
            string summary=coop?$"共接回 {session.Returns} 拍，最佳 {session.A} 拍，获得 {session.B} 分和 {session.XP} 经验。":
                game.Score.Winner<0?"退出后未完成的比赛不计入战绩。":"本场战绩已保存。";
            string rules=coop?"累计 50、150、300 分点亮三星，且每轮满 10 拍可得第 4 星。":
                bad?"羽毛球落地前回击，每球得分。21 分领先 2 分或先到 30 分，三局两胜。":
                pickle?"发球、接发须先弹地。仅发球方得分，11 分领先 2 分获胜。":
                "0 → 15 → 30 → 40，平分后连赢两分。6 局领先两局赢一盘，6 平抢七。";
            Text(new Rect(mid-375,y+83,750,40),confirmExit?summary:rules,20,Pine);
            if(!confirmExit){
                Text(new Rect(mid-358,y+135,716,37),dual?"1P 右侧或空格键，2P 左侧或 F 键":"点球场或按空格键挥拍，自动发球和跑位。",21);
                if(Button(new Rect(mid-352,y+196,132,55),musicOn?"音乐 开":"音乐 关",22)){
                    musicOn=!musicOn;PlayerPrefs.SetInt("RallyMusic",musicOn?1:0);
                }
                if(Button(new Rect(mid-209,y+196,132,55),fxOn?"音效 开":"音效 关",22)){
                    fxOn=!fxOn;PlayerPrefs.SetInt("RallyFX",fxOn?1:0);
                }
                if(Button(new Rect(mid-66,y+196,132,55),"画面调节",22,Sun)){tuning=true;return;}
                if(Button(new Rect(mid+220,y+196,132,55),"更换形象",22)){OpenEditor();return;}
                if(Button(new Rect(mid+77,y+196,132,55),"重新开始",22)){NewMatch();return;}
            }else if(Recording)Text(new Rect(mid-360,y+177,720,46),"退出时会自动保存录屏",22);
            if(Button(new Rect(mid-308,y+291,290,62),confirmExit?(coop?"结束并结算":"确认退出"):"结束运动",25,Tomato,Paper)){
                if(!confirmExit){confirmExit=true;return;}
                StopClip();paused=confirmExit=false;
                if(coop)ShowResults();
                else panel=Panel.Start;
                return;
            }
            if(Button(new Rect(mid+18,y+291,290,62),"继续比赛",25,Pine,Paper))paused=confirmExit=false;
        }

        void OnGUI()
        {
            if(game==null)return;
            Rect safe=Screen.safeArea;
            float scale=Mathf.Min(safe.width/1080f,safe.height/640f);
            if(scale<=0)return;
            if(panel==Panel.Results){DrawResults(safe);return;}
            if(selecting){ClubView(safe);return;}
            float h=safe.height/scale;
            canvasWidth=safe.width/scale;
            float mid=canvasWidth/2;
            left=safe.x;top=Screen.height-safe.yMax;
            GUI.matrix=Matrix4x4.TRS(new Vector3(left,top,0),Quaternion.identity,Vector3.one*scale);
            DrawIDs(scale,h);
            Broadcast(mid,h);
            if(selecting)return;
            if(IsPosterPreview){
                if(Button(new Rect(14,h-88,165,64),"返回大厅",23))EndPosterPreview(false);
                if(Button(new Rect(canvasWidth-196,h-88,182,64),"开始比赛",23,Tomato,Paper))EndPosterPreview(true);
                return;
            }
            if(paused){
                if(!PreviewingLook||confirmExit||tuning)Rest(mid,h);
                return;
            }
            float y=h-88;
            if(Button(new Rect(14,y,95,70),"暂停",23)){paused=true;return;}
            if(Button(new Rect(121,y,110,70),baseline?"底线":"2.5D",24,Sun)){SwitchView();return;}
            float recWidth=Recording?135:112;
            var rec=new Rect(243,y,recWidth,70);
            Card(rec,Recording?Tomato:Paper,35);
            Fill(Tile(rec.x+23,rec.center.y,19),Recording?Paper:Tomato,Recording?3:10);
            Text(new Rect(rec.x+32,y,recWidth-42,70),Recording?Elapsed:"录屏",23,Recording?Paper:Brown);
            if(Click(rec)){ToggleClip();return;}
            if(Button(new Rect(rec.xMax+12,y,96,70),"退出",23)){confirmExit=paused=true;return;}
            if(clipNoticeUntil>Time.realtimeSinceStartup){
                var note=new Rect(mid-287,h-168,574,48);
                Card(note,Brown,22);Text(note,clipNotice,20,Paper);
            }
            for(int pad=1;pad<=(dual?2:1);pad++){
                bool live=game.Window && game.PlayerFor(game.Receiver)==pad;
                string action=game.State==Round.Phase.Over?"再来一场":game.State==Round.Phase.Break?"自动续球":
                    game.State==Round.Phase.Ready?(game.Hold?"挥拍继续":"准备"):live?"挥拍！":
                    game.Incoming && game.PlayerFor(game.Receiver)==pad?"准备挥拍":game.Receiver==2?"队友接球":"相持中";
                var target=pad==1?new Rect(canvasWidth-214,h-112,198,96):new Rect(14,h-203,198,96);
                Card(target,live?"E9FC60":pad==1?Tomato:"156692",48);
                Text(target,(dual?pad+"P  ":"")+action,dual?25:31,live?Brown:Paper);
                if(Click(target)){Hit(pad);return;}
            }
            var e=Event.current;
            if(e.type==EventType.MouseDown && e.button==0 && GUIUtility.hotControl==0){
                Hit(dual && e.mousePosition.x<mid?2:1);e.Use();
            }
        }
    }
}
