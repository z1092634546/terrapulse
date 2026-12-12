using System;

namespace Rally
{
    public sealed class Match
    {
        public readonly bool Pickle, Bad, Doubles;
        public readonly int[] Points = new int[2], Games = new int[2], Sets = new int[2];
        public int Server, Winner = -1;
        public bool Second, Tie;
        int first, order, pickleServer;
        public readonly int[] RightPlayer = {0,1};
        public int ServiceNumber { get; private set; } = 2;
        public int Sender => !Doubles ? Server : Pickle ? pickleServer :
            Bad ? RightPlayer[Server] ^ (Right ? 0 : 2) : order;
        void Rotate(int index)
        {
            order=index%(Doubles?4:2);
            Server=order%2;
        }
        public string LastSet="";
        public string Situation {
            get {
                if(Winner>=0)return "全场结束";
                if(Pickle)return Math.Max(Points[0],Points[1])>=10 && Points[0]!=Points[1]?"赛点":"11 分制";
                if(Bad)return (Math.Max(Points[0],Points[1])>=20 && Points[0]!=Points[1]) ||
                    (Points[0]==29 && Points[1]==29) ? "局点" : $"第 {Games[0]+Games[1]+1} 局";
                if(!Tie && Math.Min(Points[0],Points[1])>=3 && Points[0]==Points[1])return "平分";
                int i=Points[0]>Points[1]?0:1;
                if(Points[i]>(Points[1-i]) && Points[i]>=(Tie?6:3)){
                    if(Tie || (Games[i]>=5 && Games[i]>Games[1-i]))return Sets[i]==1?"赛点":"盘点";
                    return i==Server?"局点":"破发点";
                }
                return Tie?"抢七":$"第 {Sets[0]+Sets[1]+1} 盘";
            }
        }
        public Match(bool pickle, bool badminton=false, bool doubles=false)
        {
            Pickle=pickle; Bad=badminton; Doubles=doubles;
        }
        public bool Right => Pickle && Doubles ? pickleServer==RightPlayer[Server] : (Pickle || Bad ? Points[Server] : Points[0]+Points[1]) % 2 == 0;
        public string Display(int i)
        {
            int a=Points[i], b=Points[1-i];
            if (Pickle || Bad || Tie) return a.ToString();
            if (Math.Min(a,b)>=3) return a>b ? "AD" : "40";
            return new[]{"0","15","30","40"}[a];
        }
        public string Fault()
        {
            if (!Pickle && !Bad && !Second) { Second=true; return "SECOND SERVE"; }
            return Award(1-Server);
        }
        public string Award(int i)
        {
            if (Winner>=0) return "MATCH";
            int other=1-i;
            Second=false;
            if (Pickle && i!=Server)
            {
                if (Doubles && ServiceNumber==1)
                {
                    ServiceNumber=2;
                    pickleServer^=2;
                    return "SECOND SERVER";
                }
                Server=i; ServiceNumber=1; pickleServer=RightPlayer[i];
                return "SIDE OUT";
            }
            int n=++Points[i], lead=n-Points[other];
            if ((Pickle || Bad) && Doubles && i==Server) RightPlayer[i]^=2;
            if (Bad)
            {
                Server=i;
                if ((n>=21 && lead>=2) || n==30)
                {
                    LastSet=$"{Points[0]} – {Points[1]}";
                    Points[0]=Points[1]=0;
                    RightPlayer[0]=0; RightPlayer[1]=1;
                    if (++Games[i]==2) Winner=i;
                    return "GAME";
                }
                return "POINT";
            }
            if (Pickle)
            {
                if (n>=11 && lead>=2) Winner=i;
                return "POINT";
            }
            if (lead<2 || n<(Tie?7:4))
            {
                if (Tie && (n+Points[other])%2==1) Rotate(order+1);
                return !Tie && n>=3 && lead==0 ? "DEUCE" : "POINT";
            }
            Points[0]=Points[1]=0;
            Games[i]++;
            Rotate((Tie?first:order)+1);
            if (Tie || (Games[i]>=6 && Games[i]-Games[other]>=2))
            {
                LastSet=$"{Games[0]} – {Games[1]}"; Tie=false;
                Games[0]=Games[1]=0;
                if (++Sets[i]==2) Winner=i;
                return "SET";
            }
            if (Games[0]==6 && Games[1]==6) { Tie=true; first=order; }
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
        public readonly float[] PlayerX=new float[4], PlayerZ=new float[4];
        public readonly bool Pairs, Coop, Dual;
        public int RoundNumber { get; private set; } = 1;
        public bool Hold => missing>=2;
        int missing;
        bool attempted;
        readonly int[] homeLane=new int[4];
        public int Striker, Receiver, Best;
        public int Rally => Math.Max(0,Shot-1);
        // The competitive shot counter includes the serve, but only
        // after it lands in. Faults, lets and balls sailing wide add no shots.
        public int InShots { get; private set; }
        readonly float[] lastX={-99,-99},lastDepth={-99,-99};
        readonly float[] fromX=new float[4],fromZ=new float[4],goalX=new float[4],goalZ=new float[4];
        public readonly float[] Speed=new float[4];
        public int PointWinner=-1;
        public string Result="", Reason="";
        public string PointText => Coop ? (Rally==0?"":$"{Rally} 拍") :
            Result=="LET" ? "重发" : !Legal() ? "出界" : PointWinner<0 ? "换发" : "得分";
        public bool RatedHit => Notice=="PERFECT" || Notice=="GOOD";
        public string Serve => Coop?"队友送球":(Score.Right?"右区":"左区")+(Score.Pickle||Score.Bad?"发球":Score.Second?"二发":"一发");
        public int Hitter, Shot;
        public string Notice="";
        public int PlayerFor(int id) => id==0?1:Dual && id==(Pairs?2:1)?2:0;
        public bool Incoming => State==Phase.Flight && PlayerFor(Receiver)>0;
        float OpenAt => Score.Bad ? Duration-(difficulty==0?.4f:.28f) :
            difficulty==0?Duration*.73f:Duration-.24f;
        public bool Window => Incoming && Age>=OpenAt && !early && !Queued && Legal();
        public bool Queued { get; private set; }
        float startX,startZ,endX,endZ;
        bool early,perfect,let,underPressure;
        public Round(bool pickle,int level,int seed,bool pairs=false,bool badminton=false,bool coop=false,bool dual=false)
        {
            Pairs=pairs && !coop; Coop=coop; Dual=dual;
            Score=new Match(pickle,badminton,Pairs); difficulty=level; rng=new Random(seed);
            if(Coop)Score.Server=1;
            Width=badminton?2.59f:pickle?3.05f:4.115f;
            Length=badminton?6.70f:pickle?6.705f:11.885f;
            Service=badminton?1.98f:pickle?2.13f:6.4f;
            Prepare();
        }
        void Prepare()
        {
            if(State==Phase.Break && Result!="SECOND SERVE" && Result!="LET")RoundNumber++;
            State=Phase.Ready; Age=0; Shot=InShots=0; Hitter=Score.Server;
            Striker=Score.Sender; Receiver=1-Hitter;
            for(int id=0;id<4;id++)
            {
                int side=id%2==0?1:-1;
                bool serving=id%2==Hitter;
                int right=serving ? Striker^(Score.Right?0:2) : Score.RightPlayer[id%2];
                homeLane[id]=side*((Pairs?id==right:Score.Right)?1:-1);
                PlayerX[id]=homeLane[id]*Width*(Pairs?.59f:.47f);
                float depth=serving?(id==Striker?(Score.Bad?.5f:1.045f):.68f):Score.Bad?.63f:.93f;
                PlayerZ[id]=-side*Length*depth;
            }
            X=PlayerX[Striker]; Z=PlayerZ[Striker]; Y=Score.Bad?1.05f:Score.Pickle?.7f:1.7f;
            attempted=Queued=underPressure=false; Notice="";
        }
        public void Next(){ if(State==Phase.Break)Prepare(); }
        public void Swing(int pad=1)
        {
            if (State==Phase.Ready) { missing=0; Launch(Score.Sender,false); return; }
            if (!Incoming || pad!=PlayerFor(Receiver) || early || Queued) return;
            attempted=true;
            if (!Score.Bad && Age<Duration*.73f && (difficulty==0 || Shot<=(Score.Pickle?2:1)))
            {
                Notice="LET IT BOUNCE"; return;
            }
            if(!Legal())return;
            if (!Window) { early=!Coop && difficulty>0; Notice=early?"EARLY":"WAIT"; return; }
            Queued=true; perfect=Math.Abs(Age-Duration)<.10f;
        }
        float Rand() => (float)rng.NextDouble();
        // Sample uniformly outside a band around the last target on this half.
        float Vary(float lo,float hi,float previous,float gap)
        {
            float a=Math.Max(lo,previous-gap), b=Math.Min(hi,previous+gap);
            if(a>=b)return lo+Rand()*(hi-lo);
            float v=lo+Rand()*(hi-lo-(b-a));
            return v<a?v:v+(b-a);
        }
        // Give both sides four strokes before random tennis misses become
        // possible. Pressure from a well-timed shot affects the following reply.
        static readonly float[] TennisMiss = {.30f,.22f,.14f,.08f};
        float TennisMissChance()
        {
            float ramp=Math.Min(1f,Math.Max(0,Shot-8)/6f);
            return ramp*(TennisMiss[difficulty]+(underPressure?.12f:0));
        }
        void Launch(int i,bool perfectReturn)
        {
            Striker=i; Hitter=i%2; i=Hitter; Shot++; Best=Math.Max(Best,Rally); State=Phase.Flight; Age=0;
            Notice=Queued?(perfectReturn?"PERFECT":"GOOD"):"";
            Queued=early=false;
            int dir=i==0?1:-1;
            startX=X; startZ=Z;
            Duration=(Coop?1.54f-.14f*difficulty:i==0?1.5f:1.76f-.16f*difficulty)*
                (Score.Pickle?.89f:Score.Bad?.79f:1f);
            bool serve=Shot==1;
            float roll=Rand();
            let=serve && !Score.Pickle && !Score.Bad && !Coop && roll>=.995f;
            float faultChance=Score.Pickle?.025f:Score.Bad?.015f:Score.Second?.005f:.02f;
            bool fault=serve && !Coop && roll<faultChance;
            bool wide=!serve && !Coop && i==1 && PlayerFor(Striker)==0 && roll<TennisMissChance();
            underPressure=perfectReturn && i==0;
            float lane=Pairs && Score.Bad?3.05f:Pairs && !Score.Pickle && !serve?5.485f:Width;
            float lateral=serve?(Score.Right?-dir:dir):0;
            if(wide) lateral=Rand()<.5f?-1:1;
            if(Pairs&&!serve&&!wide)
            {
                // Prefer feeding the human, while letting the partner cover the other lane.
                lateral=Rand()<(i==1?.64f:.5f)?1:-1;
            }
            float lo=wide?1.04f:serve?.19f:.28f, hi=wide?1.18f:serve?.72f:.77f;
            BounceX=lateral==0?Vary(-.78f,.78f,lastX[i],.19f)*lane
                :lateral*lane*Vary(lo,hi,lastX[i]*lateral,wide?.04f:.13f);
            float depth=serve&&!Score.Pickle&&!Score.Bad
                ? Vary(.28f,.52f,lastDepth[i],.065f)
                : Vary(serve?.40f:.27f,.88f,lastDepth[i],.14f);
            if(fault)depth=Score.Pickle||Score.Bad?Vary(.15f,.29f,lastDepth[i],.04f):Vary(.56f,.8f,lastDepth[i],.06f);
            lastDepth[i]=depth; lastX[i]=BounceX/lane;
            BounceZ=dir*Length*depth;
            // Keep the bounce and contact collinear; a short ball brings the receiver forward.
            float travel=Math.Min(.25f*Length,Length-Math.Abs(BounceZ));
            float slope=(BounceX-startX)/(BounceZ-startZ);
            if(Math.Abs(slope)>.001f && !wide)
                travel=Math.Min(travel,(lane-Math.Abs(BounceX))/Math.Abs(slope));
            endZ=BounceZ+dir*travel;
            endX=BounceX+slope*(endZ-BounceZ);
            if(Score.Bad)
            {
                float t=Duration/(Duration+.24f);
                endZ=startZ+(BounceZ-startZ)*ShuttleTravel(t);
                endX=startX+(BounceX-startX)*ShuttleTravel(t);
            }
            Receiver=1-i+(Pairs && homeLane[1-i]*endX<0?2:0);
            for(int k=0;k<(Pairs?4:2);k++)
            {
                fromX[k]=PlayerX[k]; fromZ[k]=PlayerZ[k];
                float side=k%2==0?-1:1;
                float home=homeLane[k];
                // Recover after the swing and stagger partners at opposite depths.
                goalX[k]=(Pairs?home*lane*.46f:0)+BounceX*.19f;
                float depthHome=Pairs?(k%2!=i?(Math.Abs(endZ)>.72f*Length?.41f:.84f):
                    k==Striker?.82f:.48f):Score.Bad?.65f:.84f;
                if(serve && Score.Pickle && i==k%2)depthHome=.96f;
                goalZ[k]=side*Length*depthHome;
            }
            goalX[Receiver]=endX; goalZ[Receiver]=endZ;
        }
        public bool Legal()
        {
            if (Score.Bad)
            {
                float depth=Math.Abs(BounceZ);
                return Math.Abs(BounceX)<=(Pairs?3.05f:Width) && depth<=Length &&
                    (Shot!=1 || (startX*BounceX<=0 && depth>=Service && (!Pairs || depth<=5.94f)));
            }
            if (Math.Abs(BounceX)>(Pairs && !Score.Pickle && Shot>1?5.485f:Width) || Math.Abs(BounceZ)>Length) return false;
            if (Shot!=1) return true;
            return startX*BounceX<=0 && (Score.Pickle?Math.Abs(BounceZ)>Service:Math.Abs(BounceZ)<=Service);
        }
        void Finish(string reason,int winner=-1,bool fault=false)
        {
            Reason=reason; PointWinner=winner;
            Result=Coop?"COOP":winner<0?"LET":fault?Score.Fault():Score.Award(winner);
            if(Result=="SECOND SERVE" || Result=="SIDE OUT" || Result=="SECOND SERVER" || Coop)PointWinner=-1;
            if(Result!="SECOND SERVE" && Result!="LET")missing=attempted?0:missing+1;
            State=Score.Winner<0?Phase.Break:Phase.Over;
            Notice="";
            Age=0;
        }
        static float ShuttleTravel(float t) => t*(1.52f-.52f*t);
        public void Step(float dt)
        {
            Age+=dt;
            if (State==Phase.Break && Age>=(Coop?1.05f:1.65f)) Prepare();
            if (State==Phase.Ready && !Hold && Age>=(RoundNumber==1?1.65f:.85f))Launch(Score.Sender,false);
            if (State!=Phase.Flight) return;
            float t=Age/Duration, u=t/.73f, v=(t-.73f)/.27f;
            for(int k=0;k<(Pairs?4:2);k++)
            {
                float delay=k==Striker?.16f:0;
                float f=Math.Min(1,Math.Max(0,(t-delay)/(.86f-delay)));
                f=f*f*(3-2*f);
                float x=fromX[k]+(goalX[k]-fromX[k])*f, z=fromZ[k]+(goalZ[k]-fromZ[k])*f;
                Speed[k]=(Math.Abs(x-PlayerX[k])+Math.Abs(z-PlayerZ[k]))/Math.Max(.001f,dt);
                PlayerX[k]=x;PlayerZ[k]=z;
            }
            if (Score.Bad)
            {
                float progress=Math.Min(1,Age/(Duration+.24f));
                float f=ShuttleTravel(progress);
                X=startX+(BounceX-startX)*f; Z=startZ+(BounceZ-startZ)*f;
                Y=((Shot==1?1.05f:1.7f)+14*progress)*(1-progress);
                if (t<1 || (!Legal() && progress<1))return;
            }
            else
            {
                if (u<1)
                {
                    X=startX+(BounceX-startX)*u; Z=startZ+(BounceZ-startZ)*u;
                    Y=(Shot==1 && Score.Pickle?.7f:1.7f)*(1-u)+(let?2.1f:7.8f)*u*(1-u);
                    return;
                }
                X=BounceX+(endX-BounceX)*v; Z=BounceZ+(endZ-BounceZ)*v;
                Y=Math.Max(0,1.7f*v*(1-(Age-Duration)/.24f));
            }
            if (!Legal())
            {
                Finish(Shot!=1?"出界":Score.Bad?"发球失误":Score.Pickle?"发球进厨房":
                    Score.Second?"双误":"一发失误",1-Hitter,Shot==1);
                return;
            }
            if (let) { Finish("擦网重发"); return; }
            InShots=Shot;
            if (Notice=="LET IT BOUNCE" || Notice=="WAIT")Notice="";
            if (t<1) return;
            if (!Incoming || Queued)
            {
                X=endX; Z=endZ; Y=1.7f;
                Launch(Receiver,Queued && perfect);
            }
            else if (Age>=Duration+.24f) Finish(early?"挥拍过早":Score.Bad?"羽球落地":"二次落地",Hitter);
        }
    }
}
