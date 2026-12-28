// ApexMovement, 2026-12-28: preserve steady Bhop and Slidehop steps in mixed chains.
// ApexMovement, 2026-12-27: full-session reviews, personal profiles and optional statistics.
namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    public sealed class Stroke
    {
        public int t, n;
        public string key, action, state = "context", note = "", dir = "", issue = "";
        public bool valid, reveal, counter;
        internal bool isolated;
        public int degrees;
        public string physical; public bool toggled;
        public string combo, fromDir;
    }
    // Inclusive event indices. Only real physical ticks count toward a run.
    public sealed class WheelRun
    {
        public int first, last, count;
    }
    public sealed class Cancellation
    {
        public int start, end, index;
        public string pair;
    }
    public sealed class DirectionPoint
    {
        public int index;
        public double angle, strength;
    }
    public sealed class Maneuver
    {
        public long at;
        public string name, detail;
        public bool excludedTap;
    }
    public sealed class Attempt
    {
        public long at;
        public int last, end, hits, stacks;
        public bool combatTracked, holstered;
        public string combat;
        public int firingMs;
        public bool fired, secondaryFire, complete;
        internal long secondaryAt=long.MaxValue;
        public Maneuver move;
        public string kind, setup, swap, origin, finish, route, spin, priorOutput;
        public int link;
        public string endedBy, priorKey;
        public long priorGap;
        public List<int> forwardRuns;
        public List<WheelRun> wheels;
        public List<Cancellation> cancellations;
        public List<DirectionPoint> path;
        public int turn, pulse;
        public bool matched, wheelBridge, hop;
        public List<Stroke> events = new List<Stroke>();
    }
    public sealed class Slice
    {
        public int id;
        public long duration;
        public List<Maneuver> moves=new List<Maneuver>();
        public List<Attempt> attempts = new List<Attempt>();
        public int Count { get { return attempts.Count(a => a.matched); } }
    }
    public sealed class Session
    {
        public string started;
        public long duration;
        public bool gameSeen, finished, profileOnly;
        public string detectedGame;
        public long activeMs;
        public int movementInputs, jumpInputs;
        public string[] primaryKeys;
        public bool hasCombat;
        public bool hasTapStats, showFire;
        public Performance history, performance;
        internal bool archived;
        public int tapAttempts, tapConflicts, tapExcluded, tapReviews, tapSamples;
        public int tapReleaseMs=TapProfile.DefaultMs;
        internal readonly int[] releaseBins=new int[TapProfile.BurstMs+1];
        internal bool learned;
        public int[] sgCounts;
        public int sgFps;
        public string sgJump,sgCrouch;
        public int lurchCount, firingLurchCount;
        // Null primary means disabled. Null secondary with a primary count means unbound.
        public int? primaryFirePresses, secondaryFirePresses;
        public List<Slice> slices = new List<Slice>();
    }

    // All calls run on the WinForms thread. Keep only a small lead-in and at most
    // one pending jump, then retain just qualifying movement sequences.
    public sealed class Analyzer
    {
        public const int Period = 300000;
        private const int Lead = 260, Trail = 740, JumpSpan = 180;
        private readonly Dictionary<string,long> held = new Dictionary<string,long>();
        private readonly List<Tuple<long,Stroke>> lead = new List<Tuple<long,Stroke>>();
        private readonly List<Slice> group = new List<Slice>();
        private Attempt pending;
        private bool secondaryHeld;
        // Physical fire edges are reported before the two bindings are merged.
        internal void Secondary(long ms, bool down)
        {
            Tick(ms);
            secondaryHeld=down;
            if(down && pending!=null)pending.secondaryAt=Math.Min(now,pending.secondaryAt);
        }
        public const int ChainMs=800;
        private long? previousChainJump;
        private string previousOutput;
        private long now;
        private string lastJumpKey;
        private long? lastJump, lastDuckRelease, weaponTime;
        private string weapon;
        private readonly Dictionary<string,string> sources=new Dictionary<string,string>();
        private int completed;
        // These are input proxies for slide entry, not measured movement.
        private const int MinHopGap=250, MinSoloHold=100;
        private long? groundCrouch, lastMotionKey;
        private bool Duck {get{return held.ContainsKey("Ctrl")||held.ContainsKey("C");}}
        private bool Moving {get{return held.ContainsKey("W")!=held.ContainsKey("S")||held.ContainsKey("A")!=held.ContainsKey("D");}}
        private void FinishGround()
        {
            if(!groundCrouch.HasValue)return;
            long at=groundCrouch.Value;groundCrouch=null;
            if(now-at<MinSoloHold)return;
            GetSlice((int)(at/Period)).moves.Add(new Maneuver{at=at,name=Ui.T("Slide","滑铲"),detail=Ui.T("Crouched while moving for at least ","移动后按蹲，持续至少 ")+(now-at)+" ms"});
        }

        private void LaunchMove(Attempt a)
        {
            if(groundCrouch.HasValue){
                long age=a.at-groundCrouch.Value;
                groundCrouch=null;
                a.move=new Maneuver{at=a.at,name="Slidejump",detail=Ui.T("Jumped after ","蹲后 ")+age+Ui.T(" ms of crouching"," ms 起跳")};
            }else if(a.priorGap>=MinHopGap && a.priorGap<=ChainMs){
                a.move=new Maneuver{at=a.at,name=Duck?"Slidehop":"Bhop",detail=Ui.T("Jump interval ","相邻起跳 ")+a.priorGap+" ms · "+(Duck?Ui.T("jumped while crouched","按蹲再跳"):Ui.T("jumped without crouching","未按蹲再跳"))};
            }
        }
        private void LandingMove(Attempt a)
        {
            // A held crouch before an estimated landing is not a slide entry in mid-air.
            if(a.move!=null || a.end<Trail || a.endedBy=="↓" || a.endedBy=="Space")return;
            bool duck=false, moving=false;
            int after=-1;
            foreach(var e in a.events){
                if(e.t>Trail)break;
                if(e.key=="Ctrl" || e.key=="C"){
                    duck=e.action!="up";
                    if(duck && e.action=="down" && e.t>=0)after=e.t;
                }
                if("WASD".Contains(e.key)&&e.action!="up")moving=true;
            }
            if(duck&&moving&&after>=0)a.move=new Maneuver{at=a.at,name="Jumpslide",detail=Ui.T("Crouched after ","跳后 ")+after+Ui.T(" ms and held · Estimated landing at +740 ms on level ground"," ms 按蹲并保持 · 平地落地按 +740 ms 估算")};
        }
        public readonly Session Data = new Session { hasCombat=true, hasTapStats=true, started = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") };
        public int Completed { get { return completed; } }
        public int Total { get { return Data.slices.Sum(s => s.Count) + group.Sum(s => s.Count); } }

        public void Tick(long ms)
        {
            now = Math.Max(now,ms);
            if (pending != null && now > pending.at + pending.last + Trail) Seal(pending.at + pending.last + Trail,"timeout");
            if(groundCrouch.HasValue && now-groundCrouch.Value>Trail)FinishGround();
            // Let late events finish before checkpointing. Internal pages never affect retention.
            while (now >= (completed + 1L) * Period + JumpSpan + Trail + 1) Commit(1, (completed + 1L) * Period);
        }

        public void ResetFocus(long ms)
        {
            Tick(ms);
            Seal(now,"stop");
            FinishGround();
            lastMotionKey=groundCrouch=null;
            lastJump=lastDuckRelease=weaponTime=previousChainJump=null;
            previousOutput=null;
            lastJumpKey=null;
            held.Clear(); sources.Clear(); secondaryHeld=false;
            lead.Clear();
        }

        public void Finish(long ms)
        {
            ResetFocus(ms);
            var remaining = Math.Max((int)((now + Period - 1) / Period),group.Select(s=>s.id+1).DefaultIfEmpty(0).Max()) - completed;
            while (remaining > 0)
            {
                int size = Math.Min(remaining,4);
                Commit(size,now);
                remaining -= size;
            }
            Data.duration = now;
            Data.finished = true;
        }

        private Slice GetSlice(int id)
        {
            var s = group.FirstOrDefault(x => x.id == id);
            if (s == null) { s = new Slice { id = id }; group.Add(s); }
            return s;
        }

        private void Commit(int size, long until)
        {
            var candidates = Enumerable.Range(completed, size).Select(GetSlice).ToList();
            foreach (var s in candidates) s.duration = Math.Min(Period,until - (long)s.id*Period);
            Data.slices.AddRange(candidates);
            foreach (var s in candidates) group.Remove(s);
            completed += size;
            Data.duration = Math.Min(until, (long)completed*Period);
        }

        private string Setup()
        {
            var lines=new List<string>();
            if(held.ContainsKey("Ctrl") || held.ContainsKey("C"))
            {
                long age=now-held.Where(x=>x.Key=="Ctrl" || x.Key=="C").Min(x=>x.Value);
                lines.Add(Ui.T("Crouch held before jump for ","起跳前已按蹲 ")+age+" ms");
            }
            else if(lastDuckRelease.HasValue && now-lastDuckRelease.Value<=120)
                lines.Add(Ui.T("Before jump by ","跳前 ")+(now-lastDuckRelease.Value)+Ui.T(" ms, crouch released. Jump height may drop while standing up"," ms 松蹲，若仍在起身动画中，滑跳可能损失高度"));
            if(weaponTime.HasValue && now-weaponTime.Value<=3000)
                lines.Add(Ui.T("Before jump by ","跳前 ")+(now-weaponTime.Value)+Ui.T(" ms, requested "," ms 输入")+(weapon=="3"?Ui.T("holster","收枪"):Ui.T("weapon switch","切枪"))+Ui.T(". Completion unknown","，无法确认动作是否完成"));
            return string.Join("。",lines);
        }

        public void Input(long ms, string key, string action, int delta=0,string physical=null,bool toggled=false)
        {
            Tick(ms);
            if (action=="down" && held.ContainsKey(key) || action=="up" && !held.ContainsKey(key)) return;
            lead.RemoveAll(v => v.Item1 < now-Lead);
            bool jump = key=="↓" || key=="Space" && action=="down";
            if ((action=="down" || action=="wheel") && key!="Fire" && key!="ADS") Data.movementInputs++;
            if (jump)
            {
                Data.jumpInputs++;
                if (pending != null && key=="↓" && pending.events.Any(e => e.key=="↓" && e.t>=0)
                    && now-pending.at-pending.last <= TapProfile.BurstMs && now-pending.at <= JumpSpan
                    && !pending.events.Any(e => e.t>=0 && e.key=="↑"))
                    pending.last=(int)(now-pending.at);
                else
                {
                    Seal(now,key);
                    // Snapshot every jump group before filtering. A later jump cannot
                    // change this classification, even when it ends this attempt.
                    long gap=lastJump.HasValue ? now-lastJump.Value : -1;
                    pending = new Attempt {
                        at=now, secondaryAt=secondaryHeld?now:long.MaxValue, combatTracked=true, holstered=weapon=="3", setup=Setup(), priorGap=gap, priorKey=lastJumpKey
                    };
                    LaunchMove(pending);
                    lastJump=now; lastJumpKey=key;
                    // Include holds that began before the lead-in, including ones
                    // released in the lead-in. Never carry over the previous jump.
                    var initial = new HashSet<string>(held.Keys.Where(k=>k!="Space"));
                    foreach (var pair in lead.AsEnumerable().Reverse())
                    {
                        if (pair.Item2.action=="down") initial.Remove(pair.Item2.key);
                        if (pair.Item2.action=="up") initial.Add(pair.Item2.key);
                    }
                    foreach(var k in initial.OrderBy(k=>k))
                        pending.events.Add(new Stroke {key=k, t=-Lead, action="held", physical=lead.Where(v=>v.Item2.key==k).Select(v=>v.Item2.physical).FirstOrDefault() ?? (sources.ContainsKey(k)?sources[k]:null)});
                    foreach(var pair in lead)
                        pending.events.Add(new Stroke { t=(int)(pair.Item1-now),key=pair.Item2.key,action=pair.Item2.action,physical=pair.Item2.physical,toggled=pair.Item2.toggled });
                }
            }
            if(key=="Ctrl"||key=="C"){
                if(action=="down"&&!Duck&&(!lastJump.HasValue||now-lastJump.Value>Trail)
                    && (Moving || lastMotionKey.HasValue && now-lastMotionKey.Value<=Lead))groundCrouch=now;
                if(action=="up"){lastDuckRelease=now;FinishGround();}
            }
            if(key.Length==1&&"WASD".Contains(key))lastMotionKey=now;
            if(action=="down" && (key=="1" || key=="2" || key=="3")) {weaponTime=now;weapon=key;}
            if(action=="down" && key=="Fire"){weaponTime=null;weapon=null;}
            if(action=="down"){held[key]=now;sources[key]=physical;}
            if(action=="up")sources.Remove(key);
            if(action=="up") held.Remove(key);
            var stroke = new Stroke {key=key, action=action, n=delta,physical=physical,toggled=toggled};
            if (pending!=null) {stroke.t=(int)(now-pending.at); pending.events.Add(stroke);}
            if(action!="wheel" && key!="Space") lead.Add(Tuple.Create(now,stroke));
        }

        private void Seal(long until,string endedBy)
        {
            var a=pending;
            pending=null;
            if(a==null) return;
            a.end=(int)(until-a.at);
            a.endedBy=endedBy;
            // Same-timestamp preparation is already in the next jump's lead-in.
            if((endedBy=="↓" || endedBy=="Space") && a.end>0)
                a.events.RemoveAll(e=>e.t>=a.end);
            LandingMove(a);
            // Always advance the physical jump history, even for jumps filtered
            // out of the timeline. Chain membership is tracked separately.
            string output;
            bool keep=Grade(a,Data,previousOutput,out output);
            previousOutput=output;
            if(!keep && a.move!=null)GetSlice((int)(a.at/Period)).moves.Add(a.move);
            if(keep && (a.matched || a.hop))
            {
                // Also count a down/up pair with identical millisecond timestamps.
                int limit=Math.Min(400,a.end);
                a.secondaryFire=a.secondaryAt<a.at+limit;
                a.fired=a.secondaryFire || a.firingMs>0 || a.events.Any(e=>e.key=="Fire" && e.action=="down" && e.t>=0 && e.t<limit);
                if(a.matched)
                {
                    Data.lurchCount++;
                    if(a.fired)Data.firingLurchCount++;
                    a.complete=Performance.IsComplete(a);
                }
            }
            // Store links on the newer attempt only. The previous slice may already be serializing.
            bool linkable=keep && (a.matched || a.hop);
            a.link=linkable && previousChainJump.HasValue && a.at-previousChainJump.Value<=ChainMs ? 1 : -1;
            previousChainJump=linkable ? (long?)a.at : null;
            if(keep) GetSlice((int)(a.at/Period)).attempts.Add(a);
        }

        private static string Arrow(int x,int y)
        {
            return "↙↓↘←·→↖↑↗"[(y+1)*3+x+1].ToString();
        }

        // Track physical keyboard axes independently of the wheel window.
        // A neutral gap (or short overlap) preserves the last nonzero direction.
        private static void TrackAxis(Attempt a,Stroke e,int axis,ref int previous,string negative,string positive)
        {
            if(axis==0) return;
            if(previous*axis<0 && a.turn<0)
            {
                a.turn=e.t;
                a.swap=previous<0 ? negative+"→"+positive : positive+"→"+negative;
                if(e.t>=400) e.issue=e.t-a.last>=400 ? "lateTurn" : "edgeTurn";
            }
            previous=axis;
        }

        public static bool Evaluate(Attempt a)
        {
            return Grade(a,null,a.priorOutput,out _);
        }

        internal const int RecoveryCount=2;

        // Filter incidental wheel returns even when optional counters are off. A wheel return requires opposite physical
        // wheel motions. Space jumps and remapped keyboard pulses are unaffected.
        private static bool CountTap(Session session,Attempt a)
        {
            int pulses=0,blocked=0,validAfter=0;
            Stroke jump=null,lastBlocked=null,release=null,nextValid=null;
            bool wheelOnly=true;
            foreach(var e in a.events)
            {
                if(e.t<0)continue;
                if(e.key=="W" && e.action=="up" && lastBlocked!=null && release==null)release=e;
                if(e.t>=400)continue;
                if(jump==null && (e.key=="↓" || e.key=="Space" && e.action=="down"))jump=e;
                if(e.key!="↑")continue;
                pulses++;
                if(jump==null || jump.key!="↓" || jump.n==0 || Math.Sign(e.n)!=-Math.Sign(jump.n))wheelOnly=false;
                if(e.issue=="blocked")
                {
                    blocked++;
                    lastBlocked=e;
                    release=nextValid=null;
                    validAfter=0;
                }
                else if(e.valid)
                {
                    validAfter++;
                    if(nextValid==null)nextValid=e;
                }
            }
            if(pulses==0)return true;
            if(wheelOnly && lastBlocked!=null)
            {
                // The release may be observed beyond 400 ms. Only the intent
                // filter uses it, never the Lurch or recovery calculations.
                int delay=release==null?int.MaxValue:release.t-lastBlocked.t;
                if(blocked==pulses && delay>session.tapReleaseMs)
                {
                    if(session.hasTapStats)session.tapExcluded++;
                    if(a.move!=null)a.move.excludedTap=true;
                    return false;
                }
                // Independent of the current cutoff, one observation per jump.
                if(session.hasTapStats && release!=null && nextValid!=null && release.t<=nextValid.t &&
                    nextValid.t-lastBlocked.t<=TapProfile.BurstMs)session.releaseBins[delay]++;
            }
            if(!session.hasTapStats)return true;
            session.tapAttempts++;
            if(blocked!=0 && validAfter<RecoveryCount)session.tapConflicts++;
            return true;
        }

        // Evaluate sustained directions on [start,end), independently of the
        // instantaneous pulse used for Tap Strafe and conflict detection.
        private static void FindCancellations(Attempt a)
        {
            a.cancellations=new List<Cancellation>();
            int limit=a.end==0 && a.endedBy==null ? 400 : Math.Min(400,a.end);
            var held=new HashSet<string>();
            bool started=false;
            int run=0;
            Cancellation open=null;
            for(int i=0;i<a.events.Count;)
            {
                int t=a.events[i].t,anchor=i;
                if(t>=limit)break;
                // Apply all edges at t before evaluating any time after t.
                do
                {
                    var e=a.events[i];
                    if(e.key=="↓" || e.key=="Space" && e.action=="down")started=true;
                    if(e.key=="↑" || e.key=="↓")anchor=i;
                    if(e.key.Length==1 && "WASD".Contains(e.key))
                    {
                        anchor=i;
                        if(e.action=="up")held.Remove(e.key);
                        else if(e.action=="held" || e.action=="down")held.Add(e.key);
                    }
                    i++;
                }while(i<a.events.Count && a.events[i].t==t);
                if(!started || t<0)continue;
                while(run<a.wheels.Count && a.events[a.wheels[run].last].t<=t)run++;
                bool wheel=run<a.wheels.Count && a.events[a.wheels[run].first].t<=t &&
                    a.events[a.wheels[run].first].key=="↑";
                bool left=held.Contains("A"),right=held.Contains("D"),back=held.Contains("S");
                bool forward=held.Contains("W") || wheel;
                bool zero=a.hop ? wheel && back && held.Count==1 :
                    left==right && forward==back && (left || forward);
                if(!zero){open=null;continue;}
                if(open==null)
                {
                    string vertical=held.Contains("W")?"W + S":Ui.T("S + wheel W","S + 上滚 W");
                    string pair=!left?vertical:!forward?"A + D":"A + D"+Ui.T(", ","、")+vertical;
                    open=new Cancellation{start=t,index=anchor,pair=pair};
                    a.cancellations.Add(open);
                }
                open.end=i<a.events.Count?Math.Min(limit,a.events[i].t):limit;
            }
            foreach(var span in a.cancellations)
            {
                var e=a.events[span.index];
                // A final wheel tick can have its own angle warning. Keep both.
                if(e.issue=="" && !e.valid)e.issue="null";
                if(e.state!="bad" && !e.valid)e.state="warn";
                string detail=Ui.T("Direction cancellation · ","方向抵消 · ")+span.pair+
                    " · +"+span.start+"–"+span.end+" ms ("+(span.end-span.start)+" ms)";
                e.note=e.note==""?detail:e.note+" · "+detail;
            }
        }

        private static bool Adjacent(string x,string y)
        {
            int i=Array.IndexOf(Compass,x),j=Array.IndexOf(Compass,y);
            if(i<0 || j<0)return false;
            int gap=Math.Abs(i-j);
            return gap<=1 || gap==7;
        }

        // This is separate from forwardRuns (valid Tap Strafe pulses). Share
        // the exact same boundaries between direction projection and the timeline.
        private static List<WheelRun> WheelRuns(List<Stroke> events)
        {
            var result=new List<WheelRun>();
            WheelRun run=null;
            for(int i=0;i<events.Count;i++)
            {
                var e=events[i];
                if(e.key!="↑" && e.key!="↓")continue;
                // Remapped buttons have no physical wheel delta.
                if(e.action!="wheel" || e.n==0){run=null;continue;}
                var last=run==null?null:events[run.last];
                if(last==null || last.key!=e.key || Math.Sign(last.n)!=Math.Sign(e.n) ||
                    e.t-last.t>TapProfile.BurstMs)
                    run=new WheelRun{first=i,last=i,count=1};
                else
                {
                    run.last=i;
                    if(++run.count==2)result.Add(run);
                }
            }
            return result;
        }

        private static bool Grade(Attempt a,Session session,string priorOutput,out string output)
        {
            bool keep=GradeDirections(a,session,priorOutput,out output);
            FindCancellations(a);
            return keep;
        }

        private static bool GradeDirections(Attempt a,Session session,string priorOutput,out string output)
        {
            a.hits=a.stacks=0;
            a.pulse=a.turn=-1;
            a.swap=a.kind=a.origin=a.finish=a.route=a.spin="";
            a.path=new List<DirectionPoint>();
            a.forwardRuns=new List<int>();
            a.complete=a.hop=a.matched=a.wheelBridge=false;
            a.priorOutput=null;
            var keys = new HashSet<string>();
            int wheel=0, run=0, prevX=0, prevY=0, jumpTicks=0, horizontal=0, vertical=0;
            bool started=false;
            bool sawA=false,sawD=false,sawS=false,sawForward=false;

            a.wheels=WheelRuns(a.events);
            // Isolated physical ticks remain available to Tap Strafe and W recovery.
            foreach(var e in a.events)e.isolated=e.key=="↑" && e.n!=0;
            foreach(var segment in a.wheels)
                if(a.events[segment.first].t<a.events[segment.last].t)
                    for(int j=segment.first;j<=segment.last;j++)
                        if(a.events[j].key=="↑")a.events[j].isolated=false;
            int runIndex=0;
            // Treat simultaneous S and wheel-forward (same input timestamp) as
            // one combined direction. Keep the raw messages and ordering intact.
            var shared=new HashSet<int>(a.events.Where(e=>e.key=="↑" && !e.isolated).Select(e=>e.t));
            shared.IntersectWith(a.events.Where(e=>e.key=="S" && e.action=="down").Select(e=>e.t));
            for(int idx=0;idx<a.events.Count;idx++)
            {
                var e=a.events[idx];
                while(runIndex<a.wheels.Count && a.wheels[runIndex].last<idx)runIndex++;
                e.combo=e.fromDir="";e.degrees=-1;e.reveal=e.counter=false;
                bool separated=e.action=="up" && ((e.key=="D"&&keys.Contains("A")) ||
                    (e.key=="A"&&keys.Contains("D")) || (e.key=="S"&&keys.Contains("W")) ||
                    (e.key=="W"&&keys.Contains("S")));
                e.state="context"; e.note=e.dir=e.issue=""; e.valid=false;
                if(e.action=="up") keys.Remove(e.key);
                if(e.action=="held" || e.action=="down") keys.Add(e.key);
                bool jump=e.key=="↓" || e.key=="Space" && e.action=="down";
                if(jump) started=true;
                if(!started) continue;
                bool left=keys.Contains("A"), right=keys.Contains("D");
                // Include keys held across takeoff but never a released lead-in key.
                if(e.t<400)
                {
                    sawA|=left;sawD|=right;sawS|=keys.Contains("S");
                    sawForward|=e.key=="↑" || keys.Contains("W");
                }
                int x=(right?1:0)-(left?1:0);
                int keyboardY=(keys.Contains("W")?1:0)-(keys.Contains("S")?1:0);
                bool combined=shared.Contains(e.t) && !keys.Contains("W") &&
                    (e.key=="↑" || e.key=="S" && e.action=="down");
                // Fill only the forward component of an existing key event.
                // Never inject wheel ticks, extend the timer or clear physical W conflicts.
                bool rolling=runIndex<a.wheels.Count && a.events[a.wheels[runIndex].first].t<=e.t &&
                    e.t<a.events[a.wheels[runIndex].last].t && a.events[a.wheels[runIndex].first].key=="↑" && !keys.Contains("W") &&
                    e.key.Length==1 && "WASD".Contains(e.key);
                bool front=keys.Contains("W") || e.key=="↑" || combined || rolling;
                bool back=keys.Contains("S") || combined;
                e.combo=(front?"W":"")+(right?"D":"")+(left?"A":"")+(back?"S":"");
                if(e.key=="↑" || combined || rolling)e.combo=(left?"A":"")+(right?"D":"")+(back?"S":"")+"W";
                e.counter=e.key=="↑" && back && !keys.Contains("W") && x!=0;
                TrackAxis(a,e,x,ref horizontal,"A","D");
                TrackAxis(a,e,keyboardY,ref vertical,"S","W");
                if(jump)
                {
                    if(jumpTicks==0)
                    {
                        a.origin=KeyName(x,keyboardY);
                        e.dir=Arrow(x,keyboardY);
                    }
                    e.note=jumpTicks++==0 ? Ui.T("Jump input reference. Actual takeoff time unknown","起跳输入基准，实际离地时刻未知") : Ui.T("Same scroll jump, counted once","同一组滚轮跳，不单独计次");
                    continue;
                }
                int y=(front?1:0)-(back?1:0);
                if(e.action=="up")
                {
                    if(e.issue!="") DescribeTiming(a,e,x);
                    bool toSide=(e.key=="W" || e.key=="S") && x!=0 && y==0;
                    if((separated || toSide || rolling) && e.t<400 && (x!=0 || y!=0))
                    {
                        e.reveal=true;e.dir=Arrow(x,y);
                        e.note=Ui.T("Direction released. Net direction ","松开方向键，当前合方向 ")+e.dir+Ui.T(". No new Lurch","，不触发新 Lurch");
                    }
                    continue;
                }
                if(e.key!="↑" && e.key!="W" && e.key!="S" && e.key!="A" && e.key!="D") continue;
                bool scroll=e.key=="↑";
                if(scroll) wheel++;
                e.dir=Arrow(x,y);
                int earliest=Math.Max(0,e.t-a.last);
                if(e.t>=400)
                {
                    if(e.issue=="") e.issue=(earliest<400?"edge":"late")+(scroll?"":"Key");
                    DescribeTiming(a,e,x);
                    if(scroll && keys.Contains("W")) e.note+=Ui.T(". W held, no new forward input","。此时 W 仍按住，上滚没有新的前进按下");
                    continue;
                }
                if(scroll && keys.Contains("W"))
                {
                    e.state="bad"; e.note=Ui.T("W held, wheel cannot trigger a new forward press","W 仍按住，滚轮前进无法产生新的前进按下"); e.issue="blocked";
                    continue;
                }
                if(x==0 && y==0)
                {
                    e.note=Ui.T("No net direction · ","合方向为零 · ")+e.combo;
                    run=0; continue;
                }
                if(e.t<a.last)
                {
                    e.state="warn";
                    e.note=Ui.T("Scroll jump still in progress. This key may be early if a later pulse triggers the jump","起跳滚轮还未结束，若游戏采用后续跳跃脉冲，这次按键可能过早");
                }
                e.valid=true;
                if(scroll && a.pulse<0) a.pulse=e.t;
                a.hits++;

                run=x==prevX && y==prevY ? run+1 : 1;
                if(run==2) a.stacks++;
                prevX=x;prevY=y;
                if(e.t>=a.last) e.state=e.t<=200 ? "good":"warn";
                if(e.t>=a.last) e.note=e.t<=200 ? Ui.T("Full strength","满强度窗口") : earliest<=200 ? Ui.T("Across 200 ms. First tick +","跨 200 ms 满强度结束点，按首格 +")+e.t+Ui.T(" ms in decay, last tick +"," ms 为衰减，按末格 +")+earliest+Ui.T(" ms at full strength"," ms 仍为满强度") :
                    Ui.T("Decay, estimated strength from first jump ","衰减区，按第一跳估算强度 ")+((400-e.t)/2.0)+"%";
                if(run>1) e.note+=Ui.T(" · Same direction #"," · 同向第 ")+run+Ui.T(""," 次");
                if(e.isolated)e.note+=Ui.T(" · Single pulse, no sustained turn"," · 单格上滚，不改变持续方向");
                if(rolling)e.note+=Ui.T(" · Continuous wheel W"," · 连续上滚 W");
                if(combined || (scroll || rolling) && back) e.note+=Ui.T(" · S and wheel forward cancel"," · S 与上滚抵消前后分量");
            }

            // Use the last effective input sector, not a decay-weighted angle.
            // Releasing every key and momentary cancellation do not add a direction.
            output=a.origin;
            for(int i=a.events.Count-1;i>=0;i--)
            {
                var e=a.events[i];
                if(e.isolated || !e.valid && !e.reveal)continue;
                int sector="↑↗→↘↓↙←↖".IndexOf(e.dir);
                if(sector<0)continue;
                output=Compass[sector];
                break;
            }
            int first=a.events.FindIndex(e=>e.key=="↓" || e.key=="Space" && e.action=="down");
            // An unchanged hop may have no wheel pulses at all. Check continuity
            // before filtering wheel returns or learning a W release threshold.
            a.hop=(a.move?.name=="Bhop" || a.move?.name=="Slidehop") &&
                !(sawA && sawD && sawS && sawForward) &&
                Adjacent(priorOutput,a.origin) && Adjacent(a.origin,output);
            if(a.hop)
            {
                a.priorOutput=priorOutput;
                if(session!=null && session.hasTapStats && a.pulse>=0)session.tapAttempts++;
                ProjectHop(a,first);
            }
            else
            {
                if(wheel==0 || session!=null && !CountTap(session,a))return false;
                if(a.turn<0 || a.origin=="" || !RecognizeRoute(a,first))return false;
                a.matched=a.turn<400 && a.pulse>=0;
                Project(a,first);
                CheckRecovery(a);
            }
            ReadContext(a,first);
            ReadCombat(a,first);
            return true;
        }

        // Resolve after grading so a rescued overlap never erases a turn warning.
        private static void CheckRecovery(Attempt a)
        {
            int pulses=0;
            Stroke blocked=null;
            for(int i=a.events.Count-1;i>=0;i--)
            {
                var e=a.events[i];
                if(e.key=="↑" && e.valid && e.t<400)pulses++;
                if(e.issue=="blocked")
                {
                    if(pulses>=RecoveryCount){e.issue=e.note="";e.state="context";}
                    else blocked=e;
                }
                if(e.key=="W" && e.action!="up" && blocked!=null)
                {
                    e.state="bad";
                    e.note="+"+blocked.t+Ui.T(" ms forward key and wheel overlap"," ms 前进键与滚轮前进重叠")+(e.issue==""?"":" · "+e.note);
                    blocked=null;
                }
            }
        }

        private static void ReadCombat(Attempt a,int first)
        {
            if(!a.combatTracked){a.combat=Ui.T("Unavailable","旧版未采集");return;}
            bool ads=false,fire=false,empty=a.holstered;
            int limit=Math.Min(400,Math.Max(0,a.end));
            int prev=0;
            a.firingMs=0;
            var states=new List<string>();
            for(int i=0;i<=a.events.Count;i++)
            {
                var e=i<a.events.Count?a.events[i]:null;
                int t=e==null?limit:Math.Min(limit,Math.Max(0,e.t));
                if(t>prev){
                    if(fire)a.firingMs+=t-prev;
                    string state=fire && ads?Ui.T("Firing while ADS","开镜开火"):fire?Ui.T("Firing","开火"):ads?Ui.T("ADS","开镜"):empty?Ui.T("Holstered (inferred)","空手（推定）"):"";
                    if(state!="" && !states.Contains(state))states.Add(state);
                    prev=t;
                }
                if(e==null||t==limit)break;
                if(e.key=="ADS")ads=e.action!="up";
                if(e.key=="Fire")fire=e.action!="up";
                if(i>first && e.action=="down"){
                    if(e.key=="3")empty=true;
                    if(e.key=="1"||e.key=="2"||e.key=="Fire")empty=false;
                }
            }
            a.combat=states.Count==0?Ui.T("No fire or ADS","未开火/未开镜"):string.Join(" → ",states);
        }

        private static void DescribeTiming(Attempt a,Stroke e,int x)
        {
            bool edge=e.t-a.last<400;
            string what=e.issue.EndsWith("Turn")?Ui.T("First turn","首次换向"):e.key=="↑"?Ui.T("Wheel up","上滚"):Ui.T("Direction press","方向按下");
            e.state=edge?"warn":"context";
            string range=Ui.T("first tick +","按首格 +")+e.t+" ms"+(a.last>0?Ui.T(", last tick +","，按末格 +")+(e.t-a.last)+" ms":"");
            e.note=what+(edge?Ui.T(" crosses the 400 ms boundary, ","跨 400 ms Lurch 结束点，"):Ui.T(" outside the 400 ms Lurch window, ","已到 400 ms Lurch 窗口外，"))+range;
            e.note+=edge?Ui.T(". Air Strafe from first tick, possibly decay from last tick","。首格已到 Air Strafe 段，末格仍可能在衰减段"):" · Air Strafe";
            if(e.action=="up") e.note+=Ui.T(". Releases do not trigger Lurch","。松键不触发 Lurch");
        }

        private static void ReadContext(Attempt a,int first)
        {
            // These are input patterns only. No landing, fatigue, view angle or
            // actual redirect can be observed from raw keyboard/mouse messages.
            var keys=new HashSet<string>();
            int from=-1,last=-1,count=0;
            for(int i=0;i<a.events.Count;i++)
            {
                var e=a.events[i];
                if(e.action=="up") keys.Remove(e.key);
                if(e.action=="down" || e.action=="held") keys.Add(e.key);
                if(i<=first) continue;
                if(e.key!="↑" && !(e.action=="down" && "WASD".Contains(e.key))) continue;
                if(e.key!="↑" || keys.Contains("W") || keys.Contains("S") || e.counter)
                {
                    if(e.key=="↑" || last>=0 && e.dir!=a.events[last].dir) count=0;
                    continue;
                }
                if(count==0 || e.t-a.events[last].t>TapProfile.BurstMs || e.dir!=a.events[last].dir)
                {
                    from=i; count=0;
                }
                last=i;
                if(++count==2) a.forwardRuns.Add(from);
            }
        }

        private static readonly string[] Compass={"W","WD","D","SD","S","SA","A","WA"};
        private static string KeyName(int x,int y)
        {
            return (y>0?"W":y<0?"S":"")+(x>0?"D":x<0?"A":"");
        }

        private static bool RecognizeRoute(Attempt a,int first)
        {
            // The order of two keys already held at takeoff is unknown. Try both
            // orientations, then consume every subsequent press, without skipping detours.
            string ring="WASD";
            // Count physical launch keys and subsequent distinct presses before
            // expanding the route. A forward wheel pulse cannot supply a third key.
            int cutoff=Math.Max(399,a.turn);
            var physical=new HashSet<char>(a.origin);
            for(int i=first+1;i<a.events.Count && physical.Count<3;i++)
            {
                var e=a.events[i];
                if(e.t>cutoff) break;
                if(e.action=="down" && ring.Contains(e.key)) physical.Add(e.key[0]);
            }
            if(physical.Count<3) return false;
            // D-A-W-S can pass through a neutral D+A overlap before W.
            if(a.origin=="D")
            {
                string physicalOrder="D";
                for(int i=first+1;i<a.events.Count;i++){
                    var e=a.events[i];
                    if(e.t>cutoff) break;
                    if(e.action=="down" && ring.Contains(e.key) && e.key[0]!=physicalOrder.Last())
                        physicalOrder+=e.key;
                }
                if(physicalOrder=="DAWS"){a.route=physicalOrder; return true;}
            }
            foreach(int step in new[]{1,-1})
            {
                string route=a.origin;
                if(route.Length==2 && (ring.IndexOf(route[0])+step+4)%4!=ring.IndexOf(route[1]))
                    route=new string(route.Reverse().ToArray());
                bool wheelW=false,sidePulse=false,ok=true,bridge=false;
                for(int i=first+1;i<a.events.Count;i++)
                {
                    var e=a.events[i];
                    if(e.key=="↑" && e.valid)
                    {
                        wheelW=e.dir=="↑" || e.dir=="↖" || e.dir=="↗" || wheelW;
                        if(e.dir!="↑") sidePulse=true;
                    }
                    if(e.t>cutoff || e.action!="down" || !ring.Contains(e.key)) continue;
                    char k=e.key[0], old=route[route.Length-1];
                    if(k==old) continue;
                    char expected=ring[(ring.IndexOf(old)+step+4)%4];
                    if(k!=expected)
                    {
                        if(expected!='W' || !wheelW || k!=ring[(ring.IndexOf('W')+step+4)%4]){ok=false;break;}
                        route+="W"; bridge=true;
                    }
                    route+=k;
                    wheelW=false;
                }
                if(!ok || route.Length<3) continue;
                if((route=="ASD" || route=="DSA") && !sidePulse) continue;
                a.route=route; a.wheelBridge=bridge;
                return true;
            }
            return false;
        }

        private static string DirectionName(string code)
        {
            return new[]{Ui.T("Forward","前"),Ui.T("Front-right","右前"),Ui.T("Right","右"),Ui.T("Back-right","右后"),Ui.T("Back","后"),Ui.T("Back-left","左后"),Ui.T("Left","左"),Ui.T("Front-left","左前")}[Array.IndexOf(Compass,code)];
        }

        // Plot net input headings directly. A hop has no target rotation or
        // estimated speed. AS plus a wheel run points left even in decay.
        private static void ProjectHop(Attempt a,int first)
        {
            int prior=Array.IndexOf(Compass,a.origin);
            int angle=prior*45;
            a.path.Add(new DirectionPoint{index=first,angle=angle,strength=1});
            for(int i=first+1;i<a.events.Count;i++)
            {
                var e=a.events[i];
                if(e.issue!="" || e.state=="warn" || e.state=="bad" || e.valid)
                {
                    e.issue="";
                    e.state="context";
                    e.note=Ui.T("Hop input","连跳输入")+(e.dir==""?"":" · "+e.dir);
                }
                if(e.isolated || !e.valid && !e.reveal)continue;
                int next="↑↗→↘↓↙←↖".IndexOf(e.dir);
                if(next<0)continue;
                int delta=(next-prior+12)%8-4;
                e.fromDir=Compass[prior];
                e.degrees=Math.Abs(delta)*45;
                angle+=delta*45;
                prior=next;
                a.path.Add(new DirectionPoint{index=i,angle=angle,strength=Math.Min(1,(400-e.t)/200.0)});
            }
            a.finish=Compass[prior];
            a.kind=DirectionName(a.finish)+" · "+a.move.name;
        }

        private static void Project(Attempt a,int first)
        {
            // Compare the raw eight-way inputs, independent of the decay-weighted
            // trajectory. Include the launch heading in the first comparison.
            int previous=Array.IndexOf(Compass,a.origin);
            double angle=previous*45.0;
            a.path.Add(new DirectionPoint{index=first,angle=angle,strength=1});
            bool upper=false,lower=false,compensated=false;
            int farSide=a.origin=="A"?2:a.origin=="D"?6:-1;
            bool upperAtSide=false,lowerAtSide=false,tail=false;
            int excursion=-1;
            bool clockwise=("WDSAW").Contains(a.route.Substring(0,2));
            for(int i=first+1;i<a.events.Count;i++)
            {
                var e=a.events[i];
                if(e.isolated || !e.valid && !e.reveal) continue;
                int target="↑↗→↘↓↙←↖".IndexOf(e.dir);
                if(target<0) continue;
                int steps=Math.Abs(target-previous);
                int degrees=45*Math.Min(steps,8-steps);
                if(e.reveal && degrees!=45){ e.reveal=false; continue; }
                e.fromDir=Compass[previous];
                e.degrees=degrees;
                if(e.valid && degrees>=90)
                {
                    e.issue=degrees==90?"angle90":"angleHigh";
                    e.state=degrees==90?"warn":"bad";
                    e.note=e.fromDir+" → "+Compass[target]+" · "+degrees+"°"+
                        (degrees==90?Ui.T(" turn warning"," 转角警告"):Ui.T(" sharp turn, high speed loss risk"," 大角度，掉速风险高"))+" · "+e.note;
                }
                previous=target;
                compensated|=e.valid && e.counter;
                double strength=Math.Min(1,(400-e.t)/200.0);
                double delta=(target*45.0-angle)%360;
                if(delta>180)delta-=360;
                if(delta< -180)delta+=360;
                if(Math.Abs(delta)==180)delta=clockwise?180:-180;
                double next=angle+strength*delta;
                // Track the full sweep, including any excursion across the axis.
                double lo=Math.Min(angle,next),hi=Math.Max(angle,next);
                while(lo<hi)
                {
                    double end=Math.Min(hi,90+180*(Math.Floor((lo-90)/180)+1));
                    if(end<=lo)end=hi;
                    if(Math.Cos((lo+end)*Math.PI/360)>0)upper=true;
                    else lower=true;
                    lo=end;
                }
                // Once the main arc reaches the opposite side, allow a single
                // adjacent octant and a return. Keep the excursion in the plot.
                if(target==farSide && !tail && upper!=lower)
                {
                    upperAtSide=upper;lowerAtSide=lower;
                    excursion=farSide+(upper?(farSide==2?1:-1):(farSide==2?-1:1));
                    tail=true;
                }
                else if(tail && target!=farSide && target!=excursion) tail=false;
                angle=next;
                a.path.Add(new DirectionPoint{index=i,angle=Math.Round(angle,3),strength=strength});
            }
            a.finish=Compass[((int)Math.Floor(angle/45+0.5)%8+8)%8];
            bool forward=a.origin=="A" && a.route=="AWDS" ||
                a.origin=="D" && (a.route=="DWAS" || a.route=="DAWS");
            bool backward=a.origin=="A" && a.route=="ASD" || a.origin=="D" && a.route=="DSA";
            bool returned=tail && previous==farSide;
            a.spin=a.matched && forward && (upper && !lower || returned && upperAtSide) ? Ui.T("Front Rotation","前旋") :
                a.matched && backward && compensated && (lower && !upper || returned && lowerAtSide) ? Ui.T("Back Rotation","后旋") :
                "";
            a.kind=DirectionName(a.origin)+" → "+DirectionName(a.finish)+(a.spin==""?"":" · "+a.spin);
        }
    }
}
