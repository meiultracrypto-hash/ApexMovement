namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.Drawing;
    using System.Linq;
    using System.Windows.Forms;

    public sealed partial class Trainer
    {
        private readonly GlideStats stats=new GlideStats();
        private readonly NumericUpDown fps=new NumericUpDown{Minimum=30,Maximum=1000,Value=144,BorderStyle=BorderStyle.None,
            BackColor=Color.FromArgb(32,45,60),ForeColor=Color.White,TextAlign=HorizontalAlignment.Center};
        private bool collecting;
        private bool SG {get{return d.Mode==Practice.Glide;}}
        private void SelectControls(){
            fps.Visible=SG;ready.Visible=!SG;ActiveControl=null;
        }
        private void SwitchGlide(bool enabled){
            if(enabled)SaveGlideSettings();
            collecting=enabled;fps.Enabled=!enabled;stats.BreakPair();down.Clear();ActiveControl=null;Invalidate();
        }
        private bool GlideInput(int code,bool press,bool pulse,long time){
            if(!collecting || (code!=bindings.sgJump && code!=bindings.sgCrouch))return false;
            // Mouse-up filtering in PreFilterMessage needs to know which buttons we took.
            if(!pulse) {
                if(press)down.Add(code);else down.Remove(code);
            }
            stats.Edge(code==bindings.sgJump,press,pulse,unchecked((int)time));
            Invalidate();return true;
        }
        private void EditGlide(int key){
            var draft=new Bindings{sgFps=(int)fps.Value,sgJump=bindings.sgJump,sgCrouch=bindings.sgCrouch};
            using(var panel=new GlideBindingDialog(draft,key)){
                if(panel.ShowDialog(this)!=DialogResult.OK)return;
            }
            fps.Value=draft.sgFps;
            if(draft.sgJump!=bindings.sgJump || draft.sgCrouch!=bindings.sgCrouch)stats.Clear();
            SaveGlideSettings(draft);
            Invalidate();
        }
        private void SaveGlideSettings(Bindings draft=null){
            if(draft==null && bindings.sgFps==(int)fps.Value)return;
            try{
                var updated=Bindings.Load();
                if(draft!=null){updated.sgJump=draft.sgJump;updated.sgCrouch=draft.sgCrouch;}
                updated.sgFps=(int)fps.Value;updated.Save();
                bindings.sgJump=updated.sgJump;bindings.sgCrouch=updated.sgCrouch;bindings.sgFps=updated.sgFps;
            }catch(Exception ex){MessageBox.Show(this,ex.Message,Ui.T("Cannot save Superglide settings","无法保存 Superglide 设置"));}
        }
        private static string Offset(double ms){return ms.ToString("+0.##;-0.##;0");}
        private void DrawGlide(){
            int hz=(int)fps.Value,n=stats.Samples;
            double target=1000.0/hz;
            int[] modes=stats.Peaks();
            string modeText=modes.Length==0?"—":modes.Length==1?modes[0]+" ms":
                            modes.Length==2?modes[0]+" / "+modes[1]+" ms":Ui.T("Multiple peaks","多峰并列");
            string[] titles={Ui.T("Est. success","预期成功率"),Ui.T("Pairs","配对次数"),Ui.T("Peak interval","最常见间隔"),Ui.T("Median","中位间隔")};
            string[] values={n>0?stats.Expected(hz).ToString("0.0%"):"—",n.ToString(),modeText,n>0?stats.Quantile(.5)+" ms":"—"};
            for(int i=0;i<4;i++){
                int x=156+182*i;Box(x,17,1,45,line);
                Txt(titles[i],x,21,182,13,muted,false,true);
                Txt(values[i],x,50,182,values[i].Length>10?16:22,i==0?green:ink,true,true);
            }
            Box(24,139,164,42,C(0x202d3c));Txt("FPS",40,160,54,16,muted,true);
            Txt(Ui.T("Target    ","目标间隔    ")+target.ToString("0.00")+" ms",216,160,239,17,blue,true);
            Box(450,139,288,42,C(0x202d3c));Box(751,139,305,42,C(0x202d3c));
            Txt(Ui.T("Jump    ","跳跃    ")+Bindings.Display(bindings.sgJump)+(collecting?"":Ui.T("    ·    Edit","    ·    改键")),463,160,270,16,ink,true);
            Txt(Ui.T("Crouch    ","蹲下    ")+Bindings.Display(bindings.sgCrouch)+(collecting?"":Ui.T("    ·    Edit","    ·    改键")),766,160,280,16,ink,true);
            Box(24,214,663,410,panel);Box(701,214,355,410,panel);
            Txt(Ui.T("Input intervals","两键间隔分布"),48,246,280,20,ink,true);
            Txt(Ui.T("Crouch − jump   /   ms","蹲下时间 − 跳跃时间   /   ms"),385,246,277,14,muted,false,true);
            int lo=Math.Min(-4,stats.Quantile(.1)-2),hi=Math.Max((int)Math.Ceiling(target*2)+2,stats.Quantile(.9)+2);
            if(modes.Length>0){lo=Math.Min(lo,modes.First()-1);hi=Math.Max(hi,modes.Last()+1);}
            float stepX=593f/(hi-lo+1);
            Func<double,float> xPos=ms=>59+(float)(ms-lo+.5)*stepX;
            int peak=0,left=0,right=0;
            for(int i=-GlideStats.PairLimit;i<=GlideStats.PairLimit;i++){
                if(i<lo)left+=stats.Count(i);
                if(i>hi)right+=stats.Count(i);
                peak=Math.Max(peak,stats.Count(i));
            }
            for(int i=0;i<=4;i++)Box(59,302+i*57,593,1,line);
            Box(xPos(0),302,1,229,muted);
            float w=Math.Max(1,Math.Min(29,stepX*.73f));
            for(int i=lo;i<=hi;i++){
                int count=stats.Count(i);
                if(count==0)continue;
                float h=209f*count/peak,x=xPos(i);
                Box(x-w/2,530-h,w,h,count==peak?green:C(0x5687c4));
                if(stepX>23)Txt(count.ToString(),x-22,515-h,44,12,ink,false,true);
            }
            for(int i=0;i<=5;i++){
                int tick=lo+(int)Math.Round(i*(hi-lo)/5.0);
                Txt(tick.ToString(),xPos(tick)-30,550,60,13,muted,false,true);
            }
            for(int y=298;y<530;y+=10)Box(xPos(target),y,2,6,yellow);
            Txt(Ui.T("Target ","目标 ")+target.ToString("0.00"),xPos(target)-60,283,120,13,yellow,true,true);
            if(n==0)Txt(Ui.T("Start sampling, then press jump and crouch in sequence","开始采样后，连续练习跳跃与蹲下"),92,412,519,17,muted,true,true);
            Txt(Ui.T("●  Peak interval     1 ms bins","●  最高频间隔     每格 1 ms")+(left+right>0?Ui.T("     Off chart — ","     图外 ")+(left+right)+Ui.T(" pairs included"," 组已计入统计"):""),50,591,614,14,muted);
            Txt(Ui.T("Timing error","时间误差"),727,246,280,20,ink,true);
            int low=stats.Quantile(.1),high=stats.Quantile(.9);
            Txt(Ui.T("Middle 80%   /   P10 – P90","中间 80% 的间隔   /   P10 – P90"),727,304,310,15,muted);
            Txt(n==0?"—":low+Ui.T(" to "," 至 ")+high+" ms",727,342,310,23,ink,true);
            Txt(Ui.T("Error relative to one frame","相对一帧目标的误差范围"),727,396,310,15,muted);
            Txt(n==0?"—":Offset(low-target)+Ui.T(" to "," 至 ")+Offset(high-target)+" ms",727,433,310,21,blue,true);
            Box(727,474,304,1,line);
            Txt(Ui.T("Median offset","中位偏差"),727,504,270,15,muted);
            double bias=stats.Quantile(.5)-target;
            Txt(n==0?"—":Math.Abs(bias)<.005?Ui.T("On target","接近目标"):Ui.T("Crouch ","蹲键偏")+(bias>0?Ui.T("late by  ","晚  "):Ui.T("early by  ","早  "))+Math.Abs(bias).ToString("0.00")+" ms",727,542,306,21,green,true);
            Txt(n<20?Ui.T("Fewer than 20 pairs. Estimate only.","样本少于 20 组，分布仅供参考"):Ui.T("Negative is early, positive is late.","负值表示偏早，正值表示偏晚"),727,591,308,14,muted);
            Txt(collecting?Ui.T("●  Sampling    Release both keys before the next pair","●  采样中    两键松开后继续下一组"):Ui.T("Enter  Start sampling     /     Hold R to reset","Enter  开始采样     /     按住 R 清零"),24,655,749,16,collecting?green:ink,true);
            Txt(Ui.T("Pairs within 33 ms include reversed inputs. Only key timing is estimated. Mantle timing is unknown.","统计 33 ms 内的配对，顺序颠倒计入分母。仅估算两键时序，未测量攀爬时机。"),24,687,759,14,muted);
            Box(814,658,242,40,collecting?line:green);
            Txt(collecting?Ui.T("Stop sampling    ↵","停止采样    ↵"):Ui.T("Start sampling    ↵","开始采样    ↵"),814,678,242,18,collecting?ink:dark,true,true);
        }
    }
}
