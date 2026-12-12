using Rally;
using System;
class Check
{
    static void Verify(bool condition,[System.Runtime.CompilerServices.CallerLineNumber] int line=0){if(!condition)throw new Exception("Check failed on line "+line);}
    static void Main()
    {
        var poster=CourtLook.Poster;
        Verify(!poster.baseline && poster.exposure==0 && poster.ink>0 && poster.print>0);
        Verify(Math.Abs(Math.Sin(CourtLook.Pitch*Math.PI/180)-.64)<.0001);
        foreach(bool small in new[]{false,true})
        foreach(float aspect in new[]{1.3f,4f/3,16f/9,2.2f}){
            double half=CourtLook.HalfHeight(small,aspect);
            double a=-CourtLook.Yaw*Math.PI/180;
            double w=small?5.8:8.7,d=small?10.3:15.5;
            Verify(half*aspect>w*Math.Cos(a)+d*Math.Sin(a)+.3);
            Verify(half>(w*Math.Sin(a)+d*Math.Cos(a))*.64+1.4);
        }
        Console.WriteLine("Passed poster projection and safe court bounds");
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
        var fallback=new Kit(-1,12,9,8);
        Verify(fallback.Animal==7 && fallback.Sign==10 && fallback.Expression==0 && fallback.Pattern==0);
        var record=new PlayerRecord();
        var stars=new PlayerRecord.Entry{Coop=true,Rounds=2,Qualified=1};
        int[] scores={0,49,50,149,150,299,300,1302};
        int[] expected={0,0,1,1,2,2,3,3};
        for(int i=0;i<scores.Length;i++){
            stars.B=scores[i];Verify(stars.EarnedStars()==expected[i]);
        }
        var practice=new PlayerRecord();
        foreach(int[] chains in new[]{new[]{10,10},new[]{9,20},new[]{20,9},new[]{10,0,10}}){
            var entry=new PlayerRecord.Entry{Coop=true};
            foreach(int n in chains){
                if(n==0)entry.Rounds++;
                for(int i=1;i<=n;i++)practice.Credit(entry,i);
            }
            Verify(entry.EarnedStars()==(Array.TrueForAll(chains,n=>n>=10)?4:3));
        }
        for(int i=-2;i<=2;i++){
            float turn=(float)(Math.PI*2*i);
            Verify(Turntable.DragAngle(turn+.12f,false)==0);
            Verify(Turntable.DragAngle(turn-.29f,true)==0);
            Verify(Turntable.DragAngle(turn+.29f,false)>0);
            Verify(Math.Abs(Turntable.DragAngle(turn-1.5f,true)+1.5f)<.0001f);
        }
        Verify(record.Valid() && record.Rate=="—" && !record.Finish(new Match(false),0));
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
            Verify(record.Finish(r.Score,k/4,k%2==1));
            Verify(!record.Finish(r.Score,k/4));
            var row=record.Recent[0];
            Verify(row.WithFriend==(k%2==1));
            Verify(row.Pickle==r.Score.Pickle && row.Level==k/4 && !row.Practice);
            Verify(row.Result==(r.Score.Winner==0?"胜":"负"));
            Verify(row.A==(row.Pickle?r.Score.Points:r.Score.Sets)[0]);

        }
        Verify(record.Valid() && record.Total==16 && record.Victories==8 && record.Rate=="50%");
        Verify(record.Wins[0]==4 && record.Wins[1]==4 && record.Longest==2 && record.Streak==0);
        // Every half should see deep and short balls without consecutive identical targets.
        for(int k=0;k<12;k++)
        {
            var r=new Round(k%3==1,k/3,k+42,true,k%3==2);
            float[] x={99,99},z={99,99};
            int receivers=0, hits=0, cover=0;
            bool deep=false,shortBall=false;
            for(int tick=0;tick<500000 && r.Score.Winner<0;tick++)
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
            Verify(r.Score.Winner==0 && record.Finish(r.Score,k/3) && record.Recent[0].Doubles);
            Verify(!record.Recent[0].WithFriend && !record.Finish(r.Score,k/3));
            Verify(hits>80 && deep && shortBall && receivers==15 && cover==15 && r.Best>=8);
        }
        Verify(record.Total==28 && record.Victories==20 && record.Recent.Count==28);
        m=new Match(true,false,true);
        Verify(m.Sender==0 && m.ServiceNumber==2);
        m.Award(1);Verify(m.Sender==1 && m.ServiceNumber==1);
        m.Award(1);Verify(m.Sender==1 && !m.Right);
        m.Award(0);Verify(m.Sender==3 && m.Right && m.ServiceNumber==2);
        m.Award(0);Verify(m.Sender==0 && m.Points[0]==0);
        m=new Match(false,true,true);
        m.Award(0);Verify(!m.Right && m.Sender==0);
        m.Award(1);Verify(!m.Right && m.Sender==3);
        m.Points[0]=m.Points[1]=29;
        m.Award(0);Verify(m.Games[0]==1 && m.LastSet=="30 – 29");
        for(int j=0;j<21;j++)m.Award(0);
        Verify(m.Winner==0);
        m=new Match(false,false,true);
        for(int j=0;j<16;j++){
            Verify(m.Sender==j/4);m.Award(0);
        }
        var old=new PlayerRecord{Played=new[]{3,1},Wins=new[]{1,1}};
        Verify(old.Valid() && old.Total==4 && old.Wins[2]==0);
        for(int j=0;j<3;j++){
            var r=new Round(j==1,0,32,false,j==2,true,true);
            for(int tick=0;tick<500;tick++)r.Step(.04f);
            Verify(r.Hold && r.Rally==0 && r.RoundNumber==3);
            r.Swing();
            var row=new PlayerRecord.Entry{Coop=true,Bad=j==2,Pickle=j==1,WithFriend=j==1};
            for(int k=1;k<=52;k++){
                for(int tick=0;tick<200 && !r.Window;tick++)r.Step(.02f);
                Verify(r.Window && !r.Hold && r.Legal());
                int hitter=r.Receiver,pad=r.PlayerFor(hitter);
                r.Swing(3-pad);Verify(!r.Queued);
                r.Swing(pad);
                for(int tick=0;tick<50 && r.Queued;tick++)r.Step(.02f);
                Verify(r.Rally==k && r.Score.Winner<0);
                Verify(r.RatedHit && r.Notice=="GOOD" && r.Striker==hitter);
                Verify(record.Credit(row,r.Rally)==(k%10==0));
                if(k==10)Verify(row.B==150 && row.XP==20);
            }
            Verify(record.Recent[0].WithFriend==(j==1));
            Verify(row.A==52 && row.B==990 && row.XP==102 && row.Rounds==1);
        }
        Verify(record.Medal=="金牌" && record.Total==28 && record.Rank==4 && record.Returns==156);
        Verify(record.GamesPlayed==31 && record.HighScore==990);
        Verify(record.Recent[0].WithPlayer(2) && !record.Recent[0].WithPlayer(1));
        Verify(record.Recent[3].WithPlayer(3) && !record.Recent[15].WithPlayer(2));
        for(int n=0;n<55;n++)record.Credit(new PlayerRecord.Entry{Coop=true},1);
        Verify(record.Valid() && record.Recent.Count==PlayerRecord.Limit && record.Combo==52);
        Verify(record.GamesPlayed==86 && record.HighScore==990);
        Verify(new Kit(7,10,0,0,9).Pose==0);
        string models="Assets/Resources/Club/Turntable.bytes";
        if(!System.IO.File.Exists(models))models="UnityRally/"+models;
        var viewer=new Turntable(System.IO.File.ReadAllBytes(models));
        byte[] image=new byte[160*160*4];
        for(int i=0;i<16;i++){
            var hashes=new System.Collections.Generic.HashSet<int>();
            for(int pose=0;pose<8;pose++){
                var kit=new Kit(i,10,4,0,pose);
                viewer.Render(kit,0,160,image);
                int hash=0;
                foreach(byte channel in image)hash=unchecked(hash*31+channel);
                Verify(hashes.Add(hash));
                Verify(image[4*(160*51+80)+3]==255);
                viewer.Render(kit,(float)(Math.PI*(1+pose)/4),160,image);
                Verify(Array.Exists(image,x=>x!=0));
            }
        }
        Console.WriteLine("Passed rotation and eight poses for all 16 animals");

        Console.WriteLine("Passed scoring, profiles, 16 singles and 12 doubles matches, dual-player rallies, rewards and idle holds");
    }
}
