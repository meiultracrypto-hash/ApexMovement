namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.Drawing;
    using System.Drawing.Drawing2D;

    public sealed partial class Trainer
    {
        private Bitmap atlas;
        private bool finishAnimation;
        private void Sprite(int sx,int sy,int sw,int sh,float x,float y,float w,float h){
            if(atlas==null){
                using(var stream=typeof(Trainer).Assembly.GetManifestResourceStream("Movement.Guide.png"))
                using(var source=new Bitmap(stream))atlas=new Bitmap(source);
            }
            g.DrawImage(atlas,new Rectangle(Px(x),Px(y),Px(w),Px(h)),sx,sy,sw,sh,GraphicsUnit.Pixel);
        }
        private static float Ease(float progress){
            float t=Math.Max(0,Math.Min(1,progress));return t*t*(3-2*t);
        }

        private void Card(float x,float y,float w,float h,float radius,Color fill,Color edge){
            float size=radius*2*scale;
            using(var path=new GraphicsPath()){
                path.AddArc(x*scale,y*scale,size,size,180,90);
                path.AddArc((x+w)*scale-size,y*scale,size,size,270,90);
                path.AddArc((x+w)*scale-size,(y+h)*scale-size,size,size,0,90);
                path.AddArc(x*scale,(y+h)*scale-size,size,size,90,90);
                path.CloseFigure();
                using(var brush=new SolidBrush(fill))g.FillPath(brush,path);
                if(edge.A!=0)using(var pen=new Pen(edge,scale))g.DrawPath(pen,path);
            }
        }
        private void Arrow(float x,float y,float r,int sign,Color c){
            Line(x,y-sign*r,x,y+sign*r,c,3);
            Line(x-r*.72f,y+sign*r*.23f,x,y+sign*r,c,3);
            Line(x+r*.72f,y+sign*r*.23f,x,y+sign*r,c,3);
        }
        private void KeyboardIcon(float x,float y,Color c){
            Card(x-10,y-7,20,14,2,Color.Transparent,c);
            for(int i=-1;i<=1;i++)Dot(x+5*i,y-2,1,c);
            Line(x-5,y+3,x+5,y+3,c,1.5f);
        }
        private void PlaybackButton(int x,int width,Preview mode){
            bool selected=preview==mode;
            Color c=Busy?C(0x65768c):selected?green:ink;
            Card(x,83,width,36,7,selected?C(0x163c3c):panel,selected?green:line);
            if(selected)Box(x+14,96,10,10,c);
            else if(mode==Preview.Once){
                using(var b=new SolidBrush(c))g.FillPolygon(b,new[]{
                    new Point(Px(x+14),Px(94)),new Point(Px(x+25),Px(101)),new Point(Px(x+14),Px(108))});
            }else{
                using(var pen=new Pen(c,1.5f*scale))g.DrawArc(pen,Px(x+12),Px(94),Px(14),Px(14),-60,300);
                Line(x+15,94,x+15,99,c,1.5f);Line(x+15,99,x+20,99,c,1.5f);
            }
            string label=mode==Preview.Once?(selected?Ui.T("Stop demo","停止示范"):Ui.T("Play demo","播放示范")):(selected?Ui.T("Stop loop","停止循环"):Ui.T("Loop demo","循环播放"));
            Txt(label,x+30,101,width-36,14,c,true,true);
        }
        private void Header(long now){
            Box(0,0,1080,75,panel);
            if(SG)Txt(Ui.T("SG   Training","SG   训练场"),25,38,126,18,ink,true);
            else{
                Line(24,51,39,23,green,7);Line(39,23,54,51,green,7);
                Dot(39,46,4,blue);
                Txt("APEX",66,29,54,17,ink,true);Txt("MOVEMENT",115,29,119,17,green,true);
                Txt(Ui.T("L U R C H  Training","L U R C H  训练场"),67,50,141,11,muted,true);
                string[] titles={Ui.T("Success rate","成功率"),Ui.T("Attempts","尝试"),Ui.T("Successes","成功"),Ui.T("Streak","当前连跳"),Ui.T("Best streak","最长连跳")};
                string[] counts={d.Attempts==0?"—":(100.0*d.Wins/d.Attempts).ToString("0.#")+"%",d.Attempts.ToString(),d.Wins.ToString(),
                    d.Series?d.Streak.ToString():"—",d.Best.ToString()};
                for(int i=0;i<5;i++){
                    int x=238+134*i;Box(x,16,1,43,line);
                    Txt(titles[i],x+24,22,108,13,muted);
                    Txt(counts[i],x+23,48,110,23,i==0?green:ink,true);
                }
            }
            Txt(now-resetDone<1000?Ui.T("Reset","已清零"):Ui.T("Hold R to reset","长按  R  清零"),919,35,147,14,muted,true,true);
            if(resetAt>=0)Box(937,55,110*Math.Min(1,(now-resetAt)/800f),3,green);
            Line(22,126,1058,126,line);
            for(int i=0;i<3;i++){
                int x=22+144*i;bool active=i==(int)d.Mode;
                Color color=active?green:muted;
                if(active){Box(x,76,138,49,C(0x11252c));Box(x,124,138,3,green);}
                int cx=x+26;
                if(i==0)KeyboardIcon(cx,101,color);
                else if(i==1){
                    using(var pen=new Pen(color,scale*1.5f))g.DrawEllipse(pen,Px(cx-9),Px(92),Px(18),Px(18));
                    Line(cx-4,105,cx+4,97,color,2.5f);
                }else for(int y=95;y<=101;y+=6){
                    Line(cx-7,y+6,cx,y,color,2);Line(cx,y,cx+7,y+6,color,2);
                }
                Txt(new[]{Ui.T("Left hand","左手训练"),Ui.T("Free practice","自由训练"),"Superglide"}[i],x+46,101,102,i==1 && !Ui.Chinese?13:15,color,true);
            }
            if(SG)return;
            if(!Free){PlaybackButton(789,122,Preview.Once);PlaybackButton(923,134,Preview.Loop);}
            Color bg=C(0x202d3c);
            Card(22,141,Ui.Chinese?182:241,38,6,bg,line);
            Txt(Free?Ui.T("Any direction","不限方向"):Route(d.Start,d.Step),30,160,Ui.Chinese?146:213,Ui.Chinese?15:13,Free?muted:ink,true);
            if(!Free){int x=Ui.Chinese?183:248;Line(x-6,157,x,163,muted,2);Line(x,163,x+6,157,muted,2);}
            Txt(Ui.T("Prep time","准备时间"),275,160,79,14,muted);
            Card(356,141,99,38,6,bg,line);Txt(Ui.T("s","秒"),432,160,23,13,muted);
            Txt(Ui.T("Speed","慢放倍率"),528,160,85,14,muted);
            Box(616,158,198,4,line);Box(616,158,22*(d.Speed-1),4,green);
            Dot(616+22*(d.Speed-1),160,10,Color.FromArgb(45,green));
            Dot(616+22*(d.Speed-1),160,6,ink);
            Txt((d.Speed/10.0).ToString("0.0")+"×",834,160,65,16,green,true);
            Txt(Ui.T("Chains","序列训练"),931,160,83,14,muted);
            Card(1014,150,39,20,10,d.Series?C(0x1c655d):line,Color.Transparent);
            Dot(d.Series?1043:1024,160,7,d.Series?green:muted);
        }
        private void Cap(int key,string letter,int x,int y,int t){
            float depth=0;
            foreach(var cue in d.Plan.Cues){
                if(Math.Abs(cue.Key)!=key)continue;
                int when=cue.Due<0?-50:cue.Due;
                float travel=Ease((t-when+16)/16f);
                depth+=cue.Key>0?travel:-travel;
                if(cue.Tap)depth-=Ease((t-when-38)/16f);
            }
            int i=(int)Math.Round(depth*11);
            Sprite(i%6*192,i/6*192,192,192,x-42,y,84,84);
            Txt(letter,x-41,y+34+7*depth,82,24,dark,true,true);
        }
        private void MouseGuide(int t){
            var plan=d.Plan;
            // Hold the last downstroke frame. Only an upward stroke unwinds the wheel.
            float travel=t<plan.DownEnd?Ease(t/(float)plan.DownEnd):
                t<plan.UpStart?1:Ease((plan.UpEnd-t)/(float)(plan.UpEnd-plan.UpStart));
            int i=(int)Math.Round(48*travel);
            Sprite(0,384,480,416,752,195,240,208);
            Sprite(480+i%7*88,384+i/7*208,88,208,850,222,44,104);
            for(int n=0;n<2;n++){
                bool active=n==0?t>=plan.UpStart&&t<plan.UpEnd:t>=0&&t<plan.DownEnd;
                int y=261+n*80;
                Card(972,y-31,56,62,8,active?C(0x143734):dark,active?C(0x339788):Color.Transparent);
                Arrow(1000,y,13,n==0?-1:1,active?green:muted);
            }
        }
        private void LiveGrid(){
            const int cx=115,cy=512,r=57;
            Card(22,418,343,188,10,panel,line);
            using(var p=new Pen(line,scale))g.DrawEllipse(p,Px(cx-r),Px(cy-r),Px(2*r),Px(2*r));
            using(var p=new Pen(line,scale){DashStyle=DashStyle.Dash})g.DrawEllipse(p,Px(cx-29),Px(cy-29),Px(58),Px(58));
            for(int k=0;k<8;k++){
                float x=(float)Math.Sin(k*Math.PI/4),y=-(float)Math.Cos(k*Math.PI/4);
                Line(cx,cy,cx+65*x,cy+65*y,line);
                int width=Ui.Chinese || k==2 || k==6 ? 42 : 72;
                Txt(NameOf(k),cx+80*x-width/2,cy+79*y,width,Ui.Chinese?12:11,d.Current==k?green:muted,true,true);
            }
            int last=-1,worst=0;
            // Returning over an arc must not erase the earlier pass.
            int[] passes=new int[8];
            foreach(int k in d.Trail){
                if(last>=0){
                    int gap=Drill.Gap(last,k);worst=Math.Max(worst,gap);
                    int sweep=((k-last+8)%8>4?-1:1)*gap*45;
                    int lane=gap==1?Math.Min(3,passes[sweep>0?last:k]++):0;
                    int radius=r-lane*7;
                    using(var pen=new Pen(gap==1?green:gap==2?yellow:red,scale*(lane==0?4:2)){StartCap=LineCap.Round,EndCap=LineCap.Round})
                        g.DrawArc(pen,Px(cx-radius),Px(cy-radius),Px(2*radius),Px(2*radius),last*45-90,sweep);
                    if(lane>0){
                        double mid=(last*45+sweep*.5)*Math.PI/180;
                        float u=(float)Math.Sin(mid),v=-(float)Math.Cos(mid);
                        float x=cx+radius*u,y=cy+radius*v,sign=Math.Sign(sweep);
                        for(int n=-1;n<=1;n+=2)
                            Line(x-3*sign*v,y+3*sign*u,x+3*sign*v+n*3*u,y-3*sign*u+n*3*v,green,1.5f);
                    }
                }
                last=k;
            }
            if(d.Current>=0){
                float x=cx+r*(float)Math.Sin(d.Current*Math.PI/4),y=cy-r*(float)Math.Cos(d.Current*Math.PI/4);
                Color c=d.Warning==2?red:d.Warning==1?yellow:green;
                Line(cx,cy,x,y,c,2);Dot(x,y,10,Color.FromArgb(60,c));Dot(x,y,5,c);
            }
            Dot(cx,cy,2.5f,ink);
            Txt(Ui.T("Your input","实际输入"),222,461,130,13,muted);
            Txt(NameOf(d.Current),221,494,135,!Ui.Chinese && d.Current>=0 && d.Current%2!=0?19:23,ink,true);
            Txt(d.Hand,222,524,132,17,green,true);
            Line(222,549,340,549,line);
            Txt(Ui.T("Max turn","最大转角"),222,570,75,13,muted);
            Txt(worst==0?"—":worst*45+"°",298,570,60,14,worst<2?green:worst==2?yellow:red,true);
        }
        // Cues[0] is held before GO. Only timed actions have positions on the track.
        private static float CuePosition(Drill.Cue[] cues,int time){
            for(int i=2;i<cues.Length;i++){
                if(time<=cues[i].Due){
                    int a=cues[i-1].Due;
                    return i-2+Math.Max(0,time-a)/(float)(cues[i].Due-a);
                }
            }
            return cues.Length-2;
        }
        private void Steps(int time,int remaining,bool idle){
            bool preparing=remaining>0;
            Card(377,418,681,188,10,panel,line);
            Line(397,441,402,441,muted,1.5f);Line(402,441,405,434,muted,1.5f);
            Line(405,434,410,447,muted,1.5f);Line(410,447,414,441,muted,1.5f);
            Txt(Ui.T("Key timing","逐键时机"),425,440,131,14,ink,true);
            Txt(Ui.T("● Early / on time","● 提前或准时"),687,440,115,12,green,true);
            Txt(Ui.T("● 45° late","● 落后 45°"),807,440,97,12,yellow,true);
            Txt(Ui.T("● ≥90° late","● 落后 90° 及以上"),911,440,140,12,red,true);
            var cues=d.Plan.Cues;
            const float left=450,right=984,w=104;
            float spacing=(right-left)/(cues.Length-2);
            float position=CuePosition(cues,time);
            int active=1+(int)position;
            for(int i=1;i<cues.Length;i++){
                var cue=cues[i];
                float x=left+spacing*(i-1)-w/2;
                int lag=time-cue.Due;
                float sink=idle?0:preparing?(i==1?Ease(1-remaining*d.Speed/200f):0):
                    Ease((lag+20)/20f)*(1-Ease(lag/24f));
                bool focus=!idle&&!preparing&&i==active&&lag<50;
                int grade=Showing||idle||preparing?0:d.Plan.Grade(i,d.Elapsed);
                Color c=grade==1?green:grade==2?yellow:grade==3?red:muted;
                bool filled=focus&&(grade>0||Showing);
                Card(x,464,w,59,7,filled?(Showing?blue:c):grade==0?dark:grade==1?C(0x122d30):grade==2?C(0x3a3022):C(0x3c222c),
                    focus?ink:grade==0?line:Color.FromArgb(100,c));
                Txt(cue.Text,x,482+sink*5,w,20,filled?dark:c,true,true);
                Txt(cue.Verb,x,509,w,12,filled?dark:muted,false,true);
                if(i>1)Txt("→",x-spacing+w,493,spacing-w,17,C(0x7490ae),true,true);
            }
            Color accent=idle?muted:preparing||Showing?blue:time<=200?green:yellow;
            float head=left+spacing*position;
            Box(left,549,right-left,5,line);
            Box(left,549,head-left,5,accent);
            for(int i=1;i<cues.Length;i++){
                float x=left+spacing*(i-1);
                Dot(x,551.5f,4,x<=head?accent:muted);
            }
            Dot(head,551,11,Color.FromArgb(40,accent));Dot(head,551,7,accent);Dot(head,551,4,ink);
            string status=idle?Ui.T("Pre-hold ","预按 ")+cues[0].Letter+Ui.T("   ·   At jump, ","   ·   起跳时")+cues[1].Verb+" "+cues[1].Letter:
                preparing?Ui.T("Preview","节奏预演"):time>=Drill.Duration?Ui.T("Complete","本轮结束"):time<=200?Ui.T("Full strength","满强度"):Ui.T("Decay","衰减");
            Txt(status,380,576,675,13,accent,true,true);
        }
        private void GuideClock(int t,bool readyNow,bool idle,bool finished){
            Card(377,191,326,215,10,C(0x132730),line);
            bool fail=!Showing&&d.State==Phase.Fail,pass=!Showing&&d.State==Phase.Pass;
            string head=idle?Ui.T("Ready","待开始"):readyNow?(Showing?Ui.T("Get ready","示范准备"):Ui.T("Prepare","准备")):Showing?Ui.T("Demo","示范"):fail?Ui.T("Missed","未通过"):pass&&finished?Ui.T("Complete","本跳完成"):t<45?"GO":Ui.T("Training","训练中");
            Color color=readyNow||Showing||idle?blue:fail?red:green;
            Dot(540-head.Length*7-11,231,3,color);Txt(head,473,230,134,head=="GO"?20:14,color,true,true);
            var cues=d.Plan.Cues;
            int i=0;
            if(!idle&&!readyNow)while(i+1<cues.Length&&cues[i+1].Due<=t)i++;
            string side=cues[2].Letter;
            string action=cues[i].Verb+" "+cues[i].Letter;
            string hint=i+1<cues.Length?Ui.T("Next   ","接下来   ")+cues[i+1].Verb+" "+cues[i+1].Letter:Ui.T("Hold ","保持 ")+side;
            if(idle)hint=Ui.T("At jump, press ","起跳时按下 ")+cues[1].Letter;
            else if(readyNow)hint=Showing?Ui.T("At jump, press ","起跳时按下 ")+cues[1].Letter:
                d.Current==d.Start?Ui.T("Held   ·   At jump, press ","已预按   ·   起跳时按下 ")+cues[1].Letter:Ui.T("Pre-hold ","准备时按住 ")+cues[0].Letter;
            else if(fail){action=Ui.T("Retry","再试一次");hint=d.Fault;}
            else if(pass&&finished){action=Ui.T("Success","换向成功");hint=d.Series?Label(0)+Ui.T("   Next jump","   继续下一跳"):Ui.T("Enter   Retry","Enter   再练一次");}
            else if(t>=245 || d.Plan.IsFront&&t>=200){
                action=Ui.T("Hold ","保持 ")+side;
                hint=Showing?Ui.T("Enter   Start","Enter   开始训练"):d.Fault!=""?d.Fault:d.Plan.Next==null?Ui.T("Hold final direction","保持终点方向"):Ui.T("Next   ","待完成   ")+d.Plan.Next.Verb+" "+d.Plan.Next.Letter;
            }else if(!d.Plan.IsFront&&t>=150&&t<200){
                action=Ui.T("Hold ","保持 ")+side+"S";hint=Ui.T("Next   Release S","接下来   松开 S");
            }
            Txt(action,382,291,316,action.Length>6?32:39,ink,true,true);
            Line(435,330,646,330,line);
            Txt(hint,380,362,320,15,fail?color:muted,false,true);
        }
        private void GuideFooter(){
            int full=d.TotalFull+(Busy?d.Full:0),decay=d.TotalDecay+(Busy?d.Decay:0),total=full+decay;
            Txt(Ui.T("This jump","本跳换向"),21,628,85,13,ink,true);
            Txt(Ui.T("Full   ","满强度   ")+Share(d.Full,d.Full+d.Decay),112,628,182,13,green);
            Txt(Ui.T("Decay   ","衰减   ")+Share(d.Decay,d.Full+d.Decay),300,628,172,13,yellow);
            Txt(Ui.T("Total  ","累计  ")+total+Ui.T(""," 次"),536,628,118,13,muted);
            Box(655,626,144,4,total==0?line:yellow);if(total>0)Box(655,626,144f*full/total,4,green);
            Txt(Ui.T("Full  ","满强度  ")+(total==0?"—":(full*100.0/total).ToString("0.#")+"%"),821,628,122,13,green);
            Txt(Ui.T("Decay  ","衰减  ")+(total==0?"—":(decay*100.0/total).ToString("0.#")+"%"),954,628,105,13,yellow);
            Line(22,649,1058,649,line);
            Txt(Ui.T("Enter   Start / Retry           Esc   Stop / Exit           ","Enter   开始 / 重试           Esc   中止 / 退出           ")+Label(0)+Ui.T("   Next in chain","   序列下一跳"),22,678,819,13,muted);
            Card(891,658,165,40,7,Busy?C(0x1d2d40):green,line);
            Txt(Busy?Ui.T("Stop","中止训练"):d.State==Phase.Idle?Ui.T("Start    ↵","开始训练    ↵"):Ui.T("Retry    ↵","重新训练    ↵"),891,678,165,16,Busy?ink:dark,true,true);
        }
        private void DrawGuide(long now){
            bool idle=!Showing&&d.State==Phase.Idle,pass=!Showing&&d.State==Phase.Pass;
            int simulated=Showing?PreviewTime(now):0;
            int remaining=Showing?Math.Max(0,-simulated):d.State==Phase.Ready?d.Remaining:0;
            int prep=Showing?previewPrep:d.Prep;
            int t=remaining>0?(prep-remaining)*d.Speed/10%Drill.Duration:Showing?simulated:idle?0:
                pass?Math.Max(d.Elapsed,(int)Math.Min(Drill.Duration,(now-d.Epoch)*d.Speed/10)):d.Elapsed;
            finishAnimation=pass&&t<Drill.Duration;
            Card(22,191,343,215,10,panel,line);
            Card(715,191,343,215,10,panel,line);
            KeyboardIcon(49,213,muted);Txt(Ui.T("Key demo","键盘示范"),68,213,112,14,ink,true);
            Txt(Ui.T("Rhythm","标准节奏"),294,213,70,12,muted);
            var old=g.InterpolationMode;g.InterpolationMode=InterpolationMode.HighQualityBilinear;
            int phase=idle?-100:remaining>0?-Math.Max(1,Math.Min(20,remaining*d.Speed/10)):t;
            Cap(1,"W",181,226,phase);Cap(4,"A",113,308,phase);Cap(2,"S",194,308,phase);Cap(8,"D",275,308,phase);
            MouseGuide(phase);g.InterpolationMode=old;
            GuideClock(t,remaining>0,idle,t>=Drill.Duration);
            LiveGrid();Steps(t,remaining,idle);GuideFooter();
        }
    }
}
