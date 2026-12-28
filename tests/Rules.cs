using System;
using System.Linq;
using ThoNohT.NohBoard.Movement;
class Rules {
    static void Check(bool ok,string name){ if(!ok)throw new Exception(name); Console.WriteLine("PASS "+name); }
    static void Batch(Analyzer a,long t){a.Input(t,"A","down");a.Input(t,"↓","wheel");a.Input(t+5,"S","down");a.Input(t+10,"A","up");a.Input(t+20,"D","down");a.Input(t+25,"↑","wheel");a.Input(t+40,"↑","wheel");a.Input(t+50,"D","up");a.Input(t+52,"S","up");}
    static Attempt First(Analyzer a){return a.Data.slices.SelectMany(s=>s.attempts).First();}
    static void HopRules(){
        var a=new Analyzer();
        Batch(a,299600);
        a.Input(300030,"D","down");a.Input(300040,"S","down");a.Input(300050,"↓","wheel",-120);
        a.Input(300350,"↑","wheel",120);a.Input(300365,"↑","wheel",120);
        a.Input(300460,"Ctrl","down");a.Input(300500,"↓","wheel",-120);
        a.Input(300910,"D","up");a.Input(300920,"S","up");a.Input(300930,"Ctrl","up");
        Batch(a,300950);a.Finish(301800);
        var path=a.Data.slices.SelectMany(s=>s.attempts).ToArray();
        Check(path.Length==4 && path[1].hop && path[2].hop && path[1].finish=="D" && path[2].finish=="SD" &&
            path[1].origin=="SD" && path[1].kind=="右 · Bhop" && path[2].kind=="右后 · Slidehop" &&
            string.Join(",",path.Select(x=>x.link))=="-1,1,1,1" && a.Total==2 && a.Data.lurchCount==2,
            "mixed four-jump sequence across checkpoints, adjacent headings and no wheel");
        a=new Analyzer();a.Input(1,"A","down");a.Input(2,"S","down");a.Input(3,"↓","wheel");
        a.Input(500,"↓","wheel");a.Input(830,"↑","wheel");a.Finish(1400);
        var h=First(a);
        Check(h.hop && h.kind=="左 · Bhop" && h.path.Last().angle==270 && !h.matched && !h.complete &&
            h.events.All(e=>e.issue==""),"held AS plus wheel points left even after 200 ms");
        a=new Analyzer();a.Input(1,"W","down");a.Input(10,"↓","wheel",-120);
        a.Input(410,"↓","wheel",-120);a.Input(420,"↑","wheel",120);a.Input(435,"↑","wheel",120);
        a.Input(800,"Space","down");a.Input(810,"↑","wheel",120);a.Input(825,"W","up");a.Finish(1500);
        Check(a.Data.tapExcluded==0 && a.Data.tapConflicts==0 && a.Data.slices[0].attempts.Count==2 &&
            a.Data.slices[0].attempts.All(x=>x.hop&&x.events.All(e=>e.issue==""&&e.state!="bad")),
            "steady W hops ignore blocked pulses, including physical wheel return and Space");
        a=new Analyzer();a.Input(0,"S","down");a.Input(5,"↓","wheel");a.Input(405,"↓","wheel");
        a.Input(466,"↑","wheel",120);a.Input(473,"↑","wheel",120);a.Finish(1400);
        h=First(a);
        Check(h.hop && h.finish=="S" && h.events.Count(e=>e.issue=="null")==1 && h.cancellations.Single().end==68 && h.events.All(e=>e.issue==""||e.issue=="null"),
            "S only plus wheel reports cancellation only");
        foreach(int gap in new[]{249,250,800,801}){
            a=new Analyzer();a.Input(0,"A","down");a.Input(10,"↓","wheel");a.Input(10+gap,"↓","wheel");a.Finish(1700);
            Check(a.Data.slices[0].attempts.Count==(gap==250||gap==800?1:0),"hop gap "+gap);
        }
        a=new Analyzer();a.Input(0,"A","down");a.Input(10,"↓","wheel");a.Input(445,"A","up");
        a.Input(450,"W","down");a.Input(460,"Space","down");a.Input(475,"↑","wheel");a.Finish(1300);
        Check(!a.Data.slices[0].attempts.Any() && a.Data.tapConflicts==1,"90 degree incoming turn rejects exemption");
        a=new Analyzer();a.Input(0,"A","down");a.Input(10,"↓","wheel");a.Input(460,"Space","down");
        a.Input(467,"A","up");a.Input(470,"W","down");a.Input(475,"↑","wheel");a.Finish(1300);
        Check(!a.Data.slices[0].attempts.Any() && a.Data.tapConflicts==1,"90 degree outgoing turn rejects exemption");
        a=new Analyzer();a.Input(0,"A","down");a.Input(10,"W","down");a.Input(15,"↓","wheel");
        a.Input(450,"A","up");a.Input(460,"↓","wheel");a.Input(510,"A","down");a.ResetFocus(545);
        a.Input(580,"A","down");a.Input(870,"↓","wheel");a.Finish(1700);
        Check(a.Data.slices[0].attempts.Single().finish=="WA","45 degree wraparound and focus interruption");
    }
    static void CancellationRules(){
        var a=new Analyzer();
        a.Input(0,"A","down");a.Input(1000,"Space","down");a.Input(1154,"Space","up");
        a.Input(1192,"S","down");a.Input(1214,"S","up");a.Input(1237,"S","down");
        a.Input(1318,"↑","wheel",120);a.Input(1329,"↑","wheel",120);a.Input(1335,"D","down");
        a.Input(1342,"↑","wheel",120);a.Input(1357,"↑","wheel",120);a.Input(1359,"D","up");
        a.Input(1378,"↑","wheel",120);a.Input(1379,"D","down");a.Input(1410,"A","up");a.Finish(1900);
        var x=First(a);
        Check(x.origin=="A" && x.events.First().action=="held" && x.events.Where(e=>e.issue=="null").Select(e=>e.t).SequenceEqual(new[]{335}) && x.cancellations.Single().end==359 &&
            x.events.Count(e=>e.key=="↑" && e.dir=="←" && e.valid)==3 &&
            x.events.Count(e=>e.key=="↑" && e.combo=="ADSW" && !e.valid && e.state=="context")==2 &&
            x.events.Single(e=>e.issue=="null").note.Contains("A + D、S + 上滚 W"),"held A across takeoff, four-way overlap counted once");

        foreach(var pair in new[]{"AD","DA","WS","SW"}){
            string first=pair[0].ToString(),second=pair[1].ToString(),other="AD".Contains(first)?"W":"A";
            var sample=new Attempt();
            sample.events.Add(new Stroke{key=first,action="held",t=-260});
            sample.events.Add(new Stroke{key="↓",action="wheel",t=0});
            sample.events.Add(new Stroke{key=second,action="down",t=10});
            sample.events.Add(new Stroke{key="Fire",action="down",t=20});
            sample.events.Add(new Stroke{key="Fire",action="up",t=30});
            sample.events.Add(new Stroke{key=other,action="down",t=40});
            sample.events.Add(new Stroke{key=other,action="up",t=50});
            sample.events.Add(new Stroke{key=second,action="up",t=55});
            sample.events.Add(new Stroke{key=second,action="down",t=400});
            Analyzer.Evaluate(sample);
            Check(sample.events.Where(e=>e.issue=="null").Select(e=>e.t).SequenceEqual(new[]{10,50}) &&
                sample.events[5].valid && sample.events[2].note.Contains("AD".Contains(first)?"A + D":"W + S"),
                "keyboard pair on press and release, unrelated edges and 400 ms excluded "+pair);
        }
        var both=new Attempt();
        both.events.Add(new Stroke{key="D",action="held",t=-260});
        both.events.Add(new Stroke{key="↓",action="wheel",t=0});
        both.events.Add(new Stroke{key="W",action="down",t=30});
        both.events.Add(new Stroke{key="A",action="down",t=60});
        both.events.Add(new Stroke{key="S",action="down",t=90});
        Analyzer.Evaluate(both);
        Check(both.events.Single(e=>e.issue=="null").note.Contains("A + D、W + S"),"both keyboard pairs count once");
        foreach(bool wheelFirst in new[]{false,true}){
            a=new Analyzer();
            a.Input(0,"W","down");a.Input(10,"↓","wheel");a.Input(20,"W","up");
            a.Input(21,"A","down");a.Input(25,"A","up");
            if(wheelFirst)a.Input(30,"↑","wheel",120);
            a.Input(30,"S","down");
            if(!wheelFirst)a.Input(30,"↑","wheel",120);
            a.Input(45,"↑","wheel",120);
            a.Finish(800);
            Check(First(a).cancellations.Single().start==20 && First(a).cancellations.Single().end==35,"same-ms S and wheel counted once, wheel first "+wheelFirst);
        }
    }
    static void AdaptiveTapRules(){
        foreach(int delay in new[]{0,40,41,1000}){
            var a=new Analyzer();
            a.Input(0,"W","down");a.Input(0,"D","down");a.Input(10,"↓","wheel",-120);
            a.Input(11,"D","up");a.Input(34,"A","down");
            a.Input(50,"↑","wheel",120);a.Input(90,"↑","wheel",120);
            if(delay<1000)a.Input(90+delay,"W","up");
            a.Finish(800);
            int kept=delay<=40?1:0;
            Check(a.Data.tapReleaseMs==40 && a.Data.tapAttempts==kept && a.Data.tapConflicts==kept &&
                a.Data.tapExcluded==1-kept && a.Total==0 && a.Data.slices.Single().attempts.Count==kept,
                "last overlap, zero valid, exclude from ranking at delay "+delay);
        }
        var b=new Analyzer();
        b.Input(0,"W","down");b.Input(1,"↓","wheel",-120);b.Input(390,"↑","wheel",120);
        b.Input(410,"W","up");b.Input(411,"↑","wheel",120);b.Finish(850);
        Check(b.Data.tapConflicts==1 && b.Data.tapAttempts==1,"late release informs intent but never rescues a pulse");
        b=new Analyzer();b.Input(0,"↓","wheel",-120);b.Input(10,"↑","wheel",120);
        b.Input(20,"W","down");b.Input(40,"↑","wheel",120);b.Finish(850);
        Check(b.Data.tapConflicts==1 && b.Data.tapExcluded==0,"earlier valid input prevents return filtering");
        foreach(int sign in new[]{-1,1}){
            b=new Analyzer();b.Input(0,"W","down");b.Input(1,"↓","wheel",sign*120);b.Input(2,"↑","wheel",-sign*120);
            b.ResetFocus(90);b.Input(91,"↓","wheel",0,"F");b.Input(92,"W","down");b.Input(93,"↑","wheel",120);
            b.Input(1010,"↓","wheel",-120);b.Input(1030,"↑","wheel",0,"G");b.Finish(1900);
            Check(b.Data.tapExcluded==1 && b.Data.tapConflicts==2 && b.Data.tapAttempts==2,
                "physical wheel only, reversed bindings and key alternatives "+sign);
        }
    }
    static void TapRules(){
        var a=new Analyzer();
        a.Input(1,"↑","wheel");a.Input(10,"W","down");a.Input(50,"Space","down");
        a.Input(51,"↑","wheel");a.Input(55,"↑","wheel");a.Input(100,"Space","up");
        a.Input(500,"↓","wheel");a.Input(510,"↓","wheel");a.Input(530,"W","up");
        a.Input(531,"↑","wheel");a.Input(535,"↑","wheel");a.Finish(1100);
        Check(a.Data.hasTapStats&&a.Data.tapAttempts==2&&a.Data.tapConflicts==1&&a.Total==0,"ordinary space and wheel taps count once per jump, no Lurch pollution");
        for(int n=0;n<=4;n++){
            a=new Analyzer();a.Input(1,"W","down");a.Input(2,"↓","wheel");a.Input(3,"↑","wheel");
            a.Input(4,"W","up");for(int i=0;i<n;i++)a.Input(10+i,"↑","wheel");
            a.Input(50,"S","down");a.Input(55,"↑","wheel");a.Input(60,"S","up");
            a.Input(402,"↑","wheel");a.Finish(700);
            Check(a.Data.tapAttempts==1&&a.Data.tapConflicts==(n<2?1:0),"tap recovery, null and late excluded "+n);
        }
        foreach(int last in new[]{399,400}){
            a=new Analyzer();a.Input(0,"Space","down");a.Input(5,"W","down");a.Input(6,"↑","wheel");
            a.Input(7,"W","up");a.Input(8,"↑","wheel");a.Input(9,"↑","wheel");
            a.Input(100,"W","down");a.Input(110,"↑","wheel");a.Input(120,"W","up");
            a.Input(220,"↑","wheel");a.Input(last,"↑","wheel");a.Finish(600);
            Check(a.Data.tapConflicts==(last==399?0:1),"two after last overlap, second pulse at "+last);
        }
        a=new Analyzer();a.Input(1,"Space","down");a.Input(401,"↑","wheel");
        a.Input(510,"↓","wheel");a.ResetFocus(520);a.Input(530,"↑","wheel");a.Finish(800);
        Check(a.Data.tapAttempts==0,"no tap on focus break or 400 ms boundary");
        a=new Analyzer();a.Input(1,"↓","wheel");a.Input(1,"↑","wheel");a.Input(20,"W","down");
        a.Input(21,"↑","wheel");a.Input(22,"W","up");a.Input(23,"↓","wheel");
        for(int j=0;j<4;j++)a.Input(30+j,"↑","wheel");a.Finish(500);
        Check(a.Data.tapAttempts==2&&a.Data.tapConflicts==1,"later jump cannot rescue earlier tap");
        a=new Analyzer();Batch(a,100);Batch(a,300100);Batch(a,600100);
        a.Input(900010,"W","down");a.Input(900015,"Space","down");a.Input(900414,"↑","wheel");a.Finish(1201000);
        Check(a.Data.tapAttempts==4&&a.Data.tapConflicts==1&&a.Total==3&&a.Data.slices.Any(s=>s.id==3),"tap includes Lurch and non-Lurch page exactly once");
    }
    static Attempt TurnBetweenTicks(int gap,int delta,string side,int press=179){
        var a=new Analyzer();
        string other=side=="D"?"A":"D";
        a.Input(0,side,"down");a.Input(100,"↓","wheel",-120);a.Input(116,"↓","wheel",-120);
        a.Input(120,"W","down");a.Input(180,other,"down");a.Input(210,side,"up");a.Input(228,"W","up");
        if(press<168)a.Input(100+press,"S","down");
        a.Input(268,"↑","wheel",delta,"wheel up");
        if(press>=168 && press<168+gap)a.Input(100+press,"S","down");
        a.Input(268+gap,"↑","wheel",delta,"wheel up");
        if(press>=168+gap)a.Input(100+press,"S","down");
        a.Input(395,"S","up");a.Finish(990);
        return First(a);
    }
    static Attempt Intervals(string states,int end=400){
        var a=new Attempt{end=end};
        a.events.Add(new Stroke{key="↓",t=0,n=-120,action="wheel"});
        foreach(string cmd in states.Split(' ')){
            string key=cmd.Substring(0,1);
            a.events.Add(new Stroke{key=key,t=int.Parse(cmd.Substring(2)),n=key=="↑"?120:0,
                action=key=="↑"?"wheel":cmd[1]=='+'?"down":"up"});
        }
        Analyzer.Evaluate(a);
        return a;
    }
    static void IntervalRules(){
        var tests=new[]{
            new[]{"D+0 W+40 A+80 W-120 D-130 ↑+150 ↑+165 S+180 ↑+195","120-130"},
            new[]{"A+0 W+40 D+80 W-140 ↑+140 ↑+160 A-165 ↑+180",""},
            new[]{"D+0 W+40 A+80 W-120 D-150","120-150"},
            new[]{"D+0 W+40 A+80 ↑+100 ↑+120 ↑+140 W-160 D-190","160-190"},
            new[]{"D+0 W+40 A+80 ↑+100 ↑+120 W-140 ↑+165 D-200","165-200"},
            new[]{"D+0 W+40 A+80 ↑+100 ↑+120 W-140 ↑+165 ↑+180 D-200","180-200"},
            new[]{"D+0 A+80 ↑+120 D-190","80-190"},
            new[]{"D+0 A+80 ↑+120 ↑+150 D-190","80-120,150-190"},
            new[]{"A+0 S+20 ↑+100 ↑+120 A-140 S-160 ↑+175","140-160"},
            new[]{"D+0 S+20 ↑+100 ↑+120 D-140 ↑+150 S-170","140-150"},
            new[]{"D+0 W+20 A+50 ↑+70 W-90 ↑+115 S+125 ↑+130 D-140 ↑+175","125-140"},
            new[]{"W+0 A+0 D+10 W-30 A-40 S+100 ↑+165 ↑+195 S-215 ↑+230 ↑+255","30-40"},
            new[]{"W+0 A+0 D+80 ↑+140 W-140 ↑+160 A-170 ↑+180",""},
            new[]{"A+0 D+100 W+120 W-170 A-185","100-120,170-185"},
            new[]{"A+0 D+395 A-405","395-400"},
            new[]{"A+0 D+50 A-50",""}
        };
        int number=0;
        foreach(var item in tests){
            var a=Intervals(item[0]);
            var expected=item[1];
            Check(string.Join(",",a.cancellations.Select(z=>z.start+"-"+z.end))==expected &&
                a.cancellations.All(z=>z.end>z.start && z.start==a.events[z.index].t),"interval "+(++number));
        }
        var single=Intervals(tests[6][0]);
        Check(single.events.Single(e=>e.key=="↑").valid && single.events.Single(e=>e.key=="↑").degrees==-1,
            "isolated tick has instantaneous forward input only");
        var last=Intervals(tests[4][0]);
        Check(last.events.Single(e=>e.t==165).valid && last.events.Single(e=>e.t==165).issue!="null","final tick and subsequent cancellation differ");
        Check(Intervals("A+0 D+40",70).cancellations.Single().end==70,"interval ends at next jump or focus loss");
    }
    static void WheelRules(){
        foreach(var side in new[]{"A","D"}){
            foreach(int gap in new[]{12,75,76}){
                var x=TurnBetweenTicks(gap,120,side);
                var s=x.events.Single(e=>e.key=="S"&&e.action=="down");
                var last=x.events.Last(e=>e.key=="↑");
                Check(x.wheels.Count==(gap<=75?2:1) && x.wheels[0].count==2 &&
                    x.events.Count(e=>e.key=="↑"&&e.valid)==2 && x.last==16,"wheel run boundaries "+side+" "+gap);
                Check(gap<=75?s.degrees==45 && s.issue=="" && s.dir==last.dir && last.degrees==0 &&
                    s.combo==(side=="D"?"ASW":"DSW") && x.path.Single(q=>q.index==x.events.IndexOf(s)).angle==
                    x.path.Single(q=>q.index==x.events.IndexOf(last)).angle:s.degrees==45 && last.degrees==-1 && !x.path.Any(q=>x.events[q.index].key=="↑"),"wheel gap projection "+side+" "+gap);
                Check(Analyzer.Evaluate(x)&&x.wheels.Count==(gap<=75?2:1),"wheel replay stable");
            }
            Check(TurnBetweenTicks(12,120,side,181).events.Any(e=>e.key=="S"&&e.issue=="angle90"),"no trailing grace");
            Check(TurnBetweenTicks(12,0,side).events.Any(e=>e.key=="S"&&e.issue=="angle90"),"remapped forward button has no run");
        }
        var b=new Attempt();
        foreach(var e in new[]{new Stroke{t=0,key="↓",n=-120,action="wheel"},new Stroke{t=10,key="↑",n=120,action="wheel"},
            new Stroke{t=15,key="↓",n=-120,action="wheel"},new Stroke{t=20,key="↑",n=120,action="wheel"}})b.events.Add(e);
        Analyzer.Evaluate(b);Check(b.wheels.Count==0,"reversing wheel breaks run");
    }
    static void Main(){try{Run();}catch(Exception ex){Console.WriteLine(ex);Environment.Exit(1);}}static void Run(){
        IntervalRules();
        WheelRules();
        HopRules();
        CancellationRules();
        TapRules();
        AdaptiveTapRules();
        var a=new Analyzer();
        a.Input(0,"W","down");a.Input(10,"Space","down");a.Input(20,"W","up");a.Input(65,"A","down");a.Input(200,"A","down");a.Finish(600);
        Check(a.Total==0 && !a.Data.slices[0].attempts.Any(),"ordinary jump / repeat / release excluded");
        a=new Analyzer();a.Input(0,"W","down");a.Input(500,"D","down");a.Input(600,"↓","wheel");a.Input(640,"↑","wheel");a.Input(650,"W","up");
        a.Input(655,"D","up");a.Input(660,"A","down");a.Input(665,"A","up");
        foreach(int t in new[]{200,201,399,400,499})a.Input(600+t,"↑","wheel");a.Finish(1200);
        var x=First(a);
        Check(x.hits==4 && x.stacks==1 && x.pulse==200 && string.Join(",",x.events.Where(e=>e.key=="↑").Select(e=>e.state))=="context,warn,warn,warn,context,context","W conflict / boundary 200,201,399,400,499");
        Check(Analyzer.Evaluate(x)&&x.hits==4&&x.stacks==1&&x.events.Count(e=>e.issue=="blocked")==0,"historical recomputation is idempotent");
        foreach(var pair in new[]{"AD","DA","WS","SW"}){
            a=new Analyzer();a.Input(0,pair[0].ToString(),"down");a.Input(300,"Space","down");a.Input(320,pair[0].ToString(),"up");a.Input(330,pair[0]=='W'||pair[0]=='S'?"A":"W","down");a.Input(335,pair[0]=='W'||pair[0]=='S'?"A":"W","up");a.Input(340,"↑","wheel");a.Input(500,pair[1].ToString(),"down");a.Finish(600);
            Check(a.Total==1&&First(a).turn==200&&First(a).swap==pair[0]+"→"+pair[1],"space wheel "+pair);
        }
        a=new Analyzer();a.Input(0,"A","down");a.Input(20,"↓","wheel");a.Input(30,"A","up");a.Input(40,"D","down");a.Input(50,"↓","wheel");a.Finish(900);
        Check(!a.Data.slices[0].attempts.Any(),"down wheel only plus reversal excluded");
        a=new Analyzer();a.Input(0,"A","down");a.Input(10,"A","up");a.Input(15,"D","down");a.Input(20,"↓","wheel");a.Input(25,"↑","wheel");a.Input(30,"↑","wheel");a.Input(40,"S","down");a.Finish(500);
        Check(!a.Data.slices[0].attempts.Any(),"lead-only switch / repeated wheel / wheel not physical W");
        a=new Analyzer();a.Input(0,"A","down");a.Input(10,"↓","wheel");a.Input(12,"S","down");a.Input(15,"↑","wheel");a.Input(20,"D","down");a.Input(30,"↑","wheel");a.Input(40,"D","up");a.Finish(500);
        Check(!a.Data.slices[0].attempts.Any(),"opposite overlap without reversal");
        a=new Analyzer();a.Input(0,"A","down");a.Input(10,"↓","wheel");a.Input(12,"S","down");a.Input(15,"↑","wheel");a.Input(20,"D","down");a.Input(30,"↑","wheel");a.Input(40,"A","up");a.Finish(500);
        Check(a.Total==1&&First(a).turn==30,"overlap resolves to opposite direction");
        a=new Analyzer();a.Input(0,"A","down");a.Input(20,"S","down");a.Input(40,"↓","wheel");a.Input(50,"↓","wheel");a.Input(60,"↑","wheel");a.Input(70,"A","up");a.Input(80,"D","down");a.Input(455,"↑","wheel");a.Finish(500);
        Check(a.Total==1 && First(a).hits==2 && First(a).events[4].dir=="←","S plus sideways and wheel / grouped jump");
        foreach(int t in new[]{399,400}){
            a=new Analyzer();a.Input(0,"A","down");a.Input(100,"↓","wheel");a.Input(110,"S","down");a.Input(120,"↑","wheel");a.Input(130,"A","up");a.Input(100+t,"D","down");a.Finish(700);
            Check((a.Total==1)==(t==399)&&First(a).turn==t&&First(a).events.Last().issue==(t==399?"angleHigh":"lateTurn"),"switch cutoff "+t);
        }
        a=new Analyzer();a.Input(0,"W","down");a.Input(10,"↓","wheel");a.Input(20,"W","up");a.Input(21,"A","down");a.Input(25,"A","up");a.Input(30,"S","down");a.Input(40,"↑","wheel");a.Finish(500);
        Check(a.Total==0 && !First(a).events.Last().valid && First(a).cancellations.Count==0,"no sustained cancellation for an isolated pulse");
        a=new Analyzer();a.Input(0,"W","down");a.Input(10,"A","down");a.Input(40,"↓","wheel");a.Input(55,"↑","wheel");a.Input(60,"W","up");a.Input(70,"S","down");a.ResetFocus(190);Batch(a,300);a.Finish(800);
        Check(a.Total==1 && a.Data.slices[0].attempts.Count==2 && !First(a).matched,"attempts retained but misses excluded / focus reset");
        a=new Analyzer();Batch(a,299999);a.Tick(300800);a.Finish(300801);
        Check(a.Data.slices[0].Count==1 && a.Data.slices[1].Count==0,"cross-slice attribution");
        a=new Analyzer();int[] counts={2,0,3,1,1,1,1,1,0,2};
        for(int i=0;i<counts.Length;i++)for(int j=0;j<counts[i];j++)Batch(a,300000L*i+1100*j);
        a.Finish(9*300000+3000);
        Check(string.Join(",",a.Data.slices.Select(s=>s.id))=="0,1,2,3,4,5,6,7,8,9" && a.Data.slices.Last().duration==3000,"all pages / partial tail");
        a=new Analyzer();Batch(a,1199999);a.Tick(1200001);Batch(a,1200410);a.Tick(1200750);a.Finish(1200900);
        Check(a.Total==2 && a.Data.slices.Count==5 && a.Data.slices[3].id==3,"cross-group grace");
        a=new Analyzer();a.Input(0,"A","down");a.Input(100,"D","down");a.Input(130,"Space","down");a.Input(137,"D","up");a.Finish(900);
        Check(a.Total==0 && !a.Data.slices[0].attempts.Any(),"lurchless air strafe");
        a=new Analyzer();a.Input(0,"D","down");a.Input(0,"W","down");a.Input(0,"↓","wheel");a.Input(10,"W","up");a.Input(60,"↓","wheel");a.Input(70,"D","up");a.Input(75,"A","down");a.Input(435,"↑","wheel");a.Finish(557);
        Check(First(a).events.Last().issue=="edge" && a.Total==0,"ambiguous jump edge");
        a=new Analyzer();a.Input(0,"W","down");a.Input(10,"D","down");a.Input(100,"↓","wheel");a.Input(110,"D","up");a.Input(120,"A","down");a.Input(154,"↑","wheel");a.Finish(230);
        Check(First(a).events.Count(e=>e.state=="bad")==2 && a.Total==0,"mark cause and blocked pulse");
        a=new Analyzer();a.Input(0,"A","down");a.Input(20,"↓","wheel");a.Input(22,"W","down");a.Input(23,"W","up");a.Input(24,"↑","wheel");a.Input(50,"A","up");a.Input(60,"D","down");a.Finish(500);
        Check(First(a).events.Last().degrees==135 && First(a).events.Last().state=="bad","reversal warns");
        a=new Analyzer();a.Input(0,"D","down");a.Input(10,"W","down");a.Input(40,"↓","wheel");a.Input(40,"D","up");a.Input(45,"W","up");a.Input(60,"↑","wheel");a.Input(90,"A","down");a.Input(150,"S","down");a.Input(340,"↑","wheel");a.Finish(600);
        x=First(a);
        Check(x.origin=="WD"&&x.route=="DWAS"&&x.spin!="前旋"&&x.finish=="A"&&x.path.Last().strength==0.5,"WD takeoff before same-ms release, no front label for diagonal takeoff, 50 percent final turn");
        foreach(var pair in new[]{"AD","DA"}){
            a=new Analyzer();a.Input(0,pair[0].ToString(),"down");a.Input(10,"↓","wheel");a.Input(20,"S","down");a.Input(30,"↑","wheel");a.Input(40,pair[0].ToString(),"up");a.Input(50,pair[1].ToString(),"down");a.Input(60,"↑","wheel");a.Finish(800);
            Check(First(a).matched && First(a).spin=="后旋" && First(a).route==pair[0]+"S"+pair[1],"side wheel, back arc "+pair);
        }
        a=new Analyzer();a.Input(0,"A","down");a.Input(10,"↓","wheel");a.Input(20,"S","down");a.Input(30,"A","up");a.Input(40,"S","up");a.Input(45,"↑","wheel");a.Input(50,"D","down");a.Finish(800);
        Check(!a.Data.slices.Single().attempts.Any(),"ASD without side wheel excluded");
        a=new Analyzer();a.Input(0,"W","down");a.Input(10,"↓","wheel");a.Input(20,"W","up");a.Input(25,"A","down");a.Input(30,"↑","wheel");a.Input(35,"W","down");a.Input(40,"A","up");a.Input(50,"D","down");a.Finish(800);
        Check(!a.Data.slices.Single().attempts.Any(),"out-of-order WAWD rejected");
        a=new Analyzer();a.Input(0,"↓","wheel");a.Input(20,"A","down");a.Input(30,"↑","wheel");a.Input(40,"A","up");a.Input(50,"D","down");a.Finish(800);
        Check(!a.Data.slices.Single().attempts.Any(),"no invented launch direction");
        a=new Analyzer();a.Input(0,"D","down");a.Input(20,"↓","wheel");a.Input(40,"↑","wheel");a.Input(50,"D","up");a.Input(60,"A","down");a.Finish(900);
        Check(a.Total==0 && !a.Data.slices.Single().attempts.Any(),"D wheel A has only two physical keys");
        a=new Analyzer();a.Input(0,"W","down");a.Input(10,"W","up");a.Input(15,"A","down");a.Input(20,"↓","wheel");a.Input(24,"A","up");a.Input(25,"A","down");a.Input(30,"↑","wheel");a.Input(40,"A","up");a.Input(50,"D","down");a.Input(421,"S","down");a.Finish(700);
        Check(!a.Data.slices.Single().attempts.Any(),"released lead, repeat and out-of-window third key excluded");
        a=new Analyzer();a.Input(0,"D","down");a.Input(20,"↓","wheel");a.Input(40,"↑","wheel");a.Input(50,"D","up");a.Input(60,"A","down");a.Input(100,"S","down");a.Finish(900);
        Check(First(a).wheelBridge&&First(a).route=="DWAS"&&a.Total==1,"wheel fills W with D A S physical keys");
        a=new Analyzer();Batch(a,0);a.Input(150,"D","down");a.Input(180,"↓","wheel");a.Input(210,"↑","wheel");a.Input(230,"D","up");a.Input(250,"A","down");a.Input(265,"A","up");Batch(a,480);a.Finish(1000);
        Check(a.Total==2&&a.Data.slices.Single().attempts.Last().link==-1,"two-key jump interrupts sequence");
        a=new Analyzer();a.Input(0,"A","down");a.Input(20,"↓","wheel");a.Input(40,"A","up");a.Input(50,"D","down");a.Input(60,"↑","wheel");a.Finish(900);
        Check(!a.Data.slices.Single().attempts.Any(),"late wheel cannot fill earlier missing W");
        a=new Analyzer();Batch(a,50);Batch(a,850);Batch(a,1300);Batch(a,2101);a.Input(2300,"↓","wheel");Batch(a,2650);a.ResetFocus(2800);Batch(a,3100);a.Finish(3600);
        Check(string.Join(",",a.Data.slices.Single().attempts.Select(q=>q.link))=="-1,1,1,-1,-1,-1","three-jump chain, timeout, intervening jump and focus interruption");
        a=new Analyzer();Batch(a,299800);Batch(a,300250);a.Finish(301000);
        Check(a.Data.slices[1].attempts.Single().link==1,"sequence across adjacent slices");
        a=new Analyzer();a.Input(0,"W","down");a.Input(0,"↓","wheel");a.Input(15,"W","up");a.Input(45,"↓","wheel");a.Input(70,"A","down");
        a.Input(100,"↑","wheel");a.Input(111,"↑","wheel");a.Input(420,"S","down");a.Input(455,"S","up");a.Input(458,"↑","wheel");a.Input(472,"↑","wheel");a.Finish(900);
        x=First(a);
        Check(x.events.Any(e=>e.issue=="edgeTurn" && e.note.Contains("400 ms") && e.note.Contains("+375 ms")) && !x.matched,"400 ms boundary shows both references");
        Check(x.forwardRuns.Count==2 && x.events[x.forwardRuns[1]].issue=="late" && !x.events.Any(e=>e.state=="bad"),"second burst outside Lurch not an error");
        Check(x.events.All(e=>e.key!="X") && x.endedBy=="timeout","no X events");
        Check(Analyzer.Evaluate(x) && x.forwardRuns.Count==2 && x.events.All(e=>e.key!="X"||e.note==""),"post-window reanalysis stable");
        a=new Analyzer();a.Input(0,"A","down");a.Input(0,"↓","wheel");a.Input(10,"S","down");a.Input(20,"↑","wheel");a.Input(60,"A","up");a.Input(425,"D","down");a.Input(530,"Space","down");a.Finish(1000);
        x=First(a);
        Check(x.endedBy=="Space" && x.events.All(e=>e.key!="X"||e.note=="") && x.events.Any(e=>e.issue=="lateTurn" && e.state=="context"),"opposite mouse does not confirm air, next jump noted");
        a=new Analyzer();Batch(a,1199990);a.Tick(1200760);Check(a.Completed==3,"wait before closing long tail");a.Finish(1201000);
        Check(a.Total==1 && a.Data.slices.Any(s=>s.id==3),"long tail group retained");
        foreach(int gap in new[]{800,801}){
            a=new Analyzer();a.Input(20,"Space","down");a.Input(30,"Space","up");Batch(a,20+gap);a.Finish(1800);
            x=First(a);
            Check(x.priorKey=="Space" && x.priorGap==gap,"previous unranked space jump, gap "+gap);
        }
        a=new Analyzer();Batch(a,1100);a.Input(1600,"↓","wheel");a.Finish(2600);
        Check(First(a).priorGap==-1 && First(a).endedBy=="↓","following jump does not turn normal takeoff into bhop");
        a=new Analyzer();a.Input(100,"↓","wheel");Batch(a,550);a.Finish(1500);
        Check(First(a).priorGap==450 && First(a).endedBy=="timeout","previous unranked down-wheel with no following jump");
        a=new Analyzer();a.Input(0,"↓","wheel");a.ResetFocus(100);Batch(a,5100);a.Finish(6000);
        Check(First(a).priorGap==-1,"insufficient foreground after focus gap");
        a=new Analyzer();a.Input(0,"↓","wheel");a.Input(50,"↓","wheel");Batch(a,810);a.Finish(1600);
        Check(First(a).priorGap==810,"group start to group start only");
        foreach(var pair in new[]{"DA","AD"}){
            string side=pair[0].ToString(),other=pair[1].ToString();
            a=new Analyzer();a.Input(0,side,"down");a.Input(10,"↓","wheel");a.Input(40,"W","down");a.Input(60,other,"down");a.Input(80,side,"up");a.Input(90,"W","up");
            a.Input(110,"S","down");a.Input(110,"↑","wheel");a.Input(120,"S","up");a.Finish(850);
            x=First(a);
            Check(x.spin=="前旋"&&x.finish==other&&x.path.All(q=>Math.Cos(q.angle*Math.PI/180)>=-1e-8),"strict upper arc "+pair);
            Check(string.Join(",",x.path.Skip(1).Select(q=>x.events[q.index].degrees))=="45,45,45,45,0,0","45 degree overlap progression "+pair);
            Check(x.events.Count(e=>e.reveal)==2 && x.events.All(e=>!e.reveal||!e.valid) && x.events.Last(e=>e.key=="↑").counter,"release is context, S wheel cancellation");
            foreach(bool releaseS in new[]{false,true}){
                a=new Analyzer();a.Input(0,side,"down");a.Input(10,"↓","wheel");if(releaseS)a.Input(20,"↑","wheel");a.Input(40,"W","down");a.Input(60,other,"down");a.Input(80,side,"up");
                if(releaseS){a.Input(90,"S","down");a.Input(100,"W","up");a.Input(128,"S","up");}
                else {a.Input(90,"W","up");a.Input(110,"S","down");a.Input(160,"↑","wheel");a.Input(200,"S","up");}
                a.Finish(850);x=First(a);
                if(!releaseS)Check(x.spin=="前旋" && x.finish==other && x.path.Any(q=>Math.Cos(q.angle*Math.PI/180)<-0.6) &&
                    x.events.All(e=>e.degrees<=45) && x.events.All(e=>e.issue==""),"front 45 degree overshoot and return "+pair);
                else Check(x.spin=="前旋" && x.finish==other && x.events.All(e=>e.degrees<=45) && x.path.Any(q=>x.events[q.index].key=="S"&&x.events[q.index].action=="up"&&x.events[q.index].degrees==45),"late S release back to side "+pair);
            }
            a=new Analyzer();a.Input(0,side,"down");a.Input(10,"↓","wheel");a.Input(20,"S","down");a.Input(30,other,"down");a.Input(40,side,"up");a.Input(50,"↑","wheel");a.Input(55,"S","up");a.Input(60,"↑","wheel");a.Finish(900);
            Check(First(a).spin!="后旋","unreturned overshoot "+pair);
        }
        a=new Analyzer();a.Input(0,"D","down");a.Input(10,"↓","wheel");a.Input(20,"D","up");a.Input(30,"W","down");a.Input(40,"A","down");a.Input(50,"W","up");a.Input(60,"S","down");a.Input(75,"↑","wheel");a.Finish(900);
        x=First(a);
        Check(x.spin=="前旋"&&x.events.Any(e=>e.degrees==90 && e.issue=="angle90" && e.state=="warn"),"45 degree return allowed, earlier 90 warning retained");
        a=new Analyzer();a.Input(0,"A","down");a.Input(10,"↓","wheel");a.Input(20,"A","up");a.Input(30,"W","down");a.Input(40,"W","up");a.Input(50,"↑","wheel");a.Input(60,"D","down");a.Input(70,"D","up");a.Input(300,"S","down");a.Finish(900);
        Check(First(a).events.Last().degrees==90&&First(a).events.Last().state=="warn","raw angle independent of strength");
        a=new Analyzer();a.Input(0,"W","down");a.Input(10,"↓","wheel");a.Input(20,"A","down");a.Input(30,"W","up");a.Input(40,"A","up");a.Input(50,"S","down");a.Input(60,"S","up");a.Input(70,"↑","wheel");a.Finish(900);
        x=First(a);Check(x.events.Last().degrees==180&&x.events.Last().state=="bad" && x.events.Last().issue=="angleHigh","180 severe");
        a=new Analyzer();a.Input(0,"D","down");a.Input(10,"↓","wheel");a.Input(20,"A","down");a.Input(40,"W","down");a.Input(50,"D","up");a.Input(60,"W","up");a.Input(90,"↑","wheel");a.Input(90,"S","down");a.Finish(900);
        Check(First(a).route=="DAWS"&&First(a).spin=="前旋"&&First(a).events.Single(e=>e.issue=="null").key=="A","D AWS explicit keyboard cancellation");
        foreach(int n in new[]{0,1,2,3,4,5}){
            a=new Analyzer();a.Input(0,"W","down");a.Input(50,"↓","wheel");a.Input(60,"↑","wheel");a.Input(65,"↑","wheel");a.Input(70,"W","up");a.Input(80,"A","down");
            for(int i=0;i<n;i++)a.Input(100+15*i,"↑","wheel");
            a.Input(205,"S","down");a.Input(450,"↑","wheel");a.Finish(950);
            x=First(a);Check(x.events.Count(e=>e.issue=="blocked")== (n>=2?0:2) && (x.events.First().state=="bad")== (n<2) && x.events.Count(e=>e.key=="↑"&&e.valid)==n,"recovery after W "+n);
            Check(Analyzer.Evaluate(x)&&x.events.All(e=>e.key!="↑"||e.t>15||!e.valid),"no fictitious pulses");
        }
        a=new Analyzer();a.Input(0,"3","down");a.Input(1,"3","up");Batch(a,2000);
        a.Input(2500,"1","down");Batch(a,3100);
        a.Input(3800,"ADS","down");a.Input(3810,"Fire","down");Batch(a,4200);
        a.Input(4600,"ADS","up");Batch(a,5100);a.Input(5200,"Fire","up");a.Input(5240,"ADS","down");a.Finish(6200);
        Check(string.Join(",",a.Data.slices[0].attempts.Select(q=>q.combat))=="空手（推定）,未开火/未开镜,开镜开火,开火 → 开镜","combat overlap, boundary and weapon carry");
        Check(First(a).kind.StartsWith("左 → ") && First(a).spin=="后旋","Chinese titles");
        a=new Analyzer();a.Input(0,"Fire","down");Batch(a,100);Batch(a,400);
        a.Input(600,"Fire","up");a.Input(700,"Fire","down");a.Input(900,"Fire","up");a.Finish(1500);
        Check(a.Data.lurchCount==2&&a.Data.firingLurchCount==2,"held fire across jumps and multiple bursts count once per jump");
        a=new Analyzer();a.Input(0,"Fire","down");Batch(a,500);a.ResetFocus(660);
        a.Input(1000,"Fire","down");a.Finish(1123);
        Check(a.Data.lurchCount==1&&a.Data.firingLurchCount==1,"focus cuts window, unrelated fire excluded");
        a=new Analyzer();for(int j=0;j<4;j++){int t=j*300000;if(j==3)a.Input(t,"Fire","down");Batch(a,t+100);}
        a.Finish(1200000);
        Check(a.Data.slices.Count==4 && a.Total==4 && a.Data.firingLurchCount==1 && a.Data.lurchCount==4,"every page counted in full-session ratio");
        a=new Analyzer();Batch(a,50);a.Input(450,"Fire","down");a.Finish(501);
        Check(a.Data.lurchCount==1&&a.Data.firingLurchCount==0,"400 ms excluded");
        a=new Analyzer();Batch(a,50);a.Input(449,"Fire","down");a.Input(450,"Fire","up");Batch(a,700);
        a.Input(1200,"Fire","down");a.Input(1205,"Fire","up");a.Finish(1600);
        Check(a.Data.lurchCount==2&&a.Data.firingLurchCount==1,"one ms in window counts equally, no unrelated fire");
        a=new Analyzer();Batch(a,100);a.Input(165,"Fire","down");a.Input(165,"Fire","up");a.Finish(600);
        Check(a.Data.lurchCount==1&&a.Data.firingLurchCount==1,"same-ms fire press counts");
        a=new Analyzer();a.Input(10,"Fire","down");a.Input(20,"Space","down");a.Input(50,"↑","wheel");a.Finish(800);
        Check(a.Data.lurchCount==0&&a.Data.firingLurchCount==0,"non-lurch not counted");
        foreach(int gap in new[]{1999,2000,2100}){
            a=new Analyzer();a.Input(0,"W","down");a.Input(300,"Ctrl","down");a.Input(500,"Ctrl","up");
            a.Input(300+gap,"Ctrl","down");a.Input(545+gap,"↓","wheel");a.Finish(4000);
            var moves=a.Data.slices[0].moves;
            Check(moves.Count==2 && moves[0].name=="滑铲" && moves[1].name=="Slidejump" && moves[1].detail=="蹲后 245 ms 起跳","slide timing independent of previous slide "+gap);
        }
        a=new Analyzer();a.Input(0,"W","down");a.Input(300,"↓","wheel");a.Input(490,"Ctrl","down");a.Input(1150,"Ctrl","up");a.Input(3050,"Ctrl","down");a.Input(3350,"Ctrl","up");a.Finish(4000);
        Check(a.Data.slices[0].moves.First().name=="Jumpslide"&&a.Data.slices[0].moves.Last().name=="滑铲","jumpslide followed by ground slide");
        a=new Analyzer();a.Input(0,"W","down");a.Input(50,"↓","wheel");a.Input(650,"↓","wheel");a.Input(890,"Ctrl","down");a.Input(1050,"↓","wheel");a.Finish(1900);
        Check(!a.Data.slices[0].moves.Any() && string.Join(",",a.Data.slices[0].attempts.Select(z=>z.move.name))=="Bhop,Slidehop","wheel-free hops retained once");
        a=new Analyzer();a.Input(0,"Ctrl","down");a.Input(500,"Ctrl","up");a.Input(600,"W","down");a.Input(800,"Ctrl","down");a.Input(860,"Ctrl","up");a.Finish(1800);
        Check(!a.Data.slices[0].moves.Any(),"ignore stationary and brief crouch");
        a=new Analyzer();a.Input(0,"W","down");a.Input(300,"Ctrl","down");a.ResetFocus(500);a.Input(800,"A","down");a.Input(820,"Ctrl","down");Batch(a,1100);a.Finish(1900);
        Check(First(a).move.name=="Slidejump","slidejump after focus change");
        a=new Analyzer();a.Input(0,"A","down");a.Input(200,"Ctrl","down");a.Input(500,"Ctrl","up");a.Input(850,"Ctrl","down");Batch(a,1100);a.Finish(1900);
        Check(First(a).move.name=="Slidejump" && First(a).events.All(e=>e.issue!="deadslide"),"short slide gap does not add a warning");
        a=new Analyzer();a.Finish(1200000);
        Check(a.Data.slices.Count==4 && a.Data.slices.Last().id==3,"no phantom tail");
    }
}
