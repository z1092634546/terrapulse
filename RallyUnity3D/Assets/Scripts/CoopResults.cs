using UnityEngine;

namespace Rally
{
    public sealed partial class RallyGame
    {
        // The three ordinary stars fan out to admit the bonus star. Positions
        // and times match the 1200 x 620 web stage. Art is shared via atlas.py.
        static readonly float[] LandAt={.16f,.52f,.88f,1.46f};
        static readonly float[] Pitch={.87f,1.05f,1.28f,1.12f};
        Sheet rays,ribbon,prizes;
        readonly Figure partnerFigure=new Figure();
        float awardStart;
        int sounded;

        void ShowResults()
        {
            if(rays==null){
                rays=new Sheet("Rays",1,1);
                ribbon=new Sheet("Ribbon",1,1);
                if(prizes==null)prizes=new Sheet("Prizes",4,1);
            }
            // Credit already saved the score and XP on each successful return.
            session.Stars=session.EarnedStars();
            if(session.Returns>0)SaveRecord();
            sounded=0;
            awardStart=Time.unscaledTime;
            panel=Panel.Results;
        }
        void LeaveResults(bool replay)
        {
            speaker.pitch=1;
            panel=replay?Panel.Court:Panel.Start;
            if(replay)NewMatch();
        }
        void AwardSound()
        {
            if(sounded>=session.Stars || Time.unscaledTime-awardStart<LandAt[sounded])return;
            speaker.pitch=Pitch[sounded];
            Sound(sounded==3?"Point":"Perfect");
            sounded++;
        }
        void DrawStars(float time)
        {
            int count=session.Stars;
            float move=count==4?Mathf.SmoothStep(0,1,(time-1.15f)/.28f):0;
            var matrix=GUI.matrix;
            for(int i=0;i<(count==4?4:3);i++){
                float age=time-LandAt[i];
                if(i==3 && age<0)continue;
                float dx=Mathf.Lerp((i-1)*160,(i-1.5f)*134,move);
                float x=600+dx, y=226+Mathf.Lerp(i==1?-1:9,i==1||i==2?-1:10,move);
                float w=Mathf.Lerp(i==1?156:140,i==3?150:135,move);
                GUIUtility.RotateAroundPivot(dx*.00097f*Mathf.Rad2Deg,new Vector2(x,y));
                if(i>=count || age<.1f)prizes.Draw(0,Tile(x,y,w));
                if(i<count && age>0){
                    float u=Mathf.Clamp01(age/.36f)-1;
                    float size=w*(1+u*u*(3.3f*u+2.3f));
                    if(size>0)prizes.Draw(i==3?2:1,Tile(x,y,size));
                    if(age<.6f){
                        float v=age/.6f,d=w*(.34f+.32f*v);
                        for(int j=0;j<7;j++){
                            float a=j*2*Mathf.PI/7;
                            prizes.Draw(3,Tile(x+d*Mathf.Cos(a),y+d*Mathf.Sin(a),w*.19f*Mathf.Sin(v*Mathf.PI)));
                        }
                    }else if(i==3)prizes.Draw(3,Tile(x+w*.31f,y-w*.22f,27));
                }
                GUI.matrix=matrix;
            }
        }
        void DrawResults(Rect safe)
        {
            GUI.matrix=Matrix4x4.identity;
            rays.Draw(0,new Rect(0,0,Screen.width,Screen.height));
            float scale=Mathf.Min(safe.width/1200f,safe.height/620f);
            GUI.matrix=Matrix4x4.TRS(new Vector3(safe.center.x-600*scale,
                Screen.height-safe.center.y-310*scale,0),Quaternion.identity,Vector3.one*scale);
            ribbon.Draw(0,Tile(600,260,720));
            Text(new Rect(390,32,420,80),"合作结算",50,"792817");
            Text(new Rect(390,27,420,80),"合作结算",50,Paper);
            Text(new Rect(502,113,196,40),Sports[sport]+" · "+Levels[level],22,"875228");
            DrawStars(Time.unscaledTime-awardStart);
            Text(new Rect(355,281,490,101),session.B+" 分",session.B>99999?61:75,Pine);
            Text(new Rect(352,390,144,42),$"共 {session.Returns} 拍",24);
            Text(new Rect(497,390,186,42),$"最佳 {session.A} 拍",24);
            Text(new Rect(684,390,164,42),$"+{session.XP} XP",24,"B83D20");
            Fill(new Rect(495,399,2,24),"CEA978");
            Fill(new Rect(683,399,2,24),"CEA978");
            int stars=session.Stars;
            string tip=stars==4?"每轮都满 10 拍，点亮第 4 颗星！":
                stars==3?$"{session.Qualified} / {session.Rounds} 轮达标 · 每轮满 10 拍解锁第 4 星":
                $"再得 {PlayerRecord.StarGoals[stars]-session.B} 分点亮第 {stars+1} 颗星";
            Text(new Rect(330,437,540,36),tip,21,stars==4?Pine:"80502B");

            var kit=player;
            kit.Pose=1;
            DrawFigure(model,kit,0,Tile(151,291,302),512);
            var teammate=new Kit(animal==5?6:5,sign==4?10:4,0,3,1);
            DrawFigure(partnerFigure,teammate,0,Tile(1049,291,302),512);
            for(int i=0;i<2;i++){
                var label=new Rect(i==0?0:898,450,302,40);
                Text(label,PlayerName(i),25,Brown);
                label.y-=3;
                Text(label,PlayerName(i),25,Paper);
            }
            if(Button(new Rect(323,528,250,74),"返回大厅",29,Paper,Brown,13)){LeaveResults(false);return;}
            if(Button(new Rect(596,528,281,74),"再来一场",29,Sun,Brown,5))LeaveResults(true);
        }
    }
}
