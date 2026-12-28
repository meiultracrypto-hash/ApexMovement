// ApexMovement, 2026-12-27: full-session reviews, personal profiles and optional statistics.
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
        private readonly ToolStripMenuItem recordItem = new ToolStripMenuItem();
        private readonly ToolStripMenuItem bindingItem=new ToolStripMenuItem();
        private readonly Timer recordingTick = new Timer {Interval=250};
        private GameInput input;
        private Analyzer analysis;
        private Report report;
        private int savedSlices;
        private string recStatus="";
        private bool pendingSave, storageBlocked;
        private readonly ToolStripMenuItem storageHint=new ToolStripMenuItem {Enabled=false};

        private void StorageStatus(bool blocked)
        {
            storageBlocked=blocked;
            storageHint.Visible=blocked;
            storageHint.Text=Ui.T("Move old reviews or choose another folder","请移走旧复盘或选择其他目录");
            if(blocked)
                recordItem.Text=pendingSave
                    ? Ui.T("Retry save   ·   Review pending, insufficient space","重试保存   ·   空间不足，复盘待保存")
                    : Ui.T("Retry recording   ·   Insufficient space","重试录制   ·   空间不足");
            else if(pendingSave)recordItem.Text=Ui.T("Retry saving review","重新保存复盘");
            else if(input==null)recordItem.Text=Ui.T("Start recording","启动录制");
            UpdateTray();
            Invalidate();
        }

        private readonly ToolStripMenuItem autoRecordItem=new ToolStripMenuItem();
        private readonly ToolStripMenuItem fireStatsItem=new ToolStripMenuItem();
        private readonly ToolStripMenuItem archiveItem=new ToolStripMenuItem();
        private readonly ToolStripMenuItem profileItem=new ToolStripMenuItem();
        private readonly ToolStripMenuItem glideSetupItem=new ToolStripMenuItem();
        private bool editingGlide;
        private readonly ToolStripMenuItem optional=new ToolStripMenuItem();
        private readonly ToolStripMenuItem location=new ToolStripMenuItem();
        private readonly ToolStripMenuItem languageItem=new ToolStripMenuItem();
        private readonly ToolStripMenuItem englishItem=new ToolStripMenuItem("English");
        private readonly ToolStripMenuItem chineseItem=new ToolStripMenuItem("简体中文");
        private readonly ApexPresence idleGame=new ApexPresence();
        private Process watched;
        private uint watchedId, stoppedId;
        private bool closing;
        private Action<string> launchReview=target=>Process.Start(new ProcessStartInfo(target){UseShellExecute=true});

        private void InitializeRecording()
        {
            recordItem.Click += (s,e) =>
            {
                menuOpen=false;
                if(input==null && !pendingSave) BeginRecording();
                else EndRecording(true);
            };
            MainMenu.Items.Insert(0,recordItem);
            var latest=new ToolStripMenuItem("",null,(s,e)=>OpenReview(false));
            MainMenu.Items.Insert(1,latest);
            var folder=new ToolStripMenuItem("",null,(s,e)=>OpenReview(true));
            MainMenu.Items.Insert(2,folder);
            MainMenu.Items.Insert(3,new ToolStripSeparator());
            MainMenu.Items.Insert(1,bindingItem);
            var train=new ToolStripMenuItem("",null,(s,e)=>{
                menuOpen=false;
                if(input!=null||pendingSave)return;
                try{using(var trainer=new Trainer())trainer.ShowDialog(this);}
                catch(Exception ex){MessageBox.Show(this,ex.Message,Ui.T("Cannot open training","无法打开训练场"));}
            });
            MainMenu.Items.Insert(2,train);
            MainMenu.Items.Insert(1,autoRecordItem);
            MainMenu.Items.Insert(2,optional);
            var fire=new ToolStripMenuItem();
            var tap=new ToolStripMenuItem();
            var sg=new ToolStripMenuItem();
            optional.DropDownItems.AddRange(new ToolStripItem[]{fire,fireStatsItem,tap,sg});
            var pick=new ToolStripMenuItem();
            var reset=new ToolStripMenuItem();
            location.DropDownItems.AddRange(new ToolStripItem[]{storageHint,pick,reset});
            MainMenu.Items.Insert(7,location);
            MainMenu.Items.Insert(7,languageItem);
            MainMenu.Items.Insert(5,archiveItem);
            MainMenu.Items.Insert(5,profileItem);
            archiveItem.Click+=(s,e)=>{
                menuOpen=false;
                using(var archive=new ArchiveWindow())archive.ShowDialog(this);
            };
            MainMenu.Items.Insert(2,glideSetupItem);
            InitializeTray();
            profileItem.Click+=(s,e)=>{
                menuOpen=false;
                try { launchReview(Report.ProfilePage()); }
                catch(Exception ex) when(ex is IOException || ex is UnauthorizedAccessException ||
                    ex is System.ComponentModel.Win32Exception || ex is InvalidOperationException)
                {
                    profileItem.Text=Ui.T("Lurch Profile · Unable to open","Lurch 档案 · 无法打开");
                    profileItem.ToolTipText=ex.Message;
                }
            };
            languageItem.DropDownItems.AddRange(new ToolStripItem[]{englishItem,chineseItem});
            Action apply=()=>{
                autoRecordItem.Checked=Ui.Current.AutoRecord;
                archiveItem.Text=Ui.T("Sequence archive","序列归档");
                profileItem.Text=Ui.T("Lurch Profile","Lurch 档案");
                optional.Text=Ui.T("Optional statistics","可选统计");
                fire.Text=Ui.T("Firing during Lurch","Lurch 开火参与度");
                fire.Checked=Ui.Current.FireShare;
                tap.Text=Ui.T("Tap Strafe · W conflicts","Tap Strafe · W 冲突");
                tap.Checked=Ui.Current.TapStats;
                RefreshGlideMenu();
                minimizeItem.Text=Ui.T("Minimize to tray","最小化到托盘");
                sg.Text="Superglide";
                sg.Checked=Ui.Current.GlideStats;
                pick.Text=Ui.T("Choose folder…","选择目录…");
                reset.Text=Ui.T("Restore default location","恢复默认位置");
                location.Text=Ui.T("Review storage","复盘存储")+"   "+Report.Usage();
                fireStatsItem.Checked=Ui.Current.TrackFireKeys;
                fireStatsItem.Text=Ui.T("Track secondary fire key share","统计副开火键按下占比");
                fireStatsItem.ToolTipText=Ui.T("Secondary presses divided by all fire key presses while Apex has focus.",
                    "全场 Apex 前台的副键按下次数 ÷ 主副开火键总按下次数。");
                autoRecordItem.Text=Ui.T("Auto-record when Apex starts","检测到 Apex 时自动录制");
                languageItem.Text=Ui.T("Language","语言");
                englishItem.Checked=!Ui.Chinese;
                chineseItem.Checked=Ui.Chinese;
                bindingItem.Text=Ui.T("Recording keybinds…","录制键位设置…");
                train.Text=Ui.T("Training…","训练场…");
                latest.Text=Ui.T("Open latest review","查看最近复盘");
                folder.Text=Ui.T("Open recordings folder","打开录制目录");
                StorageStatus(storageBlocked);
                LocalizeMenu();
            };
            Action<bool,bool,bool> change=(auto,zh,track)=>{
                menuOpen=false;
                try{Ui.Save(auto,zh,track);}
                catch(Exception ex){MessageBox.Show(this,ex.Message,Ui.T("Cannot save preferences","无法保存偏好设置"));return;}
                apply();
                MonitorGame();
            };
            Action<bool?,bool?,bool?,string> options=(f,t,g,path)=>{
                menuOpen=false;
                if(input!=null || pendingSave && path==null)return;
                try
                {
                    if(!string.IsNullOrEmpty(path))Directory.CreateDirectory(path);
                    Ui.Save(Ui.Current.AutoRecord,Ui.Chinese,Ui.Current.TrackFireKeys,f,t,g,path);
                    if(path!=null)storageBlocked=false;
                    apply();
                }
                catch(Exception ex){MessageBox.Show(this,ex.Message,Ui.T("Cannot save preferences","无法保存偏好设置"));}
            };
            glideSetupItem.Click+=(s,e)=>{
                if(input!=null || pendingSave || editingGlide)return;
                menuOpen=false;
                editingGlide=true;
                try
                {
                    var draft=Bindings.Load();
                    using(var panel=new GlideBindingDialog(draft,-1,recording:true))
                    {
                        if(panel.ShowDialog(this)!=DialogResult.OK)return;
                        var saved=Bindings.Load();
                        saved.sgJump=draft.sgJump;saved.sgCrouch=draft.sgCrouch;saved.sgFps=draft.sgFps;
                        saved.Save();
                        if(panel.IncludeInReviews.Checked!=Ui.Current.GlideStats)
                            options(null,null,panel.IncludeInReviews.Checked,null);
                    }
                }
                catch(Exception ex){MessageBox.Show(this,ex.Message,Ui.T("Superglide settings","Superglide 设置"));}
                finally{editingGlide=false;RefreshGlideMenu();MonitorGame();}
            };
            fire.Click+=(s,e)=>options(!fire.Checked,null,null,null);
            tap.Click+=(s,e)=>options(null,!tap.Checked,null,null);
            sg.Click+=(s,e)=>options(null,null,!sg.Checked,null);
            pick.Click+=(s,e)=>{
                using(var dlg=new FolderBrowserDialog{Description=Ui.T("Choose a review folder (100 MB limit)","选择复盘存放目录（上限 100 MB）"),SelectedPath=Report.Folder})
                    if(dlg.ShowDialog(this)==DialogResult.OK)options(null,null,null,dlg.SelectedPath);
            };
            reset.Click+=(s,e)=>options(null,null,null,"");
            englishItem.Click+=(s,e)=>change(Ui.Current.AutoRecord,false,Ui.Current.TrackFireKeys);
            chineseItem.Click+=(s,e)=>change(Ui.Current.AutoRecord,true,Ui.Current.TrackFireKeys);
            fireStatsItem.Click+=(s,e)=>{
                if(input==null && !pendingSave)change(Ui.Current.AutoRecord,Ui.Chinese,!Ui.Current.TrackFireKeys);
            };
            autoRecordItem.Click+=(s,e)=>{
                if(!Ui.Current.AutoRecord)stoppedId=0;
                change(!Ui.Current.AutoRecord,Ui.Chinese,Ui.Current.TrackFireKeys);
            };
            apply();
            bindingItem.Click+=(s,e)=>{
                menuOpen=false;
                if(input!=null||pendingSave)return;
                using(var editor=new BindingDialog())editor.ShowDialog(this);
            };
            MainMenu.Opening+=(s,e)=>{
                try{latest.Enabled=Directory.Exists(Report.Folder) && Directory.EnumerateFiles(Report.Folder,"Apex-*.html").Any();}
                catch(Exception){latest.Enabled=false;}
                RefreshGlideMenu();
                location.Enabled=input==null;
                location.Text=Ui.T("Review storage","复盘存储")+"   "+Report.Usage();
                location.ToolTipText=Report.Folder;
                reset.Enabled=!string.IsNullOrEmpty(Ui.Current.RecordingFolder);
            };
            MainMenu.Opening+=(s,e)=>
            {
                train.Enabled=bindingItem.Enabled=optional.Enabled=fireStatsItem.Enabled=languageItem.Enabled=input==null && !pendingSave;
                if(input!=null) UpdateRecording();
                else if(!pendingSave && !storageBlocked)
                {
                    var game=new ApexPresence();
                    game.Refresh();
                    recordItem.Text=game.Running ? Ui.T("Start recording   ·   Detected ","启动录制   ·   已检测到 ")+game.GameName :
                        Ui.T("Start recording   ·   Apex not detected","启动录制   ·   未检测到 Apex");
                }
            };
            recordingTick.Tick+=(s,e)=>MonitorGame();
            Shown+=(s,e)=>MonitorGame();
            FormClosed+=(s,e)=>{closing=true;Unwatch();recordingTick.Dispose();};
        }

        private void RefreshGlideMenu()
        {
            glideSetupItem.Enabled=input==null && !pendingSave;
            glideSetupItem.Text=Ui.T("Superglide keys and FPS","Superglide 键位与帧率");
            try
            {
                var hz=input==null?Bindings.Load().sgFps:analysis.Data.sgFps;
                glideSetupItem.Text+="   ·   "+hz+" FPS…";
            }
            catch(Exception){glideSetupItem.Text+="…";} // The bindings editor can reset an invalid file.
        }

        private void Unwatch()
        {
            watched?.Dispose();
            watched=null;
            watchedId=0;
        }

        private void WatchGame()
        {
            if(watchedId==input.GameId)return;
            Unwatch();
            watchedId=input.GameId;
            if(watchedId==0)return;
            try
            {
                watched=Process.GetProcessById((int)watchedId);
                watched.SynchronizingObject=this;
                watched.Exited+=(sender,args)=>{
                    if(!closing && sender==watched && input!=null)MonitorGame(true);
                };
                watched.EnableRaisingEvents=true;
            }
            catch(Exception ex) when(ex is ArgumentException || ex is InvalidOperationException ||
                ex is System.ComponentModel.Win32Exception || ex is NotSupportedException)
            {
                // Protected processes may not grant a wait handle. Poll instead.
                watched?.Dispose();watched=null;
            }
        }

        private void MonitorGame(bool exited=false)
        {
            if(closing || pendingSave || editingGlide)return;
            if(input!=null)
            {
                if(exited || watched==null && input.Running)input.RefreshGame();
                UpdateRecording();
                return;
            }
            if(!Ui.Current.AutoRecord){recordingTick.Stop();return;}
            recordingTick.Interval=500;
            recordingTick.Start();
            if(!idleGame.Refresh())return;
            if(!idleGame.Running){stoppedId=0;return;}
            if(idleGame.Owns(stoppedId))return;
            stoppedId=idleGame.GameId;
            BeginRecording(true);
        }

        private void OpenReview(bool folder,string path=null)
        {
            try
            {
                Directory.CreateDirectory(Report.Folder);
                var target=folder ? Report.Folder : path ?? Directory.EnumerateFiles(Report.Folder,"Apex-*.html")
                    .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault();
                if(target!=null)launchReview(target);
            }
            catch(Exception ex) {MessageBox.Show(this,ex.Message,Ui.T("Cannot open review","无法打开复盘"));}
        }

        private void BeginRecording(bool automatic=false)
        {
            if(input!=null || pendingSave)return;
            try
            {
                report=new Report();
                Report.CheckCapacity(Report.Folder,1);
                StorageStatus(false);
                analysis=new Analyzer();
                TapProfile.Load().Apply(analysis.Data);
                savedSlices=0;
                input=new GameInput(analysis);
                // An automatic launch has already seen this game. If the process
                // exits during setup, do not leave a recorder waiting indefinitely.
                if(automatic)input.ExpectGame();
                glideSetupItem.Enabled=optional.Enabled=fireStatsItem.Enabled=languageItem.Enabled=bindingItem.Enabled=false;
                recordingTick.Interval=250;
                recordingTick.Start();
                UpdateRecording();
            }
            catch(Exception ex)
            {
                input?.Dispose();input=null;Unwatch();glideSetupItem.Enabled=optional.Enabled=fireStatsItem.Enabled=languageItem.Enabled=bindingItem.Enabled=true;
                recordingTick.Enabled=Ui.Current.AutoRecord;
                if(Report.IsFull(ex)){StorageStatus(true);return;}
                MessageBox.Show(this,ex.Message,Ui.T("Cannot start recording","无法启动录制"));
            }
        }

        private void UpdateRecording()
        {
            if(input==null)return;
            input.Poll();
            if(input.GameEnded){stoppedId=0;EndRecording(true);return;}
            WatchGame();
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
            var state=input.Active ? Ui.T("Recording Apex","Apex 前台录制中") : !input.Running ? Ui.T("Waiting for Apex","等待 Apex 启动") :
                analysis.Data.gameSeen ? Ui.T("Apex in background, return to resume","Apex 已启动，切回继续") : Ui.T("Switch to Apex to record","Apex 已启动，请切回游戏");
            var status=state+Ui.T("   ·   Active ","   ·   前台 ")+((int)span.TotalMinutes).ToString("00")+":"+span.Seconds.ToString("00");
            if(status==recStatus)return;
            recStatus=status;
            UpdateTray();
            recordItem.Text=Ui.T("Stop recording   ·   ","关闭录制   ·   ")+status;
            Refresh();
        }

        private bool EndRecording(bool open)
        {
            if(input!=null)
            {
                recordingTick.Stop();
                Unwatch();
                if(input.Running)stoppedId=input.GameId;
                var time=input.Elapsed;
                input.Dispose(); input=null;
                analysis.Finish(time);
                recStatus="";
                pendingSave=true;
                UpdateTray();
                Refresh();
            }
            if(!pendingSave)return true;
            try
            {
                report.Save(analysis.Data,true);
                pendingSave=false;
                StorageStatus(false);
                glideSetupItem.Enabled=optional.Enabled=fireStatsItem.Enabled=languageItem.Enabled=bindingItem.Enabled=true;
                recordingTick.Enabled=Ui.Current.AutoRecord && !closing;
                recordItem.Text=Ui.T("Start recording","启动录制");
                bool learned=TapProfile.Load().Complete(analysis.Data);
                bool historySaved=Performance.Complete(analysis.Data);
                analysis=null;
                if(!historySaved)MessageBox.Show(this,Ui.T("Review saved. Could not update the Lurch profile.","复盘已保存，未能更新 Lurch 档案。"));
                if(!learned)MessageBox.Show(this,Ui.T("Review saved. The W release threshold could not be updated.","复盘已保存，W 释放阈值未能更新。"));
            }
            catch(Exception ex)
            {
                if(Report.IsFull(ex)){StorageStatus(true);return false;}
                recordItem.Text=Ui.T("Retry saving review","重新保存复盘");
                UpdateTray();
                MessageBox.Show(this,Ui.T("Recording stopped. Resolve the save error and retry.","录制已停止。请解决保存问题后重试。")+Environment.NewLine+ex.Message,Ui.T("Cannot save review","复盘保存失败"));
                return false;
            }
            if(open)OpenReview(false,report.Destination);
            return true;
        }

        private void DrawRecording(Graphics g)
        {
            if(input==null)
            {
                // No modal, sound, animation or focus change while a game is active.
                if(storageBlocked || pendingSave)
                {
                    g.FillEllipse(Brushes.Black,6,6,11,11);
                    g.DrawEllipse(Pens.LightSteelBlue,8,8,7,7);
                }
                return;
            }
            // On the supplied FPS layout this sits above Tab, away from the keys.
            g.FillEllipse(Brushes.Black,5,5,14,14);
            g.FillEllipse(input.Active?Brushes.Tomato:input.Running?Brushes.DeepSkyBlue:Brushes.Gold,7,7,10,10);
        }
    }
}
