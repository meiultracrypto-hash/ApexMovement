// ApexMovement, 2026-12-27: notification area controls and recording status.
namespace ThoNohT.NohBoard.Forms
{
    using System;
    using System.Collections.Generic;
    using System.Drawing;
    using System.Drawing.Drawing2D;
    using System.Runtime.InteropServices;
    using System.Windows.Forms;

    public partial class MainForm
    {
        private enum TrayState { Idle, Waiting, Recording, Background, Storage }
        private readonly Dictionary<TrayState,Icon> trayIcons=new Dictionary<TrayState,Icon>();
        private readonly ToolStripMenuItem minimizeItem=new ToolStripMenuItem();
        private readonly ToolStripMenuItem trayRecord=new ToolStripMenuItem();
        private readonly ToolStripMenuItem trayRestore=new ToolStripMenuItem();
        private readonly ToolStripMenuItem trayStatus=new ToolStripMenuItem { Enabled=false };
        private NotifyIcon trayIcon;
        private bool inTray;

        private void InitializeTray()
        {
            MainMenu.Items.Insert(MainMenu.Items.IndexOf(mnuExit),minimizeItem);
            var trayMenu=new ContextMenuStrip(components);
            var exit=new ToolStripMenuItem();
            var profile=new ToolStripMenuItem();
            var archive=new ToolStripMenuItem();
            trayMenu.Items.AddRange(new ToolStripItem[]{trayStatus,new ToolStripSeparator(),
                trayRestore,trayRecord,profile,archive,new ToolStripSeparator(),exit});
            trayIcon=new NotifyIcon(components){ContextMenuStrip=trayMenu};
            trayMenu.Opening+=(s,e)=>{
                trayRestore.Text=Ui.T("Restore window","恢复窗口");
                archive.Text=Ui.T("Sequence archive","序列归档");
                profile.Text=Ui.T("Lurch Profile","Lurch 档案");
                exit.Text=Ui.T("Exit","退出");
                exit.Enabled=!pendingSave;
                UpdateTray();
            };
            minimizeItem.Click+=(s,e)=>MinimizeToTray();
            trayIcon.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)RestoreFromTray();};
            trayRestore.Click+=(s,e)=>RestoreFromTray();
            trayRecord.Click+=(s,e)=>recordItem.PerformClick();
            profile.Click+=(s,e)=>profileItem.PerformClick();
            archive.Click+=(s,e)=>archiveItem.PerformClick();
            exit.Click+=(s,e)=>{
                if(pendingSave)return;
                Close();
                if(!IsDisposed && !closing)RestoreFromTray();
            };
            Resize+=(s,e)=>{
                if(WindowState!=FormWindowState.Minimized || !IsHandleCreated || inTray || closing)return;
                // Let the native minimize finish before hiding the top-level window.
                BeginInvoke(new Action(()=>{
                    if(!IsDisposed && Visible && WindowState==FormWindowState.Minimized)MinimizeToTray();
                }));
            };
            FormClosed+=(s,e)=>{inTray=false;trayIcon.Visible=false;};
            Disposed+=(s,e)=>{foreach(var icon in trayIcons.Values)icon.Dispose();trayIcons.Clear();};
        }

        private void MinimizeToTray()
        {
            if(inTray || closing || !Enabled)return;
            menuOpen=false;
            inTray=true;
            UpdateTray();
            trayIcon.Visible=true;
            Hide();
        }

        private void RestoreFromTray()
        {
            if(!inTray || closing)return;
            Show();
            if(WindowState==FormWindowState.Minimized)WindowState=FormWindowState.Normal;
            inTray=false;
            trayIcon.Visible=false;
            Activate();
        }

        private void UpdateTray()
        {
            if(!inTray || closing)return;
            var state=TrayState.Idle;
            var status=Ui.T("Not recording","未录制");
            if(storageBlocked || pendingSave)
            {
                state=TrayState.Storage;
                status=storageBlocked
                    ? (pendingSave?Ui.T("Low space · Review pending","空间不足 · 复盘待保存"):Ui.T("Insufficient storage","存储空间不足"))
                    : Ui.T("Review pending","复盘待保存");
            }
            else if(input!=null)
            {
                state=input.Active?TrayState.Recording:input.Running?TrayState.Background:TrayState.Waiting;
                status=state==TrayState.Recording?Ui.T("Recording","录制中"):
                    state==TrayState.Background?Ui.T("Paused · Apex in background","已暂停 · Apex 在后台"):
                    Ui.T("Waiting for Apex","等待 Apex 启动");
                var active=TimeSpan.FromMilliseconds(input.ActiveTime);
                status+="  "+((int)active.TotalMinutes).ToString("00")+":"+active.Seconds.ToString("00");
            }
            trayRecord.Text=pendingSave?Ui.T("Retry saving review","重试保存"):
                input==null?Ui.T("Start recording","启动录制"):Ui.T("Stop recording","关闭录制");
            trayStatus.Text=status;
            if(!trayIcons.TryGetValue(state,out var icon))
                trayIcons[state]=icon=CreateTrayIcon(state);
            if(trayIcon.Icon!=icon)trayIcon.Icon=icon;
            var tip="ApexMovement · "+status;
            if(trayIcon.Text!=tip)trayIcon.Text=tip;
        }

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        private static Icon CreateTrayIcon(TrayState state)
        {
            using(var bitmap=new Bitmap(32,32))
            using(var g=Graphics.FromImage(bitmap))
            {
                g.SmoothingMode=SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                g.FillEllipse(Brushes.MidnightBlue,0,0,32,32);
                g.FillPolygon(Brushes.White,new[]{new Point(3,23),new Point(15,3),new Point(27,23),
                    new Point(21,23),new Point(15,13),new Point(9,23)});
                if(state!=TrayState.Idle)
                {
                    g.FillEllipse(Brushes.Black,12,12,20,20);
                    if(state==TrayState.Recording)g.FillEllipse(Brushes.Tomato,14,14,16,16);
                    else if(state==TrayState.Background)
                    {
                        g.FillRectangle(Brushes.DeepSkyBlue,16,15,5,14);
                        g.FillRectangle(Brushes.DeepSkyBlue,23,15,5,14);
                    }
                    else if(state==TrayState.Waiting)
                        g.FillPolygon(Brushes.Gold,new[]{new Point(22,13),new Point(31,22),new Point(22,31),new Point(13,22)});
                    else using(var pen=new Pen(Color.LightSteelBlue,4))g.DrawEllipse(pen,16,16,12,12);
                }
                var handle=bitmap.GetHicon();
                try {using(var view=Icon.FromHandle(handle))return (Icon)view.Clone();}
                finally {DestroyIcon(handle);}
            }
        }
    }
}
