// ApexMovement, 2026-12-27: full-session reviews, personal profiles and optional statistics.
// ApexMovement v2.6.0. Aggregate movement history, independent of report retention.
namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Runtime.Serialization;
    using System.Runtime.Serialization.Json;
    using System.Collections.Generic;

    public sealed class Performance
    {
        private static readonly string[] Compass={"W","WD","D","SD","S","SA","A","WA"};
        private static readonly string[] Problems={"blocked","null","angle90","angleHigh"};
        private static readonly string FileName=Path.Combine(Constants.DataPath,"ApexMovement.profile.json");
        // Bump only when the input model changes historical profile metrics.
        // v2 projects continuous wheel W across physical tick gaps.
        // v3 counts continuous cancellation intervals and ignores single-tick turns.
        private const int ScoringVersion=3;
        public int version=ScoringVersion;
        public long actions, upper, lower, cw, ccw, turns, passed, late, right, steep, opposite, perfect;
        public long[] start=new long[8], end=new long[8], problems=new long[4];
        // Clockwise slots 0..7, counterclockwise 8..15. For each origin, the
        // denominator includes missed turns. A reversal never supplies a step.
        public long[] total=new long[16], one=new long[16], two=new long[16],
            three=new long[16], four=new long[16];

        internal static bool IsComplete(Attempt a)
        {
            if(!a.matched || a.path==null || a.path.Count==0)return false;
            var seen=new HashSet<char>(a.origin);
            bool forward=false;
            foreach(var e in a.events)
            {
                if(e.t<0 || e.t>=400)continue;
                if(e.action=="down" && e.key.Length==1)seen.Add(e.key[0]);
                if(e.key=="↑" && e.valid)forward=true;
            }
            return forward && seen.IsSupersetOf("ASD");
        }

        internal void Add(Session session)
        {
            foreach(var a in session.slices.SelectMany(s=>s.attempts))
            {
                if(!a.complete)continue;
                int first=Array.IndexOf(Compass,a.origin), last=Array.IndexOf(Compass,a.finish);
                if(first<0 || last<0)continue;
                actions++;start[first]++;end[last]++;
                bool clean=true;
                for(int j=0;j<Problems.Length;j++)
                    if(Problems[j]=="null" && a.cancellations!=null ? a.cancellations.Count>0 : a.events.Any(e=>e.issue==Problems[j])){problems[j]++;clean=false;}

                double prior=a.path[0].angle,balance=0;
                var edges=new List<Stroke>();
                var slots=new List<int>();
                foreach(var point in a.path.Skip(1))
                {
                    double lo=Math.Min(prior,point.angle),hi=Math.Max(prior,point.angle);
                    while(lo<hi)
                    {
                        double stop=Math.Min(hi,90+180*Math.Floor((lo+90)/180));
                        if(stop<=lo)break;
                        balance+=Math.Sign(Math.Cos((lo+stop)*Math.PI/360))*(stop-lo);
                        lo=stop;
                    }
                    prior=point.angle;
                    var e=a.events[point.index];
                    if(e.degrees<=0)continue;
                    int from=Array.IndexOf(Compass,e.fromDir),to="↑↗→↘↓↙←↖".IndexOf(e.dir);
                    if(from<0 || to<0)continue;
                    int diff=(to-from+8)%8;
                    edges.Add(e);
                    slots.Add(diff==4?-1:from+(diff>4?8:0));
                    turns++;
                    if(e.degrees==45 && e.t<=200)passed++;
                    else
                    {
                        clean=false;
                        if(e.degrees==45)late++;
                        else if(e.degrees==90)right++;
                        else if(e.degrees==135)steep++;
                        else opposite++;
                    }
                }
                if(clean && edges.Count>0)perfect++;
                if(balance>1e-6)upper++;else if(balance< -1e-6)lower++;
                if(prior>a.path[0].angle)cw++;else if(prior<a.path[0].angle)ccw++;
                for(int i=0;i<edges.Count;i++)
                {
                    int key=slots[i];
                    if(key<0)continue;
                    total[key]++;
                    for(int j=i;j<edges.Count && j<i+4;j++)
                    {
                        var e=edges[j];
                        if(e.degrees!=45 || e.t>200 || slots[j]<0 || slots[j]/8!=key/8)break;
                        if(j==i){one[key]++;continue;}
                        if(a.events.Any(x=>x.t>=edges[i].t && x.t<=e.t && (x.issue=="blocked" || x.issue=="null")) ||
                            a.cancellations?.Any(c=>c.start<=e.t && c.end>edges[i].t)==true)break;
                        if(j==i+1)two[key]++;
                        if(j==i+2)three[key]++;
                        if(j==i+3)four[key]++;
                    }
                }
            }
        }

        private static Performance Read()
        {
            using(var stream=File.OpenRead(FileName))
            {
                if(stream.Length>65536)return null;
                return (Performance)new DataContractJsonSerializer(typeof(Performance)).ReadObject(stream);
            }
        }

        private static void Store(Performance profile)
        {
            var tmp=FileName+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using(var stream=File.Create(tmp))new DataContractJsonSerializer(typeof(Performance)).WriteObject(stream,profile);
                if(File.Exists(FileName))File.Replace(tmp,FileName,null);
                else File.Move(tmp,FileName);
            }
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }

        internal static void ResetIfOutdated()
        {
            if(!File.Exists(FileName))return;
            try
            {
                var p=Read();
                if(p==null || p.version<1 || p.version>=ScoringVersion)return;
                // Load ignores older grades even if writing is temporarily blocked.
                if(File.Exists(Path.ChangeExtension(FileName,"html")))Report.ProfilePage();
                Store(new Performance());
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is SerializationException){}
        }

        internal static Performance Load()
        {
            try
            {
                var p=Read();
                if(p!=null && p.version==ScoringVersion && p.start?.Length==8 && p.end?.Length==8 &&
                    p.problems?.Length==4 && new[]{p.total,p.one,p.two,p.three,p.four}.All(x=>x?.Length==16))
                    return p;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is SerializationException) {}
            return new Performance();
        }

        internal static bool Complete(Session session)
        {
            if(!session.finished || session.archived || session.performance==null || session.performance.actions==0)return true;
            try
            {
                var profile=Load();
                profile.Add(session);
                Store(profile);
                session.archived=true;
                return true;
            }
            catch(Exception e) when(e is IOException || e is UnauthorizedAccessException || e is SerializationException){return false;}
        }
    }
}
