namespace ThoNohT.NohBoard.Forms
{
    using System;
    using System.Diagnostics;
    using System.Drawing;
    using System.IO;
    using System.Linq;
    using System.Windows.Forms;
    using Movement;

    public partial class MainForm
    {
        private readonly ToolStripMenuItem recordItem = new ToolStripMenuItem("启动录制");
        private readonly ToolStripMenuItem bindingItem=new ToolStripMenuItem("录制键位设置…");
        private readonly Timer recordingTick = new Timer {Interval=250};
        private GameInput input;
        private Analyzer analysis;
        private Report report;
        private int savedSlices;
        private string recStatus="";
        private bool pendingSave;

        private void InitializeRecording()
        {
            recordItem.Click += (s,e) =>
            {
                menuOpen=false;
                if(input==null && !pendingSave) BeginRecording();
                else EndRecording(true);
            };
            MainMenu.Items.Insert(0,recordItem);
            var latest=new ToolStripMenuItem("查看最近复盘",null,(s,e)=>OpenReview(false));
            MainMenu.Items.Insert(1,latest);
            MainMenu.Items.Insert(2,new ToolStripMenuItem("打开录制目录",null,(s,e)=>OpenReview(true)));
            MainMenu.Items.Insert(3,new ToolStripSeparator());
            MainMenu.Items.Insert(1,bindingItem);
            var train=new ToolStripMenuItem("训练场…",null,(s,e)=>{
                menuOpen=false;
                if(input!=null||pendingSave)return;
                try{using(var trainer=new Trainer())trainer.ShowDialog(this);}
                catch(Exception ex){MessageBox.Show(this,ex.Message,"无法打开训练场");}
            });
            MainMenu.Items.Insert(2,train);
            bindingItem.Click+=(s,e)=>{
                menuOpen=false;
                if(input!=null||pendingSave)return;
                using(var editor=new BindingDialog())editor.ShowDialog(this);
            };
            MainMenu.Opening+=(s,e)=>latest.Enabled=Directory.Exists(Report.Folder) &&
                Directory.EnumerateFiles(Report.Folder,"Apex-*.html").Any();
            MainMenu.Opening+=(s,e)=>
            {
                train.Enabled=bindingItem.Enabled=input==null && !pendingSave;
                if(input!=null) UpdateRecording();
                else if(!pendingSave)
                {
                    var game=new ApexPresence();
                    game.Refresh();
                    recordItem.Text=game.Running ? "启动录制   ·   已检测到 "+game.GameName : "启动录制   ·   未检测到 Apex";
                }
            };
            recordingTick.Tick+=(s,e)=>UpdateRecording();
            FormClosed+=(s,e)=>recordingTick.Dispose();
        }

        private void OpenReview(bool folder,string path=null)
        {
            try
            {
                Directory.CreateDirectory(Report.Folder);
                var target=folder ? Report.Folder : path ?? Directory.EnumerateFiles(Report.Folder,"Apex-*.html")
                    .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
                if(target!=null) Process.Start(new ProcessStartInfo(target){UseShellExecute=true});
            }
            catch(Exception ex) {MessageBox.Show(this,ex.Message,"无法打开复盘");}
        }

        private void BeginRecording()
        {
            if(input!=null || pendingSave)return;
            try
            {
                report=new Report();
                analysis=new Analyzer();
                savedSlices=0;
                input=new GameInput(analysis);
                bindingItem.Enabled=false;
                recordingTick.Start();
                UpdateRecording();
            }
            catch(Exception ex)
            {
                input?.Dispose();input=null;recordingTick.Stop();bindingItem.Enabled=true;
                MessageBox.Show(this,ex.Message,"无法启动录制");
            }
        }

        private void UpdateRecording()
        {
            if(input==null)return;
            input.Poll();
            try
            {
                report.CheckWrite();
                if(analysis.Completed!=savedSlices)
                {
                    savedSlices=analysis.Completed;
                    report.Save(analysis.Data,false);
                }
            }
            catch(Exception)
            {
                EndRecording(false);
                return;
            }
            var span=TimeSpan.FromMilliseconds(input.ActiveTime);
            var state=input.Active ? "Apex 前台录制中" : !input.Running ? "等待 Apex 启动" :
                analysis.Data.gameSeen ? "Apex 已启动，切回继续" : "Apex 已启动，请切回游戏";
            var status=state+"   ·   前台 "+((int)span.TotalMinutes).ToString("00")+":"+span.Seconds.ToString("00");
            if(status==recStatus)return;
            recStatus=status;
            recordItem.Text="关闭录制   ·   "+status;
            Refresh();
        }

        private bool EndRecording(bool open)
        {
            if(input!=null)
            {
                recordingTick.Stop();
                var time=input.Elapsed;
                input.Dispose(); input=null;
                analysis.Finish(time);
                recStatus="";
                pendingSave=true;
                Refresh();
            }
            if(!pendingSave)return true;
            try
            {
                report.Save(analysis.Data,true);
                pendingSave=false;
                bindingItem.Enabled=true;
                recordItem.Text="启动录制";
                analysis=null;
            }
            catch(Exception ex)
            {
                recordItem.Text="重新保存复盘";
                MessageBox.Show(this,"录制已停止。请解决保存问题后重试。"+Environment.NewLine+ex.Message,"复盘保存失败");
                return false;
            }
            if(open)OpenReview(false,report.FileName);
            return true;
        }

        private void DrawRecording(Graphics g)
        {
            if(input==null)return;
            // On the supplied FPS layout this sits above Tab, away from the keys.
            g.FillEllipse(Brushes.Black,5,5,14,14);
            g.FillEllipse(input.Active?Brushes.Tomato:input.Running?Brushes.DeepSkyBlue:Brushes.Gold,7,7,10,10);
        }
    }
}
