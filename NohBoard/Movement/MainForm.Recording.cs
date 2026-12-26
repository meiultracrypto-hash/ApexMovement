﻿namespace ThoNohT.NohBoard.Forms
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
        private bool pendingSave;
        private readonly ToolStripMenuItem autoRecordItem=new ToolStripMenuItem();
        private readonly ToolStripMenuItem fireStatsItem=new ToolStripMenuItem();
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
            MainMenu.Items.Insert(2,fireStatsItem);
            MainMenu.Items.Insert(7,languageItem);
            languageItem.DropDownItems.AddRange(new ToolStripItem[]{englishItem,chineseItem});
            Action apply=()=>{
                autoRecordItem.Checked=Ui.Current.AutoRecord;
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
                if(input==null && !pendingSave)recordItem.Text=Ui.T("Start recording","启动录制");
                LocalizeMenu();
            };
            Action<bool,bool,bool> change=(auto,zh,track)=>{
                menuOpen=false;
                try{Ui.Save(auto,zh,track);}
                catch(Exception ex){MessageBox.Show(this,ex.Message,Ui.T("Cannot save preferences","无法保存偏好设置"));return;}
                apply();
                MonitorGame();
            };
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
            MainMenu.Opening+=(s,e)=>latest.Enabled=Directory.Exists(Report.Folder) &&
                Directory.EnumerateFiles(Report.Folder,"Apex-*.html").Any();
            MainMenu.Opening+=(s,e)=>
            {
                train.Enabled=bindingItem.Enabled=fireStatsItem.Enabled=languageItem.Enabled=input==null && !pendingSave;
                if(input!=null) UpdateRecording();
                else if(!pendingSave)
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
            if(closing || pendingSave)return;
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
                analysis=new Analyzer();
                TapProfile.Load().Apply(analysis.Data);
                savedSlices=0;
                input=new GameInput(analysis);
                // An automatic launch has already seen this game. If the process
                // exits during setup, do not leave a recorder waiting indefinitely.
                if(automatic)input.ExpectGame();
                fireStatsItem.Enabled=languageItem.Enabled=bindingItem.Enabled=false;
                recordingTick.Interval=250;
                recordingTick.Start();
                UpdateRecording();
            }
            catch(Exception ex)
            {
                input?.Dispose();input=null;Unwatch();fireStatsItem.Enabled=languageItem.Enabled=bindingItem.Enabled=true;
                recordingTick.Enabled=Ui.Current.AutoRecord;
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
                Refresh();
            }
            if(!pendingSave)return true;
            try
            {
                report.Save(analysis.Data,true);
                pendingSave=false;
                fireStatsItem.Enabled=languageItem.Enabled=bindingItem.Enabled=true;
                recordingTick.Enabled=Ui.Current.AutoRecord && !closing;
                recordItem.Text=Ui.T("Start recording","启动录制");
                bool learned=TapProfile.Load().Complete(analysis.Data);
                analysis=null;
                if(!learned)MessageBox.Show(this,Ui.T("Review saved. The W release threshold could not be updated.","复盘已保存，W 释放阈值未能更新。"));
            }
            catch(Exception ex)
            {
                recordItem.Text=Ui.T("Retry saving review","重新保存复盘");
                MessageBox.Show(this,Ui.T("Recording stopped. Resolve the save error and retry.","录制已停止。请解决保存问题后重试。")+Environment.NewLine+ex.Message,Ui.T("Cannot save review","复盘保存失败"));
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
