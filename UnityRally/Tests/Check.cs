using Rally;
using System;
class Check
{
    static void Verify(bool condition){if(!condition)throw new Exception("Check failed");}
    static void Main()
    {
        var m=new Match(false);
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
        Console.WriteLine("Scoring + 16 simulated matches passed");
    }
}
