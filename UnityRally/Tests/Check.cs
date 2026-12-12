using Rally;
using System;
class Check
{
    static void Verify(bool condition){if(!condition)throw new Exception("Check failed");}
    static void Main()
    {
        var m=new Match(false);
        for(int n=0;n<3;n++)m.Award(1);
        Verify(m.Situation=="破发点");
        for(int n=0;n<3;n++)m.Award(0);
        Verify(m.Situation=="平分");
        m.Games[0]=5;m.Award(0);Verify(m.Situation=="盘点");
        m.Sets[0]=1;Verify(m.Situation=="赛点");
        m.Award(0);Verify(m.LastSet=="6 – 0" && m.Situation=="全场结束");
        m=new Match(false);
        m.Fault();Verify(m.Second);m.Fault();Verify(m.Display(1)=="15");
        for(int i=0;i<3;i++)m.Award(0);
        m.Award(1);m.Award(1);m.Award(0);Verify(m.Display(0)=="AD");
        m=new Match(false);
        for(int i=0;i<48;i++)m.Award(i/4%2);
        Verify(m.Tie);
        foreach(int s in new[]{0,1,1,0,0,1,1}){Verify(m.Server==s);m.Award(0);}
        Verify(m.Sets[0]==1 && m.Server==1);
        m=new Match(true);m.Award(1);Verify(m.Server==1 && m.Points[1]==0);
        m.Points[0]=m.Points[1]=10;m.Award(1);Verify(m.Winner<0);m.Award(1);Verify(m.Winner==1);
        for(int k=0;k<16;k++)
        {
            var r=new Round(k%2==1,k/4,k);
            for(int tick=0;tick<500000 && r.Score.Winner<0;tick++)
            {
                if(r.State==Round.Phase.Ready || (k%4<2 && r.Window && r.Age>=r.Duration-.05f))r.Swing();
                r.Step(.016f);
                Verify(!float.IsNaN(r.X) && !float.IsInfinity(r.X));
            }
            Verify(r.Score.Winner==(k%4<2?0:1));
        }
        // Every half should see deep and short balls without consecutive identical targets.
        for(int k=0;k<8;k++)
        {
            var r=new Round(k%2==1,k/2,k+42,true);
            float[] x={99,99},z={99,99};
            int receivers=0, hits=0, cover=0;
            bool deep=false,shortBall=false;
            for(int tick=0;tick<50000;tick++)
            {
                int previousShot=r.Shot;
                if(r.State==Round.Phase.Flight && r.Age>.35f*r.Duration && r.Age<.7f*r.Duration)
                    for(int j=0;j<4;j++)if(j!=r.Receiver && r.Speed[j]>.5f)cover|=1<<j;
                if(r.State==Round.Phase.Ready || (r.Window && r.Age>=r.Duration-.04f))r.Swing();
                r.Step(.025f);
                if(r.State!=Round.Phase.Flight || r.Shot==previousShot)continue;
                int i=r.Hitter;
                Verify(r.Receiver%2!=i && r.Striker%2==i);
                Verify(Math.Abs(x[i]-r.BounceX)>.001f && Math.Abs(z[i]-r.BounceZ)>.001f);
                x[i]=r.BounceX;z[i]=r.BounceZ;
                if(r.Shot==1 || !r.Legal())continue;
                receivers|=1<<r.Receiver;
                deep|=Math.Abs(r.BounceZ)>.80f*r.Length;
                shortBall|=Math.Abs(r.BounceZ)<.40f*r.Length;
                hits++;
            }
            Verify(hits>100 && deep && shortBall && receivers==15 && cover==15 && r.Best>1);
        }
        Console.WriteLine("Scoring, 16 singles matches and 8 doubles drills passed");
    }
}
