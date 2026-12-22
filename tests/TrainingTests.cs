using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using ThoNohT.NohBoard.Movement;

class TrainingTests {
    static int[] bits={1,9,8,10,2,6,4,5};
    static void Check(bool b,string name){if(!b)throw new Exception(name);}
    static void Shot(Trainer f,string name){
        using(var b=new Bitmap(f.Width,f.Height)){
            f.DrawToBitmap(b,new Rectangle(Point.Empty,f.Size));b.Save(name+".png");
        }
    }
    static void Send(Trainer f,int k,bool up=false){
        var m=Message.Create(f.Handle,up?257:256,(IntPtr)k,IntPtr.Zero);
        Check(f.PreFilterMessage(ref m),"input "+k);
    }
    static void CheckGlideClock(Trainer f, GlideStats stats, BindingFlags flags){
        // Deliver messages directly without pumping the Windows queue. The old
        // GetMessageTime path gave both keys the same stale queue timestamp.
        var clock=(System.Diagnostics.Stopwatch)typeof(Trainer).GetField("clock",flags).GetValue(f);
        stats.Clear();
        foreach(int delay in new[]{4,7,10}){
            bool captured=false;
            for(int retry=0;retry<3 && !captured;retry++){
                clock.Reset();
                Send(f,32);
                clock.Start();
                while(clock.ElapsedMilliseconds<delay)System.Threading.Thread.SpinWait(64);
                clock.Stop();
                Send(f,17);Send(f,17,true);Send(f,32,true);
                if(clock.ElapsedMilliseconds==delay){
                    Check(stats.Count(delay)>0,"SG event clock "+delay);
                    captured=true;
                }
            }
            Check(captured,"unable to exercise SG interval "+delay);
        }
        clock.Restart();
        Console.WriteLine("OK SG trainer received 4, 7 and 10 ms without a message pump");
        // An accepted mouse press must also receive its release, even when the
        // pointer leaves the training area. The next pair must then be unlocked.
        var bindings=(Bindings)typeof(Trainer).GetField("bindings",flags).GetValue(f);
        var input=typeof(Trainer).GetMethod("Input",flags);
        int saved=bindings.sgCrouch;
        bindings.sgCrouch=1;
        stats.Clear();
        for(int i=0;i<2;i++){
            long t=100+i*100;
            input.Invoke(f,new object[]{32,true,false,t});
            input.Invoke(f,new object[]{1,true,false,t+7});
            var up=Message.Create(f.Handle,514,IntPtr.Zero,IntPtr.Zero);
            Check(f.PreFilterMessage(ref up),"SG mouse release");
            Send(f,32,true);
        }
        bindings.sgCrouch=saved;
        Check(stats.Count(7)==2,"two consecutive SG mouse pairs");
        stats.Clear();
    }
    static void CheckGuide(){
        for(int speed=1;speed<=10;speed++)foreach(int start in new[]{2,6})foreach(int sign in new[]{-1,1}){
            var d=new Drill{Series=true,Prep=600,Speed=speed};
            d.Begin(0,start,sign);
            int a=start==2?8:4,b=12-a;
            bool front=d.At(2)==0;int axis=front?1:2;
            Func<int,long> at=ms=>d.Epoch+(ms*10+speed-1)/speed;
            int[] due=front?new[]{-1,0,75,100,125,150}:new[]{-1,0,75,100,200};
            Check(d.Plan.Cues.Length==due.Length&&d.Plan.UpStart==150,"plan");
            for(int i=0;i<due.Length;i++)Check(d.Plan.Cues[i].Due==due[i],"target");
            d.Keys(360,a);Check(d.Current==start&&d.Trail.Count==0,"prehold");
            d.Keys(at(0),a|axis);
            d.Keys(at(75),12|axis);
            d.Keys(at(100),b|axis);
            if(front)d.Keys(at(125),b);
            d.Tick(at(149));
            Check(d.Full==(front?4:3),"auto roll wait");
            if(front)d.Keys(at(150),b|2);
            else d.Tick(at(150));
            Check(d.Full==4&&d.Current==d.At(4)&&d.Hand.Contains("S"),"auto roll");
            d.Forward(at(160));d.Forward(at(161));
            d.Keys(at(front?310:200),b);
            Check(d.State==Phase.Pass&&d.Full==4&&d.Decay==0&&d.Blocked==0&&d.Pulses==0,"tap and real wheel ignored");
            for(int i=0;i<due.Length;i++)Check(d.Plan.Grade(i,d.Elapsed)==1,"correct timing");
            d.Jump(at(390));Check(d.Plan.Cues[0].Key==b&&d.Plan.Cues[0].Hit==0&&d.Plan.Next.Key==axis,"mirror");
        }
        var q=new Drill{Speed=10,Prep=100};q.Begin(0,2,-1);
        q.Keys(25,8);q.Keys(99,9);q.Tick(100);
        Check(q.Trail.Count==2&&q.Plan.Cues[1].Hit==0,"early at GO");
        q.Keys(131,13);q.Keys(145,5);q.Keys(155,4);q.Keys(162,6);q.Keys(190,4);
        Check(q.State==Phase.Pass&&q.Plan.Cues[5].Tap&&q.Plan.Grade(5,400)==1,"fast finish");
        q.Begin(500,2,-1);q.Keys(550,8);q.Keys(600,9);
        Check(q.Plan.Grade(2,95)==0&&q.Plan.Grade(2,96)==2&&q.Plan.Grade(2,121)==3,"late thresholds");
        q.Keys(721,13);Check(q.Plan.Grade(2,210)==3&&q.Plan.Grade(1,210)==1,"freeze grade");
        q.Keys(760,5);q.Keys(820,4);q.Keys(850,6);q.Tick(1000);
        Check(q.Decay==1&&q.State==Phase.Fail&&q.Fault.Contains("松开"),"hold is not a tap");
        Console.WriteLine("OK all 40 preset and speed pairs, cue deadlines, prehold, early completion and roll cancellation");
    }
    static void Repeats(Drill d,int start,int sign){
        d.Begin(0,start,sign);
        int a=start==2?8:4,b=12-a;
        bool front=d.Plan.IsFront;
        int axis=front?1:2;
        Action<int,int> key=(time,keys)=>d.Keys(d.Epoch+(10*time+d.Speed-1)/d.Speed,keys);
        d.Keys(200,a);
        key(0,a|axis);
        key(6,a);key(12,a|axis);
        Check(d.Plan.Cues[1].Hit==0&&d.Plan.Cues[4].Hit<0,"axis bounce is not a later release");
        key(75,12|axis);key(85,a|axis);key(97,12|axis);
        Check(d.Plan.Cues[2].Hit==75&&d.Plan.Grade(2,97)==1,"later press does not overwrite");
        key(100,b|axis);key(105,12|axis);key(115,b|axis);
        if(front){
            key(125,b);key(129,b|axis);key(139,b);
            key(150,b|2);
        }else d.Tick(d.Epoch+1500/d.Speed+1);
        Check(d.Fault==""&&d.Warning==0&&d.Worst==0,"safe retraces should not warn");
        Check(d.Full==4&&d.Decay==0&&d.Trail.Count==(front?13:11),"count advances once; retain all reversals");
        for(int i=0;i<3;i++){
            int j=3*i;
            Check(d.Trail[j]==d.At(i)&&d.Trail[j+1]==d.At(i+1)&&
                  d.Trail[j+2]==d.At(i)&&d.Trail[j+3]==d.At(i+1),"raw direction trail");
        }
    }
    static void CheckRepeats(){
        for(int speed=1;speed<=10;speed++)foreach(int start in new[]{2,6})foreach(int sign in new[]{-1,1}){
            var d=new Drill{Series=true,Speed=speed,Prep=500};
            Repeats(d,start,sign);
            d.Keys(d.Epoch+2000/speed,start==2?4:8);
            Check(d.State==Phase.Pass&&d.Wins==1&&d.Streak==1&&d.Plan.Next==null,"pass after multiple hits");
            for(int i=0;i<d.Plan.Cues.Length;i++)Check(d.Plan.Grade(i,400)==1,"retain all greens");
            int points=d.Trail.Count;
            d.Keys(d.Epoch+2400/speed,(start==2?4:8)|2);
            d.Keys(d.Epoch+2600/speed,start==2?4:8);
            Check(d.Trail.Count==points+2&&d.Wins==1&&d.Full==4&&d.TotalFull==4,"post-hit retrace only");
            d.Jump(d.Epoch+3000/speed);Check(d.Trail.Count==1&&d.Full==0&&d.Plan.Cues[1].Hit<0,"fresh next jump");
        }
        var q=new Drill{Speed=10,Prep=0};
        q.Begin(0,2,-1);q.Keys(0,8);q.Keys(2,9);q.Keys(5,8);q.Keys(7,10);q.Keys(10,8);q.Keys(13,9);
        Check(q.Worst>0&&q.Fault!=""&&q.Trail.Contains(3),"wrong half is visible");
        q.Keys(75,13);q.Keys(100,5);q.Keys(125,4);q.Keys(150,6);q.Keys(200,4);q.Tick(400);
        Check(q.State==Phase.Fail&&q.Plan.Cues[5].Hit==150,"fault does not block later cues");
        q.Cancel();q.Begin(500,2,-1);q.Keys(500,8);q.Keys(501,9);q.Keys(575,13);q.Keys(582,9);q.Keys(585,8);
        Check(q.Plan.Grade(1,85)==3&&q.Fault!=""&&q.Trail.Count==5,"two steps back leaves active span");
        q.Cancel();q.Begin(1000,2,-1);q.Keys(1000,8);q.Keys(1001,9);
        q.Keys(1075,13);q.Keys(1080,9);q.Keys(1090,13);q.Keys(1100,5);q.Keys(1125,4);q.Tick(1400);
        Check(q.State==Phase.Fail&&q.Plan.Cues[5].Hit<0&&q.Fault.Contains("点按"),"missing tap still fails");
        Console.WriteLine("OK 40 repeated-input rounds, retained edge times, retraced arcs, off-route and missing cues");
    }
    static void CheckPlayback(Trainer f,Drill d){
        var flags=BindingFlags.NonPublic|BindingFlags.Instance;
        var ty=typeof(Trainer);
        var menu=(ContextMenuStrip)ty.GetField("routes",flags).GetValue(f);
        var position=ty.GetMethod("CuePosition",BindingFlags.Static|BindingFlags.NonPublic);
        string[] names={"右→左前旋","左→右前旋","右→左后旋","左→右后旋"};
        Func<bool> showing=()=> (bool)ty.GetProperty("Showing",flags).GetValue(f,null);
        var epoch=ty.GetField("previewEpoch",flags);
        var elapsed=ty.GetMethod("PreviewTime",flags);
        float scale=(float)ty.GetField("scale",flags).GetValue(f);
        Action<int> click=x=>ty.GetMethod("OnMouseDown",flags).Invoke(f,new object[]{
            new MouseEventArgs(MouseButtons.Left,1,(int)(x*scale),(int)(100*scale),0)});
        for(int n=0;n<4;n++){
            Check(menu.Items[n].Text==names[n],"route order");
            menu.Items[n].PerformClick();
            Check(!showing()&&d.State==Phase.Idle&&d.Plan.IsFront==(n<2),"no auto preview");
            var cues=d.Plan.Cues;
            Check(cues[1].Due==0&&cues[1].Letter==(n<2?"W":"S"),"zero cue");
            for(int i=1;i<cues.Length;i++){
                float x=(float)position.Invoke(null,new object[]{cues,cues[i].Due});
                Check(x==i-1,"track at each action, no preparation segment");
            }
            Check((float)position.Invoke(null,new object[]{cues,400})==cues.Length-2,"final stop");
        }
        menu.Items[0].PerformClick();
        Shot(f,"idle");
        click(850);Check(showing(),"play once");
        Func<long,int> offset=t=>(int)elapsed.Invoke(f,new object[]{(long)epoch.GetValue(f)+t});
        Check(offset(999)==-1&&offset(1000)==0&&offset(1300)==150&&offset(1800)==400,"play once time");
        epoch.SetValue(f,(long)epoch.GetValue(f)-2000);
        ty.GetMethod("Frame",flags).Invoke(f,null);
        Check(!showing()&&d.State==Phase.Idle,"once returns to rest");
        click(990);Check(showing()&&offset(1800)==-1000&&offset(2800)==0,"repeat");
        click(990);Check(!showing(),"stop repeat");
        click(850);Send(f,27);Check(!showing()&&!f.IsDisposed,"escape stops only playback");
        click(990);Send(f,13);Check(!showing()&&d.State==Phase.Ready,"training cancels playback");
        Send(f,27);Check(!showing()&&d.Attempts==0&&d.Wins==0&&d.Streak==0,"no practice stats");
        Console.WriteLine("OK menu order, idle, play once, loop, stop, train, W/S zero and cue alignment");
    }
    public static void Run(){
        CheckGuide();CheckRepeats();
        Check(Trainer.FromLink("apexmovement://train/release/6/cw?extra")==null,"strict URL");
        int count=0;
        foreach(int speed in new[]{1,5,10})foreach(int side in new[]{2,6})
        foreach(int sign in new[]{-1,1})foreach(bool free in new[]{false,true})
        foreach(int beat in new[]{35,80}){
            var d=new Drill{Mode=free?Practice.Free:Practice.Turn,Series=true,Prep=3000,Speed=speed};
            d.Begin(0,side,sign);
            int left=side==2?8:4;
            d.Keys(1700,left);
            Check(d.Remaining==300 && d.Trail.Count==0,"prep");
            for(int n=0;n<2;n++){
                int right=12-left;
                bool front=(side+sign*2+8)%8==0;
                int v=front?1:2;
                long t=d.Epoch,b=beat*10/speed;
                d.Keys(t+b,left|v);d.Keys(t+b*2,12|v);
                Check(d.Chords[2]==(left==8?"D":"A")+(front?"W":"S")+(right==8?"D":"A"),"chord");
                d.Keys(t+3*b,right|v);
                if(front){d.Keys(t+4*b-6,right|3);d.Keys(t+4*b-4,right|2);}
                if(free)d.Forward(t+4*b);
                d.Keys(t+4*b+2,right);
                Check(d.Match==Drill.Title(left==8?2:6,front),d.Match+" "+d.Fault+" "+string.Join(" ",d.Chords));
                Check(d.Warning==0,"early allowed");
                if(!free)Check(d.State==Phase.Pass,"auto");
                d.Jump(t+4*b+10);
                Check(d.Wins==n+1&&d.Streak==n+1&&d.State==Phase.Live,"series");
                left=right;count++;
            }
            d.Tick(d.Epoch+4000/speed);
            Check(d.Streak==0&&d.Best==2&&d.State==Phase.Fail,"stop sequence");
        }
        Console.WriteLine("OK "+count+" guided and free pattern jumps incl. early and mirrored series");
        foreach(bool free in new[]{false,true}){
            var d=new Drill{Mode=free?Practice.Free:Practice.Turn,Speed=10,Prep=0};
            d.Begin(0,2,-1);d.Keys(0,8);d.Keys(60,9);d.Keys(130,1);d.Keys(220,5);d.Keys(310,4);
            d.Tick(400);Check((d.State==Phase.Pass)==free&&d.Match==""&&d.Chords[2]=="W","single W");
            d.Begin(500,6,1);d.Keys(580,5);d.Keys(650,13);d.Keys(710,9);d.Keys(750,8);d.Keys(780,10);d.Keys(800,8);
            d.Tick(900);Check(free?d.State==Phase.Pass&&d.Match=="":d.Match=="左→右前旋","no actual pulse");
        }
        for(int n=0;n<=4;n++){
            var d=new Drill{Mode=Practice.Free,Speed=10,Prep=0};
            d.Begin(0,2,-1);d.Keys(0,8);d.Keys(60,9);d.Forward(80);Check(d.Conflict,"conflict");
            d.Keys(100,8);for(int i=0;i<n;i++)d.Forward(110+i);
            d.Tick(400);Check((d.State==Phase.Pass)==(n>=2),"recover");
        }
        var q=new Drill{Mode=Practice.Free,Speed=10,Prep=0};q.Begin(0,2,-1);q.Keys(0,8);q.Keys(20,1);q.Tick(400);
        Check(q.Worst==1&&q.State==Phase.Fail,"90");q.Begin(500,2,-1);q.Keys(510,2);q.Tick(900);Check(q.Worst==2,"180");
        var h=new GlideStats();
        foreach(int v in new[]{-4,0,2,4,4,4,6,8,9,10}){
            h.Press(v>=0,500);h.Press(v<0,500+Math.Abs(v));h.Press(false,540);h.Release();
        }
        Check(h.Samples==10&&h.Peaks()[0]==4&&h.Quantile(.1)==-4&&h.Quantile(.9)==9,"signed quantiles");
        Check(Math.Abs(h.Expected(250)-.397)<.00001,"mean with wrong order and late");
        h.Press(true,1000);h.Press(false,1034);h.BreakPair();Check(h.Samples==10,"pair cutoff");
        h.Clear();h.Press(true,20);h.Press(false,53);h.Release();
        h.Press(false,80);h.Press(true,113);h.Release();
        Check(h.Samples==2 && h.Count(33)==1 && h.Count(-33)==1,"both 33 ms edges");
        h.Clear();h.Press(true,int.MaxValue);h.Press(false,int.MinValue+3);Check(h.Count(4)==1,"tick wrap");
        Console.WriteLine("OK timing windows, W conflicts, non-preset turns, SG probabilities, distribution and time wrap");
        foreach(string mode in new[]{"turn","free","release","sg"}){
            using(var f=Trainer.FromLink("apexmovement://train/"+mode+"/2/ccw")){
                f.Show();f.Activate();Application.DoEvents();
                var flags=BindingFlags.NonPublic|BindingFlags.Instance;
                var d=(Drill)typeof(Trainer).GetField("d",flags).GetValue(f);
                if(mode=="turn")CheckPlayback(f,d);
                Send(f,13);
                if(mode=="sg"){
                    var stats=(GlideStats)typeof(Trainer).GetField("stats",flags).GetValue(f);
                    Send(f,32);Send(f,17);Send(f,17,true);Send(f,32,true);
                    Check(stats.Samples==1,"real Ctrl + Space messages");
                    CheckGlideClock(f,stats,flags);
                    for(int i=-3;i<=19;i++)for(int j=0;j<Math.Max(0,23-Math.Abs(6-i)*3);j++){
                        stats.Press(i>=0,800);stats.Press(i<0,800+Math.Abs(i));stats.Release();
                    }
                }else{
                    Send(f,68);Check(d.State==Phase.Ready&&d.Current==2,"input");
                    if(mode=="free"){
                        var wheel=Message.Create(f.Handle,522,(IntPtr)(-120<<16),IntPtr.Zero);
                        Check(f.PreFilterMessage(ref wheel)&&d.State==Phase.Live&&d.Current==2,"wheel start");
                    }
                    long t=d.Epoch;d.Keys(t+140,9);d.Keys(t+270,13);
                    if(mode!="turn"){Check(d.Mode==Practice.Free,"old link redirected");d.Keys(t+380,5);d.Keys(t+480,4);d.Keys(t+500,6);d.Forward(t+550);d.Keys(t+610,4);}
                }
                Shot(f,mode);
                if(mode=="turn"){
                    d.Cancel(true);d.Series=true;d.Speed=5;
                    Repeats(d,2,-1);Shot(f,"repeats");d.Cancel(true);
                    d.Begin(2000,2,-1);d.Keys(2420,8);Shot(f,"prepare");
                    d.Keys(3000,9);Shot(f,"zero");d.Keys(3150,13);d.Keys(3200,5);d.Keys(3250,4);d.Keys(3300,6);
                    Shot(f,"front");d.Keys(3480,4);Check(d.Wins==1,"front");
                    d.Begin(4000,6,-1);d.Keys(4400,4);d.Keys(5000,6);d.Keys(5150,14);d.Keys(5200,10);d.Tick(5300);
                    Shot(f,"back");d.Keys(5400,8);Check(d.Wins==2,"back");
                    d.Begin(6000,2,-1);d.Keys(6600,8);d.Keys(7000,4);
                    Check(d.Worst==2,"guided angle");Shot(f,"warning");
                }
                Send(f,82);System.Threading.Thread.Sleep(825);Application.DoEvents();
                Check(d.Attempts==0&&d.State==Phase.Idle,"R reset");Send(f,82,true);
                f.Close();
            }
        }
        Console.WriteLine("OK native trainer view, modes, legacy links, keyboard inputs and reset");
    }
}
