using System;

namespace Rally
{
    public sealed class Match
    {
        public readonly bool Pickle;
        public readonly int[] Points = new int[2], Games = new int[2], Sets = new int[2];
        public int Server, Winner = -1;
        public bool Second, Tie;
        int first;
        public Match(bool pickle) { Pickle = pickle; }
        public bool Right => (Pickle ? Points[Server] : Points[0]+Points[1]) % 2 == 0;
        public string Display(int i)
        {
            int a=Points[i], b=Points[1-i];
            if (Pickle || Tie) return a.ToString();
            if (Math.Min(a,b)>=3) return a>b ? "AD" : "40";
            return new[]{"0","15","30","40"}[a];
        }
        public string Fault()
        {
            if (!Pickle && !Second) { Second=true; return "SECOND SERVE"; }
            return Award(1-Server);
        }
        public string Award(int i)
        {
            if (Winner>=0) return "MATCH";
            int other=1-i;
            Second=false;
            if (Pickle && i!=Server) { Server=i; return "SIDE OUT"; }
            int n=++Points[i], lead=n-Points[other];
            if (Pickle)
            {
                if (n>=11 && lead>=2) Winner=i;
                return "POINT";
            }
            if (lead<2 || n<(Tie?7:4))
            {
                if (Tie && (n+Points[other])%2==1) Server=1-Server;
                return !Tie && n>=3 && lead==0 ? "DEUCE" : "POINT";
            }
            Points[0]=Points[1]=0;
            Games[i]++;
            Server=1-(Tie?first:Server);
            if (Tie || (Games[i]>=6 && Games[i]-Games[other]>=2))
            {
                Tie=false;
                Games[0]=Games[1]=0;
                if (++Sets[i]==2) Winner=i;
                return "SET";
            }
            if (Games[0]==6 && Games[1]==6) { Tie=true; first=Server; }
            return "GAME";
        }
    }

    // Pure C# so rallies and scoring can be replayed without rendering or frame timing.
    public sealed class Round
    {
        public enum Phase { Ready, Flight, Break, Over }
        public Phase State { get; private set; }
        public readonly Match Score;
        readonly Random rng;
        readonly int difficulty;
        public readonly float Width, Length, Service;
        public float X,Y,Z,Age,Duration,BounceX,BounceZ;
        public readonly float[] PlayerX=new float[2];
        public int Hitter, Shot;
        public string Notice="";
        public bool Incoming => State==Phase.Flight && Hitter==1;
        public bool Window => Incoming && Age>=Duration-.24f && !early;
        public bool Queued { get; private set; }
        float startX,startZ,endX,endZ,moveStart;
        bool early,perfect,let;
        public Round(bool pickle,int level,int seed)
        {
            Score=new Match(pickle); difficulty=level; rng=new Random(seed);
            Width=pickle?3.05f:4.115f; Length=pickle?6.705f:11.885f;
            Service=pickle?2.13f:6.4f;
            Prepare();
        }
        void Prepare()
        {
            State=Phase.Ready; Age=0; Shot=0; Hitter=Score.Server;
            PlayerX[0]=Width*(Score.Right?.47f:-.47f);
            PlayerX[1]=-PlayerX[0];
            X=PlayerX[Hitter]; Z=(Hitter==0?-1:1)*Length; Y=Score.Pickle?.7f:1.7f;
            Notice=Score.Second?"SECOND SERVE":"";
        }
        public void Swing()
        {
            if (State==Phase.Ready) { Launch(Score.Server,false); return; }
            if (!Incoming || early || Queued) return;
            if (Age<Duration*.73f && Shot<=(Score.Pickle?2:1)) { Notice="LET IT BOUNCE"; return; }
            if (!Window) { early=true; Notice="EARLY"; return; }
            Queued=true; perfect=Math.Abs(Age-Duration)<.10f;
        }
        float Rand() => (float)rng.NextDouble();
        void Launch(int i,bool pressure)
        {
            Hitter=i; Shot++; State=Phase.Flight; Age=0;
            Queued=early=false; Notice=pressure?"PERFECT":"";
            int dir=i==0?1:-1;
            startX=X; startZ=Z; moveStart=PlayerX[1-i];
            Duration=(i==0?1.5f:1.76f-.16f*difficulty)*(Score.Pickle?.9f:1f);
            bool serve=Shot==1;
            float roll=Rand();
            let=serve && !Score.Pickle && roll>.98f;
            BounceX=Width*(serve?(Score.Right?-dir:dir)*(.26f+Rand()*.23f):(Rand()-.5f)*1.34f);
            BounceZ=dir*Length*(serve && !Score.Pickle?.47f:.73f);
            if (serve && roll<(Score.Pickle?.025f:Score.Second?.03f:.1f))
                BounceZ=dir*Service*(Score.Pickle?.9f:1.12f);
            if (!serve && i==1 && roll<.34f-.095f*difficulty+(pressure?.18f:0))
                BounceX=Width*1.14f;
            endZ=dir*Length*.98f;
            endX=BounceX+(BounceX-startX)*(endZ-BounceZ)/(BounceZ-startZ);
        }
        public bool Legal()
        {
            if (Math.Abs(BounceX)>Width || Math.Abs(BounceZ)>Length) return false;
            if (Shot!=1) return true;
            return startX*BounceX<=0 && (Score.Pickle?Math.Abs(BounceZ)>Service:Math.Abs(BounceZ)<=Service);
        }
        void Finish(string text)
        {
            State=Score.Winner<0?Phase.Break:Phase.Over;
            Notice=Score.Winner<0?text:Score.Winner==0?"YOU WIN":"AI WINS";
            Age=0;
        }
        public void Step(float dt)
        {
            Age+=dt;
            if (State==Phase.Break && Age>=1.25f) Prepare();
            if (State!=Phase.Flight) return;
            float t=Age/Duration, u=t/.73f, v=(t-.73f)/.27f;
            float f=Math.Min(1,t/.83f);
            PlayerX[1-Hitter]=moveStart+(endX-moveStart)*f*f*(3-2*f);
            if (u<1)
            {
                X=startX+(BounceX-startX)*u; Z=startZ+(BounceZ-startZ)*u;
                Y=(Shot==1 && Score.Pickle?.7f:1.7f)*(1-u)+(let?2.1f:7.8f)*u*(1-u);
                return;
            }
            if (!Legal()) { Finish(Shot==1?Score.Fault():"OUT  +  "+Score.Award(1-Hitter)); return; }
            if (let) { Finish("LET"); return; }
            X=BounceX+(endX-BounceX)*v; Z=BounceZ+(endZ-BounceZ)*v;
            Y=Math.Max(0,1.7f*v*(1-(Age-Duration)/.24f));
            if (t<1) return;
            if (Hitter==0 || Queued)
            {
                X=endX; Z=endZ; Y=1.7f;
                Launch(1-Hitter,Hitter==1 && perfect);
            }
            else if (Age>=Duration+.24f) Finish((early?"EARLY  ":"MISS  ")+Score.Award(1));
        }
    }
}
