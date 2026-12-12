using System;
using System.Collections.Generic;

namespace Rally
{
    [Serializable]
    public struct Kit
    {
        public int Animal, Sign, Expression, Pattern, Pose;
        public Kit(int animal, int sign, int face = 0, int pattern = 0, int pose = 0)
        {
            Animal = animal >= 0 && animal < 16 ? animal : 7;
            Sign = sign >= 0 && sign < 12 ? sign : 10;
            Expression = face >= 0 && face < 9 ? face : 0;
            Pose = pose >= 0 && pose < 8 ? pose : 0;
            Pattern = pattern >= 0 && pattern < 8 ? pattern : 0;
        }
    }

    // Public fields are serialized by Unity's JsonUtility. The aggregate counters
    // live beyond the rolling list. A restart/abandon never creates a win or loss.
    [Serializable]
    public sealed class PlayerRecord
    {
        [Serializable]
        public sealed class Entry
        {
            public bool Pickle, Bad, Doubles, Coop, WithFriend;
            public int Level, A, B, Rounds, XP, Returns, Qualified, Stars;
            public int EarnedStars()
            {
                if(!Coop)return 0;
                int earned=0;
                foreach(int goal in StarGoals)if(B>=goal)earned++;
                return earned==3 && Rounds>0 && Qualified==Rounds ? 4 : earned;
            }
            public long UtcTicks;
            public bool Practice => !Coop && Rounds > 0;
            public bool WithPlayer(int id) => id==0 || (id==1 ? !Coop :
                Coop ? id==2 : (id==2 || id==3) && (Doubles || Practice));
            public string Score => Coop ? $"{B} 分 · +{XP} XP" : Practice ? $"最佳 {A} 拍" : $"{A} – {B} " + (Pickle ? "分" : Bad ? "局" : "盘");
            public string Result => Coop ? "合作" : Practice ? "练习" : A > B ? "胜" : "负";
            public string Date => new DateTime(UtcTicks, DateTimeKind.Utc).ToLocalTime().ToString("MM/dd HH:mm");
        }

        public const int Limit = 50;
        public static readonly int[] StarGoals={50,150,300};
        public int[] Played = new int[3], Wins = new int[3];
        public int Streak, Longest, Drills, Best, XP, Points, Combo, Returns;
        public int Sessions, HighScore;
        public int GamesPlayed => Total + Sessions;
        public int Rank => XP/100+1;
        public string Medal => Combo>=50?"金牌":Combo>=25?"银牌":Combo>=10?"铜牌":"10 拍解锁铜牌";
        public List<Entry> Recent = new List<Entry>();
        public int Total => Played[0]+Played[1]+Played[2];
        public int Victories => Wins[0]+Wins[1]+Wins[2];
        public string Rate => Total == 0 ? "—" : ((100L*Victories + Total/2)/Total) + "%";
        [NonSerialized] Match last;

        public bool Valid()
        {
            // Keep old two-sport saves and their practice history.
            if (Played?.Length==2 && Wins?.Length==2)
            {
                Array.Resize(ref Played,3); Array.Resize(ref Wins,3);
            }
            if (Recent == null || Recent.Count > Limit || Played?.Length != 3 || Wins?.Length != 3)
                return false;
            for (int i=0;i<3;i++) if (Wins[i]<0 || Played[i]<Wins[i]) return false;
            bool valid=Recent.TrueForAll(e => e != null && e.Level>=0 && e.Level<4 &&
                e.UtcTicks>=0 && e.UtcTicks<=DateTime.MaxValue.Ticks && e.A>=0 && e.B>=0 &&
                e.Rounds>=0 && (e.Practice || e.A!=e.B));
            if(!valid)return false;
            // Older saves only contain the last 50 cooperative/practice rows.
            Sessions=Math.Max(Sessions,Recent.FindAll(e=>e.Coop || e.Practice).Count);
            foreach(var row in Recent)if(row.Coop)HighScore=Math.Max(HighScore,row.B);
            return true;
        }

        void Add(Entry row)
        {
            Recent.Insert(0,row);
            if (Recent.Count>Limit) Recent.RemoveAt(Limit);
        }

        public bool Finish(Match match,int level,bool withFriend=false)
        {
            if (match.Winner<0 || last==match) return false;
            last=match;
            int sport=match.Bad?2:match.Pickle?1:0;
            int[] score=match.Pickle?match.Points:match.Bad?match.Games:match.Sets;
            Add(new Entry { Pickle=match.Pickle, Bad=match.Bad, Doubles=match.Doubles,
                WithFriend=withFriend, Level=level, A=score[0], B=score[1], UtcTicks=DateTime.UtcNow.Ticks });
            Played[sport]++;
            if(match.Winner==0)
            {
                Wins[sport]++;
                Longest=Math.Max(Longest,++Streak);
            }
            else Streak=0;
            return true;
        }

        // Called once per returned ball, never for the auto-feed.
        public bool Credit(Entry row,int chain)
        {
            if(chain<=0 || !row.Coop)return false;
            if(row.Returns==0){Add(row);Sessions++;}
            if(chain==1)row.Rounds++;
            if(chain==10)row.Qualified++;
            bool bonus=chain%10==0;
            int value=10+2*((chain-1)/10)+(bonus?50:0), xp=bonus?11:1;
            row.UtcTicks=DateTime.UtcNow.Ticks;
            row.Returns++; row.B+=value; row.XP+=xp; row.A=Math.Max(row.A,chain);
            HighScore=Math.Max(HighScore,row.B);
            Returns++; Points+=value; XP+=xp; Combo=Math.Max(Combo,chain);
            return bonus;
        }
    }
}
