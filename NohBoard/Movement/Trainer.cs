namespace ThoNohT.NohBoard.Movement
{
    using Microsoft.Win32;
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Windows.Forms;

    public sealed partial class Trainer : Form, IMessageFilter
    {
        private const string Scheme=@"Software\Classes\apexmovement";
        internal static string RegisterLink()
        {
            try{
                string command="\""+Application.ExecutablePath+"\" \"%1\"";
                using(var k=Registry.CurrentUser.CreateSubKey(Scheme)){
                    if(k.GetValue("")!=null && (string)k.GetValue("")!="URL:ApexMovement Training")
                        return Ui.T("Another app already handles apexmovement links","apexmovement 链接已被其他程序使用");
                    k.SetValue("","URL:ApexMovement Training");
                    k.SetValue("URL Protocol","");
                    using(var c=k.CreateSubKey(@"shell\open\command"))c.SetValue("",command);
                }
                return "";
            }catch(Exception e){return e.Message;}
        }
        public static Trainer FromLink(string link)
        {
            var m=Regex.Match(link,@"\Aapexmovement://train/(turn|release|free|sg)/([0-7])/(cw|ccw)/?\z");
            if(!m.Success)return null;
            return new Trainer(m.Groups[1].Value=="turn"?Practice.Turn:m.Groups[1].Value=="sg"?Practice.Glide:Practice.Free,
                               int.Parse(m.Groups[2].Value),m.Groups[3].Value=="cw"?1:-1);
        }
        private readonly Drill[] sessions={new Drill{Mode=Practice.Turn},new Drill{Mode=Practice.Free},new Drill{Mode=Practice.Glide}};
        private Drill d;
        private readonly Bindings bindings=Bindings.Load();
        private readonly HashSet<int> down=new HashSet<int>();
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private readonly Timer timer=new Timer{Interval=15};
        private readonly Dictionary<int,Font> fonts=new Dictionary<int,Font>();
        private readonly NumericUpDown ready=new NumericUpDown{Minimum=0,Maximum=2,DecimalPlaces=1,Increment=0.1m,Value=1,BorderStyle=BorderStyle.None,
            BackColor=Color.FromArgb(32,45,60),ForeColor=Color.White,TextAlign=HorizontalAlignment.Center};
        private readonly ContextMenuStrip routes=new ContextMenuStrip();
        private int start,step;
        private long resetAt=-1,resetDone=-5000;
        private bool dragging;
        private long lastWheelJump=-1000;
        private float scale;
        private bool Busy {get{return d.State==Phase.Live||d.State==Phase.Ready;}}
        private bool Free {get{return d.Mode==Practice.Free;}}
        private static string NameOf(int i){return i<0?"—":Drill.Names[i];}
        private string Label(int role){
            return string.Join("/",bindings.codes.Skip(role*2).Take(2).Where(c=>c>0).Select(Bindings.Display));
        }
        private string Route(int a,int b){return Drill.Title(a,(a+2*b+8)%8==0);}
        public Trainer(Practice mode=Practice.Turn,int origin=2,int sign=-1)
        {
            Icon = Icon.ExtractAssociatedIcon(typeof(Trainer).Assembly.Location);
            Text=Ui.T("ApexMovement   /   Training","ApexMovement   /   训练场");StartPosition=FormStartPosition.CenterScreen;
            AutoScaleMode=AutoScaleMode.None;BackColor=Color.FromArgb(12,18,27);
            DoubleBuffered=true;MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedSingle;
            var r=Screen.FromPoint(Cursor.Position).WorkingArea;
            scale=Math.Min(1.18f,Math.Min((r.Width-28)/1080f,(r.Height-56)/712f));
            ClientSize=new Size(Px(1080),Px(712));
            Controls.Add(ready);Controls.Add(fps);
            fps.Font=Type(16,true);fps.SetBounds(Px(85),Px(149),Px(92),Px(26));
            fps.Value=bindings.sgFps;
            fps.ValueChanged+=(s,e)=>Invalidate();
            ready.Font=Type(16,true);ready.SetBounds(Px(365),Px(149),Px(64),Px(26));
            foreach(bool front in new[]{true,false})foreach(int side in new[]{2,6}){
                int a=side,b=(side==2)==front?-1:1;
                routes.Items.Add(Route(a,b),null,(s,e)=>SetRoute(a,b));
            }
            d=sessions[(int)mode];SelectControls();
            SetRoute(origin>=4&&origin<=7?6:2,sign);
            timer.Tick+=(s,e)=>Frame();
            FormClosing+=(s,e)=>{if(SG)SaveGlideSettings();};
            Shown+=(s,e)=>{ActiveControl=null;Application.AddMessageFilter(this);timer.Start();};
            Deactivate+=(s,e)=>{if(SG)SwitchGlide(false);dragging=false;resetAt=-1;down.Clear();
                if(Busy||d.State==Phase.Pass&&d.Series)StopRound();else d.Keys(clock.ElapsedMilliseconds,0);};
            ready.Enter+=(s,e)=>{down.Clear();resetAt=-1;d.Keys(clock.ElapsedMilliseconds,0);};
        }
        protected override void Dispose(bool disposing){
            if(disposing){
                Application.RemoveMessageFilter(this);timer.Dispose();routes.Dispose();if(atlas!=null)atlas.Dispose();
                foreach(var f in fonts.Values)f.Dispose();
            }
            base.Dispose(disposing);
        }
        private enum Preview { Off, Once, Loop }
        private Preview preview;
        private long previewEpoch;
        private int previewPrep;
        private bool Showing {get{return preview!=Preview.Off;}}
        private void EndPreview(){
            preview=Preview.Off;
            finishAnimation=false;
            Invalidate();
        }
        private void TogglePreview(Preview mode){
            if(Busy||Free||SG)return;
            if(preview==mode){EndPreview();return;}
            preview=mode;
            previewPrep=(int)(1000*ready.Value);
            previewEpoch=clock.ElapsedMilliseconds;
            finishAnimation=false;
            Invalidate();
        }
        // Preview uses the same real-time preparation and scaled drill clock without touching Drill.
        private int PreviewTime(long now){
            long duration=(Drill.Duration*10+d.Speed-1)/d.Speed;
            long cycle=previewPrep+duration;
            long ms=Math.Max(0,now-previewEpoch);
            if(preview==Preview.Loop)ms%=cycle;
            if(ms<previewPrep)return (int)ms-previewPrep;
            return (int)Math.Min(Drill.Duration,(ms-previewPrep)*d.Speed/10);
        }
        private void SetRoute(int i,int j){
            start=i;step=j;StopRound();
        }
        private void StopRound(){
            EndPreview();d.Start=start;d.Step=step;d.Cancel();down.Clear();resetAt=-1;ready.Enabled=true;Invalidate();
        }
        private void Frame(){
            long t=clock.ElapsedMilliseconds;
            if(resetAt>=0&&t-resetAt>=800){
                if(SG){stats.Clear();resetAt=-1;down.Clear();}
                else {StopRound();foreach(var session in sessions)session.Cancel(true);}
                resetDone=t;
            }
            if(preview==Preview.Once&&PreviewTime(t)>=Drill.Duration)EndPreview();
            bool live=Busy;
            if(live){d.Tick(t);ready.Enabled=!Busy;}
            if(live||resetAt>=0||t-resetDone<1100)Invalidate();
            else if(!Free&&!SG&&WindowState!=FormWindowState.Minimized&&
                (Showing||finishAnimation))
                Invalidate(new Rectangle(Px(19),Px(188),Px(1042),Px(421)));
        }
        private void Run(){
            EndPreview();ActiveControl=null;
            d.Prep=(int)(1000*ready.Value);ready.Enabled=false;
            d.Begin(clock.ElapsedMilliseconds,start,step);Invalidate();
        }
        private int Mask(){
            int n=0;
            for(int i=0;i<4;i++)
                if(down.Contains(bindings.codes[6+i*2])||down.Contains(bindings.codes[7+i*2]))n|=1<<i;
            return n;
        }
        private bool Input(int code,bool press,bool pulse,long t){
            if(code==82){
                if(press&&resetAt<0){resetAt=t;resetDone=-5000;}
                if(!press){resetAt=-1;Invalidate();}
            }
            int i=Array.IndexOf(bindings.codes,code);
            if(SG)return code==82||GlideInput(code,press,pulse,t);
            if(i<0||i>=14||i/2==2)return code==82;
            if(!pulse && !(press?down.Add(code):down.Remove(code)))return true;
            if(Showing&&i/2<2)return true;
            if(i/2==0 && press){
                if(!pulse||t-lastWheelJump>65){
                    if(Free && (d.State==Phase.Ready || d.State==Phase.Idle ||
                                d.State==Phase.Fail || (d.State==Phase.Pass&&!d.Series))){
                        d.Prep=0;d.Begin(t,start,step);
                    }else d.Jump(t);
                }
                if(pulse)lastWheelJump=t;
            }
            else if(i/2==1){if(press)d.Forward(t);}
            else d.Keys(t,Mask());
            ready.Enabled=!Busy;Invalidate();return true;
        }
        public bool PreFilterMessage(ref Message m)
        {
            // Use the same event-receipt convention as the recorder, independent of redraws.
            long t=clock.ElapsedMilliseconds;
            if(!ContainsFocus || routes.Visible || IsDisposed)return false;
            int msg=m.Msg,key=(int)m.WParam.ToInt64();
            if(msg==256||msg==257||msg==260||msg==261){
                bool press=msg==256||msg==260;
                if(press&&(m.LParam.ToInt64()&0x40000000)!=0)return key==13||key==82||down.Contains(key);
                if((ready.ContainsFocus||fps.ContainsFocus) && d.State!=Phase.Pass && key!=13 && key!=27 && key!=82)return false;
                if(SG && press && key==13){ActiveControl=null;SwitchGlide(!collecting);return true;}
                if(SG && press && key==27 && collecting){SwitchGlide(false);return true;}
                if(key==27&&press){if(Showing)EndPreview();else if(Busy||d.Series&&d.State==Phase.Pass)StopRound();else Close();return true;}
                if(key==13&&press){if(!Busy)Run();return true;}
                return Input(Bindings.VirtualKey(key,(int)(m.LParam.ToInt64()>>16)&255,(m.LParam.ToInt64()&0x1000000)!=0),press,false,t);
            }
            if(msg==522){
                if((ready.ContainsFocus||fps.ContainsFocus)&&!Busy&&d.State!=Phase.Pass)return false;
                int delta=(short)(key>>16);
                for(int i=0;i<Math.Abs(delta);i+=120)Input(delta>0?Bindings.Up:Bindings.Down,true,true,t);
                return true;
            }
            if(msg==513||msg==514||msg==516||msg==517||msg==519||msg==520||msg==523||msg==524){
                int code=msg<=514?1:msg<=517?2:msg<=520?4:(key>>16)==1?5:6;
                bool press=msg==513||msg==516||msg==519||msg==523;
                var pt=PointToClient(Cursor.Position);
                if(press && (pt.Y<Px(190)||pt.Y>Px(SG||Free?628:606)))return false;
                if(!press&&!down.Contains(code))return false;
                return Input(code,press,false,t);
            }
            return false;
        }
        private void SetSpeed(float x){
            int speed=Math.Max(1,Math.Min(10,1+(int)Math.Round((x-616)/22)));
            if(Showing&&speed!=d.Speed){
                long now=clock.ElapsedMilliseconds;
                int pos=PreviewTime(now);
                previewEpoch=now-previewPrep-(pos<0?pos:(pos*10+speed-1)/speed);
            }
            d.Speed=speed;Invalidate();
        }
        protected override void OnMouseMove(MouseEventArgs e){
            base.OnMouseMove(e);if(dragging&&!Busy)SetSpeed(e.X/scale);
        }
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);dragging=false;}
        protected override void OnMouseDown(MouseEventArgs e){
            base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
            ActiveControl=null;
            float x=e.X/scale,y=e.Y/scale;
            if(y>=658&&y<=698&&x>=(!SG&&!Free?891:814)&&x<=1056){if(SG)SwitchGlide(!collecting);else if(Busy)StopRound();else Run();return;}
            if(Busy)return;
            if(!SG&&!Free&&y>=83&&y<=119){
                if(x>=789&&x<=911){TogglePreview(Preview.Once);return;}
                if(x>=923&&x<=1057){TogglePreview(Preview.Loop);return;}
            }
            if(SG&&!collecting&&y>=139&&y<=181&&x>=450&&x<=1056){
                EditGlide(x<748?0:1);return;
            }
            if(!SG&&y>=139&&y<=181){
                if(x>=22&&x<=(Ui.Chinese?204:263)&&!Free)routes.Show(this,Px(22),Px(181));
                else if(x>=603&&x<=827){dragging=true;SetSpeed(x);}
                else if(x>=914&&x<=1059){d.Series=!d.Series;StopRound();}
            }
            if(y>=76&&y<=127&&x>=22&&x<454){
                var mode=(Practice)((int)((x-22)/144));
                if(d.Mode!=mode){
                    if(SG){SwitchGlide(false);SaveGlideSettings();}
                    var previous=d;d=sessions[(int)mode];SelectControls();
                    d.Series=previous.Series;d.Speed=previous.Speed;dragging=false;StopRound();
                }
            }
            Invalidate();
        }

        private static Color C(int rgb){return Color.FromArgb(255,Color.FromArgb(rgb));}
        private static readonly Color panel=C(0x141f2d),ink=C(0xf1f6fd),muted=C(0x99afc6),line=C(0x304357),
            green=C(0x47ecc2),blue=C(0x76acff),yellow=C(0xffca65),red=C(0xff716b),dark=C(0x0c121b);
        private Graphics g;
        private int Px(float a){return (int)Math.Round(a*scale);}
        private Font Type(int n,bool bold){
            int id=bold?-n:n;Font f;
            if(!fonts.TryGetValue(id,out f))fonts[id]=f=new Font("Microsoft YaHei UI",n*scale,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            return f;
        }
        private void Txt(string text,float x,float y,float w,int n,Color color,bool bold=false,bool center=false){
            using(var b=new SolidBrush(color))using(var fmt=new StringFormat{Alignment=center?StringAlignment.Center:StringAlignment.Near,
                LineAlignment=StringAlignment.Center,FormatFlags=StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter}){
                g.DrawString(text,Type(n,bold),b,new RectangleF(x*scale,(y-n)*scale,w*scale,2*n*scale),fmt);
            }
        }
        private void Box(float x,float y,float w,float h,Color c){
            using(var b=new SolidBrush(c))g.FillRectangle(b,x*scale,y*scale,w*scale,h*scale);
        }
        private void Dot(float x,float y,float r,Color c){
            using(var b=new SolidBrush(c))g.FillEllipse(b,(x-r)*scale,(y-r)*scale,2*r*scale,2*r*scale);
        }
        private void Line(float x,float y,float u,float v,Color c,float width=1){
            using(var p=new Pen(c,scale*width))g.DrawLine(p,x*scale,y*scale,u*scale,v*scale);
        }
        private const int X=252,Y=419;
        private PointF P(double sector,double radius){
            double a=sector*Math.PI/4;
            return new PointF((float)(X+Math.Sin(a)*radius),(float)(Y-Math.Cos(a)*radius));
        }
        private void Arc(double from,double to,int radius,Color color,float width){
            if(from==to)return;
            using(var p=new Pen(color,scale*width){StartCap=LineCap.Round,EndCap=LineCap.Round})
                g.DrawArc(p,(X-radius)*scale,(Y-radius)*scale,2*radius*scale,2*radius*scale,(float)(from*45-90),(float)((to-from)*45));
        }
        private void Grid(Color actual){
            Box(24,214,456,410,panel);
            bool readyNow=d.State==Phase.Ready, live=d.State==Phase.Live;
            Arc(0,8,108,line,1);
            for(int k=0;k<8;k++){
                var u=P(k,149);Line(X,Y,u.X,u.Y,line);
                var v=P(k,172);Txt(NameOf(k),v.X-52,v.Y,104,Ui.Chinese?16:14,d.Current==k?actual:ink,true,true);
            }
            int prev=-1;
            foreach(int i in d.Trail){
                if(prev>=0){
                    var a=P(prev,108);var b=P(i,108);int gap=Drill.Gap(prev,i);
                    if(gap==1)Arc(prev,prev+((i-prev+8)%8==1?1:-1),108,green,4);
                    else Line(a.X,a.Y,b.X,b.Y,gap==2?yellow:red,4);
                }
                var pt=P(i,108);Dot(pt.X,pt.Y,4,green);prev=i;
            }
            if(d.Current>=0){
                var p=P(d.Current,108);
                Line(X,Y,p.X,p.Y,Color.FromArgb(145,actual),2);Dot(p.X,p.Y,13,Color.FromArgb(60,actual));Dot(p.X,p.Y,7,actual);
            }
            bool go=live&&d.Elapsed<14*d.Speed;
            Dot(X,Y,48,go?green:dark);
            Txt(readyNow?d.Remaining.ToString():d.Elapsed.ToString(),X-48,Y-8,96,26,go?dark:readyNow?yellow:ink,true,true);
            Txt(readyNow?Ui.T("Prep ms","准备 ms"):go?"GO  /  ms":"ms",X-40,Y+19,80,12,go?dark:muted,true,true);
            Txt(Ui.T("Free path","自由轨迹"),38,234,94,13,muted,true);
            Txt(Ui.T("●  Input","●  输入"),397,234,80,13,green,true);
            Txt(Ui.T("●  90° turn","●  转角 90°"),38,603,123,13,yellow);
            Txt(Ui.T("●  ≥135° turn","●  转角 ≥ 135°"),365,603,114,13,red);
        }
        private void Detail(Color actual){
            Box(494,214,562,410,panel);
            bool live=d.State==Phase.Live,pass=d.State==Phase.Pass,fail=d.State==Phase.Fail;
            int angle=d.Trail.Count<2?0:45*Drill.Gap(d.Trail[d.Trail.Count-2],d.Trail.Last());
            string status=d.State==Phase.Idle?Ui.T("Ready","等待开始"):d.State==Phase.Ready?Ui.T("Pre-hold","准备 · 预输入"):pass?Ui.T("Success","成功"):fail?Ui.T("Missed","未通过"):
                d.Conflict?Ui.T("W conflict","W 输入冲突"):d.Current<0?Ui.T("Waiting","等待方向"):
                angle!=0?Ui.T("Turn ","转角 ")+angle+"°":
                d.Warning!=0 && angle>45?Ui.T("Turn ","转角 ")+angle+"°":Ui.T("Training","训练中");
            Color c=fail?(d.Worst==1?yellow:red):pass?green:actual;
            Txt(status,518,246,200,23,c,true);
            Txt(Ui.T("Now   ","当前   ")+NameOf(d.Current)+(d.Chords.Count==0?"":"  "+d.Chords.Last()),725,247,303,17,ink,true,true);
            Box(520,283,508,5,line);Box(520,283,508*d.Elapsed/400f,5,c);
            for(int i=0;i<=5;i++){
                float x=520+i*101.6f;Box(x-1,280,2,11,muted);
                Txt((i*80).ToString(),x-25,306,50,12,muted,false,true);
            }
            string trace=string.Join(" → ",d.Chords.Skip(Math.Max(0,d.Chords.Count-8)));
            if(Free){
                Txt(Ui.T("Key sequence","实际键序"),518,353,300,15,muted,true);
                Txt(trace==""?Ui.T("Start in any direction","任意方向起步"):trace,518,391,523,trace.Length>35?16:19,ink,true);
                Txt(d.Conflict?Ui.T("W and wheel forward overlap","W 与滚轮前进重叠"):d.Match!=""?d.Match:
                    (pass||live&&d.Trail.Count>=2&&d.Fault=="")?Ui.T("Valid Lurch","Lurch 正确"):d.Fault!=""?d.Fault:Ui.T("Waiting for turn","等待换向"),
                    518,459,523,24,d.Conflict||d.Fault!=""?red:pass||live?green:muted,true);
                Txt(d.Conflict?Ui.T("Valid pulses after overlap    ","重叠后有效上滚    ")+d.Pulses+" / "+Analyzer.RecoveryCount:d.Blocked>0?Ui.T("Follow-up pulses cleared the W conflict","后续有效上滚已抵消 W 冲突"):
                    Ui.T("Key order identifies rotations. Other 45° turns also count.","按真实键序识别前后旋。其他 45° 换向也可通过。"),518,518,525,15,muted);
            }
            Box(519,566,511,1,line);
            string note=fail?d.Fault:pass?(d.Series?Label(0)+Ui.T("  Next jump","  继续下一跳")+(Free?"":"   ·   "+Route(d.At(4),-d.Step)):Ui.T("Complete    ·    Enter to retry","已完成    ·    Enter 再练一次")):
                live&&d.Fault!=""?d.Fault:live?Ui.T("Make at least one 45° turn in 400 ms.","在 400 ms 内完成至少一次 45° 换向。"):Ui.T("Hold the starting direction. Use ","按住起步方向，")+Label(0)+Ui.T(" to start the timer."," 可直接起跳计时。");
            Txt(note,518,594,521,16,fail?c:pass?green:ink,true);
        }

        private static string Share(int value,int total){
            return total==0?"—":value+Ui.T("  ·  "," 次  ")+(value*100.0/total).ToString("0.#")+"%";
        }
        protected override void OnPaint(PaintEventArgs e){
            base.OnPaint(e);g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            long t=clock.ElapsedMilliseconds;
            Header(t);
            if(SG){DrawGlide();g=null;return;}
            if(!Free){DrawGuide(t);g=null;return;}
            Color actual=d.Conflict||d.Warning>=2?red:d.Warning==1?yellow:green;
            Grid(actual);Detail(actual);
            int full=d.TotalFull+(Busy?d.Full:0),decay=d.TotalDecay+(Busy?d.Decay:0);
            int count=full+decay;
            Txt(Ui.T("This jump","本跳换向"),22,649,86,14,muted,true);
            Txt(Ui.T("Full  ","满强度  ")+Share(d.Full,d.Full+d.Decay),114,649,189,15,green,true);
            Txt(Ui.T("Decay  ","衰减  ")+Share(d.Decay,d.Full+d.Decay),308,649,167,15,yellow,true);
            Txt(Ui.T("Total   ","累计   ")+count+Ui.T("    Full  "," 次    满强度  ")+Share(full,count)+Ui.T("     Decay  ","     衰减  ")+Share(decay,count),477,649,567,14,ink,true);
            Box(24,666,748,4,count==0?line:yellow);
            if(count>0)Box(24,666,748f*full/count,4,green);
            Txt(Ui.T("Enter  Start / Retry       Esc  Stop / Exit       ","Enter  开始 / 重试       Esc  中止 / 退出       ")+Label(0)+Ui.T("  Next in chain","  序列下一跳"),22,690,779,14,muted);
            Box(814,658,242,40,Busy?line:green);
            Txt(Busy?Ui.T("Stop","中止训练"):d.State==Phase.Idle?Ui.T("Start    ↵","开始训练    ↵"):Ui.T("Retry    ↵","重新训练    ↵"),814,678,242,18,Busy?ink:dark,true,true);
            g=null;
        }
    }
}
