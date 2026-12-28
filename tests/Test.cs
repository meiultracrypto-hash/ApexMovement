using System;
using System.Reflection;
using System.Linq;
using ThoNohT.NohBoard.Movement;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Threading;
using ThoNohT.NohBoard.Forms;
using ThoNohT.NohBoard.Extra;
using ThoNohT.NohBoard.Hooking.Interop;
class Test {
    [DllImport("user32.dll",SetLastError=true)] static extern IntPtr CreateDesktop(string name,IntPtr dev,IntPtr mode,uint flags,uint access,IntPtr attr);
    [DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desk);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point pt);
    [DllImport("user32.dll")] static extern bool GetLayeredWindowAttributes(IntPtr h,out uint key,out byte alpha,out uint flags);
    [DllImport("user32.dll")] static extern bool LogicalToPhysicalPointForPerMonitorDPI(IntPtr h, ref Point pt);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
    [DllImport("gdi32.dll")] static extern uint GetPixel(IntPtr dc,int x,int y);
    static void Probe(){
        uint col,flags;byte alpha;
        var dc=GetDC(f.Handle);
        Console.WriteLine("form={0}, native={1} key={2:X} flags={3}, pixel={4:X} key={5:X}",f.Handle,GetLayeredWindowAttributes(f.Handle,out col,out alpha,out flags),col,flags,GetPixel(dc,3,4),GetPixel(dc,61,21));
    }
    static MainForm f;
    static void Check(bool v,string test){ Console.WriteLine((v?"OK ":"FAIL ")+test); if(!v) throw new Exception(test); }
    static void Pump(){ for(int i=0;i<5;i++){Application.DoEvents();Thread.Sleep(15);} }
    static Rectangle Client(){ return f.RectangleToScreen(f.ClientRectangle); }
    static void Print(){Console.WriteLine("style={0} bounds={1} client={2} settings={3},{4} key={5}",f.FormBorderStyle,f.Bounds,Client(),GlobalSettings.Settings.X,GlobalSettings.Settings.Y,f.TransparencyKey);}
    static void Menu(string name){
        f.ContextMenuStrip.Show(f,new Point(40,40));Pump();
        var item=(ToolStripMenuItem)typeof(MainForm).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);
        Check(item.Enabled,name);
        if(name=="recordItem") Console.WriteLine("MENU "+item.Text);
        item.PerformClick();f.ContextMenuStrip.Close();Pump();Print();
    }
    static int Hook(int message,Point pt){
        var data=Marshal.AllocHGlobal(32);
        try {
            for(int i=0;i<32;i+=4)Marshal.WriteInt32(data,i,0);
            Marshal.WriteInt32(data,0,pt.X);Marshal.WriteInt32(data,4,pt.Y);
            Marshal.WriteInt32(data,16,Environment.TickCount);
            return (int)typeof(HookManager).GetMethod("MouseHookProc",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{0,message,data});
        }finally{Marshal.FreeHGlobal(data);}
    }
    static void Click(Point pt,bool consumed){
        var physical=pt;
        LogicalToPhysicalPointForPerMonitorDPI(f.Handle,ref physical);
        Console.WriteLine("click {0} physical {1} target={2} form={3}",pt,physical,WindowFromPoint(pt),f.Handle);
        Check((Hook(0x201,physical)==1)==consumed && (Hook(0x202,physical)==1)==consumed,"consume down + up="+consumed);
        Pump();Print();
    }
    static void MouseRender(string label){
        f.Refresh();
        using(var bmp = new Bitmap(f.ClientSize.Width,f.ClientSize.Height)){
            using(var g=Graphics.FromImage(bmp))
            using(var paint=new PaintEventArgs(g,f.ClientRectangle)){
                typeof(MainForm).GetMethod("OnPaint",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,new object[]{paint});
            }
            int green=0, body=0, white=0;
            for(int y=0;y<bmp.Height;y++)for(int x=311;x<bmp.Width;x++){
                Color c=bmp.GetPixel(x,y);
                if(c.G>Math.Max(c.R,c.B)+3)green++;
                if(c.ToArgb()!=f.TransparencyKey.ToArgb())body++;
                if(c.R>165 && c.G>165 && c.B>165)white++;
            }
            Console.WriteLine("mouse render {0}: green={1}, body={2}, white={3}",label,green,body,white);
            Check(green==0 && body>21000 && body<24000,"mouse matte "+label);
            bmp.Save("render-"+label+".png",System.Drawing.Imaging.ImageFormat.Png);
        }
    }
    static void WaitFor(Func<bool> condition,string name){
        for(int i=0;i<36 && !condition();i++)Pump();
        Check(condition(),name);
    }
    static void ConfigureGlide(int fps,bool stats,bool accept){
        bool handled=false;
        using(var timer=new System.Windows.Forms.Timer{Interval=25}){
            timer.Tick+=(s,e)=>{
                var panel=Application.OpenForms.Cast<Form>().FirstOrDefault(x=>x.Controls["sgTrack"]!=null);
                if(panel==null)return;
                timer.Stop();
                ((NumericUpDown)panel.Controls["sgFps"]).Value=fps;
                ((CheckBox)panel.Controls["sgTrack"]).Checked=stats;
                handled=true;
                if(accept)((Button)panel.Controls["sgAccept"]).PerformClick();
                else panel.Close();
            };
            timer.Start();Menu("glideSetupItem");
        }
        Check(handled,"direct Superglide setup");
    }
    static void TestLifecycle(){
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        Func<string,object> get=k=>typeof(MainForm).GetField(k,flags).GetValue(f);
        Func<bool> recording=()=>get("input")!=null;
        var names=(System.Collections.Generic.HashSet<string>)typeof(MainForm).Assembly
            .GetType("ThoNohT.NohBoard.Movement.ApexPresence").GetField("Names",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
        names.Clear();names.Add("GameFixture");
        var auto=(ToolStripMenuItem)get("autoRecordItem");
        Check(!auto.Checked && auto.Text.StartsWith("Auto-record") && Drill.Title(2,true)=="Right → Left · Front Rotation","English and manual recording by default");
        using(var trainer=new Trainer()){
            trainer.Show();Pump();
            using(var shot=new Bitmap(trainer.Width,trainer.Height)){
                trainer.DrawToBitmap(shot,new Rectangle(Point.Empty,trainer.Size));
                shot.Save("trainer-en.png");
            }
            trainer.Close();
        }
        var tray=(NotifyIcon)get("trayIcon");
        var restore=(ToolStripMenuItem)get("trayRestore");
        var toggle=(ToolStripMenuItem)get("trayRecord");
        var setup=(ToolStripMenuItem)get("glideSetupItem");
        ConfigureGlide(165,true,true);
        ConfigureGlide(240,false,false);
        Check(Bindings.Load().sgFps==165 && setup.Text.Contains("165 FPS"),"SG save and cancel before recording");
        int opened=0;
        typeof(MainForm).GetField("launchReview",flags).SetValue(f,(Action<string>)(path=>{
            Check(!recording() && System.IO.File.ReadAllText(path).Contains("\"finished\":true"),"review finalized before opening");opened++;
        }));
        Func<System.Diagnostics.Process> start=()=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("GameFixture.exe"){
            UseShellExecute=false,RedirectStandardInput=true,CreateNoWindow=true});
        Action<System.Diagnostics.Process> exit=p=>{p.StandardInput.Close();Check(p.WaitForExit(2000),"fixture stopped");};
        var original=f.Bounds;
        f.WindowState=FormWindowState.Minimized;
        WaitFor(()=>tray.Visible && !f.Visible,"native minimize to tray");
        Check(tray.Text.Contains("Not recording"),"idle tray");
        toggle.PerformClick();
        var recorded=((Analyzer)get("analysis")).Data;
        Check(recorded.sgFps==165 && recorded.sgCounts!=null && !setup.Enabled,"recorded SG FPS and review switch");
        Check(tray.Text.Contains("Waiting for Apex"),"waiting tray");
        restore.PerformClick();Pump();
        Check(f.Visible && !tray.Visible && f.WindowState==FormWindowState.Normal && f.Bounds==original,"tray restore bounds");
        Menu("minimizeItem");
        Check(!f.Visible && tray.Visible && ((Analyzer)get("analysis")).Data==recorded,"tray keeps one active recorder");
        Check(recording() && opened==0,"manual wait does not stop before game starts");
        using(var game=start()){
            WaitFor(()=>((ToolStripMenuItem)get("recordItem")).Text.Contains("Switch to Apex"),"background game detected");
            Check(tray.Text.Contains("Paused"),"tray reports background game");
            var raw=get("input");
            raw.GetType().GetMethod("SetActivity",flags).Invoke(raw,new object[]{0L,IntPtr.Zero,true});
            typeof(MainForm).GetMethod("UpdateTray",flags).Invoke(f,null);
            Check(tray.Text.Contains("Recording"),"tray reports foreground recording");
            raw.GetType().GetMethod("SetActivity",flags).Invoke(raw,new object[]{1L,IntPtr.Zero,false});
            exit(game);
            WaitFor(()=>!recording() && opened==1,"game exit opens manual review once");
        }
        Check(tray.Visible && tray.Text.Contains("Not recording"),"game exit resets tray state");
        restore.PerformClick();Pump();
        ConfigureGlide(144,false,true);
        using(var game=start()){
            Menu("autoRecordItem");
            WaitFor(recording,"enable auto with existing game");
            Menu("minimizeItem");toggle.PerformClick();
            Check(!recording() && !f.Visible && tray.Visible,"stop from tray");
            restore.PerformClick();Pump();
            for(int i=0;i<9;i++)Pump();
            Check(!recording() && opened==2,"manual stop stays stopped for this process");
            exit(game);
        }
        using(var game=start()){
            WaitFor(recording,"auto restart on new game");
            for(int i=0;i<6;i++)Pump();
            Check(recording() && opened==2,"background does not stop recording");
            // Exercise the fallback used when Windows denies exit notifications.
            var watcher=(System.Diagnostics.Process)get("watched");
            if(watcher!=null)watcher.Dispose();
            typeof(MainForm).GetField("watched",flags).SetValue(f,null);
            exit(game);
            WaitFor(()=>!recording() && opened==3,"auto stop opens one review");
        }
        Menu("autoRecordItem");
        // Simulate a full review folder in the isolated fixture. A modal would block this test.
        using(var quota=new System.IO.FileStream(@"Recordings\Apex-quota.html",System.IO.FileMode.CreateNew,
            System.IO.FileAccess.Write,System.IO.FileShare.ReadWrite|System.IO.FileShare.Delete,4096,System.IO.FileOptions.DeleteOnClose)){
            quota.SetLength(100000000);
            Menu("recordItem");
            Check(!recording() && (bool)get("storageBlocked") && !(bool)get("pendingSave") && opened==3,"silent full folder on start");
            quota.SetLength(0);
            Menu("recordItem");
            Check(recording() && !(bool)get("storageBlocked"),"retry after making room");
            quota.SetLength(100000000);
            Menu("minimizeItem");
            toggle.PerformClick();
            Check(tray.Text.Contains("Review pending") && !f.Visible,"silent storage status in tray");
            restore.PerformClick();Pump();
            Check(!recording() && (bool)get("storageBlocked") && (bool)get("pendingSave") && opened==3,"silent full folder on save");
            quota.SetLength(0);
            Menu("recordItem");
            Check(!(bool)get("pendingSave") && !(bool)get("storageBlocked") && opened==4,"retry pending review once");
        }
        Check(((ToolStripMenuItem)get("archiveItem")).Text=="Sequence archive","English archive menu");
        var libraryType=typeof(Analyzer).Assembly.GetType("ThoNohT.NohBoard.Movement.ArchiveWindow");
        using(var library=(Form)Activator.CreateInstance(libraryType,true)){
            library.Show();Pump();
            var samples=library.Controls.OfType<ListView>().Single();
            Check(samples.Items.Count==1 && samples.Items[0].Text=="Blacklist","archive library list");
            var controls=library.Controls.OfType<FlowLayoutPanel>().SelectMany(panel=>panel.Controls.Cast<Control>());
            var selector=controls.OfType<ComboBox>().Single();
            selector.SelectedIndex=1;Check(samples.Items.Count==0,"archive favorites filter");
            selector.SelectedIndex=2;Check(samples.Items.Count==1,"archive blacklist filter");
            var query=controls.OfType<TextBox>().Single();
            query.Text="00:01.000";Check(samples.Items.Count==1,"archive timestamp search");
            query.Text="absent";Check(samples.Items.Count==0,"archive nonmatching search");
            library.Close();
        }
        Check(((ToolStripMenuItem)get("profileItem")).Text=="Lurch Profile","English profile menu");
        ((ToolStripMenuItem)get("chineseItem")).PerformClick();
        string before=System.IO.File.ReadAllText("ApexMovement.profile.json");
        Check(((ToolStripMenuItem)get("profileItem")).Text=="Lurch 档案","localized profile menu");
        Menu("profileItem");
        Menu("profileItem");
        Check(opened==6 && System.IO.File.ReadAllText("ApexMovement.profile.html").Contains("\"profileOnly\":true")
            && before==System.IO.File.ReadAllText("ApexMovement.profile.json"),"profile view never changes counters");
        Check(!auto.Checked && auto.Text.Contains("自动录制") && Drill.Title(2,true)=="右→左前旋","Simplified Chinese switch");
    }
    static void Run(){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        var bg=new Form{StartPosition=FormStartPosition.Manual, Bounds=new Rectangle(10,10,780,580),BackColor=Color.Pink};
        bg.Show();
        f=new MainForm();f.Show();Pump();Print();
        using(var selector=new LoadKeyboardForm()){
            selector.Show(f);Pump();
            var fields=BindingFlags.Instance|BindingFlags.NonPublic;
            var list=(ListBox)typeof(LoadKeyboardForm).GetField("DefinitionsList",fields).GetValue(selector);
            var styles=(ListBox)typeof(LoadKeyboardForm).GetField("StyleList",fields).GetValue(selector);
            Check(list.Items.Contains("fps") && styles.Items.Count>=13,"bundled layouts and styles in selector");
            selector.Close();
        }
        TestLifecycle();
        bool notices=false;
        using(var timer=new System.Windows.Forms.Timer{Interval=100}) {
            timer.Tick+=(sender,args)=>{
                var dialog=Application.OpenForms.Cast<Form>().FirstOrDefault(x=>x.Text=="关于 ApexMovement 与许可");
                if(dialog==null)return;
                timer.Stop();
                var tabs=dialog.Controls.OfType<TabControl>().Single();
                var documents=tabs.TabPages.Cast<TabPage>().Select(x=>x.Controls[0].Text).ToArray();
                notices=documents.Length==4 && documents[3].Contains("ApexMovement.tap.json") && documents[2].Contains("BSL-1.0.txt") && documents[0].Contains("GNU GENERAL PUBLIC LICENSE") &&
                    documents[1].Contains("Eric") && documents[2].Contains("Clipper");
                dialog.Close();
            };
            timer.Start();
            Menu("mnuAbout");
        }
        Check(notices,"license, attribution and third-party notices");
        var r=Client(); var b=f.Bounds;
        Check(r.Size==new Size(450,237) && f.TransparencyKey.IsEmpty && f.FormBorderStyle==FormBorderStyle.FixedSingle,"legacy layout");
        var blank=new Point(r.X+3,r.Y+4);var key=new Point(r.X+61,r.Y+21);
        Menu("transparentItem");
        uint col,flags;byte alpha;
        Check(GetLayeredWindowAttributes(f.Handle,out col,out alpha,out flags) && (flags&1)!=0 && col==0x020001,"native transparent key");
        Probe(); Menu("autoHideItem"); Probe();
        Check(Client()==r && f.Bounds==r,"frameless with fixed client position");
        Menu("minimizeItem");
        var hiddenIcon=(NotifyIcon)typeof(MainForm).GetField("trayIcon",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(f);
        Check(!f.Visible && hiddenIcon.Visible && hiddenIcon.Text.Contains("未录制"),"frameless localized tray state");
        typeof(NotifyIcon).GetMethod("OnMouseClick",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(hiddenIcon,
            new object[]{new MouseEventArgs(MouseButtons.Left,1,0,0,0)});
        Pump();
        Check(f.Visible && !hiddenIcon.Visible && f.Bounds==r && Client()==r,"tray click preserves transparent frameless overlay");
        Console.WriteLine("bg={0} blank={1} key={2}",bg.Handle,WindowFromPoint(blank),WindowFromPoint(key));
                var dc=GetDC(f.Handle);
        Check(GetLayeredWindowAttributes(f.Handle,out col,out alpha,out flags) && (flags&1)!=0 && GetPixel(dc,3,4)==col && GetPixel(dc,61,21)!=col && GetPixel(dc,374,40)!=col,"layer color matches blank only; key + mouse visible");
        MouseRender("idle");
        Hook(0x201,new Point(20,20)); MouseRender("left");
        Hook(0x204,new Point(20,20)); MouseRender("both");
        Hook(0x202,new Point(20,20)); MouseRender("right");
        Hook(0x205,new Point(20,20)); MouseRender("released");
        Hook(0x200,key);Pump(); Check(f.Bounds==r,"hover ignored");
        Hook(0x204,key);Hook(0x205,key);Pump(); Check(f.Bounds==r,"right ignored");
        Click(new Point(20,20),false);
        Check(f.FormBorderStyle==FormBorderStyle.None,"outside ignored");
        Click(blank,true);
        Check(f.Bounds==b && Client()==r,"blank reveals");
        Click(new Point(20,20),false);Check(f.Bounds==r,"rehide");
        Click(new Point(b.Left+20,b.Top+10),true);Check(f.Bounds==b,"old caption reveals");
        Click(new Point(20,20),false);Click(key,true);Check(f.Bounds==b,"key reveals");
        Click(new Point(20,20),false);
        bg.BringToFront();Pump(); Click(blank,false);Check(f.Bounds==r,"covered ignored");
        f.BringToFront();Pump();
        Menu("mnuToggleEditMode");Check(f.FormBorderStyle==FormBorderStyle.Sizable && f.TransparencyKey.IsEmpty,"editing");
        Menu("mnuToggleEditMode");Check(f.Bounds==r && !f.TransparencyKey.IsEmpty,"stop editing");
        f.Close();Pump();
        f=new MainForm();f.Show();Pump();Print();Check(f.Bounds==r && !f.TransparencyKey.IsEmpty,"restart");
        Menu("transparentItem");Check(f.Bounds==r && f.TransparencyKey.IsEmpty && WindowFromPoint(blank)==f.Handle,"opaque hidden");
        Probe(); Menu("autoHideItem"); Probe();Check(f.Bounds==b && HookManager.FilterLeftDown==null,"restore original");
        var legacy=new Bindings();legacy.Save();
        string config=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ApexMovement.bindings.json");
        string json=System.IO.File.ReadAllText(config);
        System.IO.File.WriteAllText(config,System.Text.RegularExpressions.Regex.Replace(json,",\"sg[A-Za-z]+\":[0-9]+",""));
        legacy=Bindings.Load();
        Check(legacy.sgJump==32&&legacy.sgCrouch==162&&legacy.sgFps==144,"SG legacy file defaults");
        var sgType=typeof(MainForm).Assembly.GetType("ThoNohT.NohBoard.Movement.GlideBindingDialog");
        using(var form=(Form)Activator.CreateInstance(sgType,BindingFlags.NonPublic|BindingFlags.Instance,null,new object[]{legacy,0},null)){
            form.Show();Pump();
            var msg=Message.Create(form.Handle,256,new IntPtr(74),IntPtr.Zero);
            Check(((IMessageFilter)form).PreFilterMessage(ref msg),"SG capture key");
            ((NumericUpDown)form.Controls["sgFps"]).Value=240;
            ((Button)form.Controls["sgAccept"]).PerformClick();
            form.Close();
            Check(legacy.sgJump==74&&legacy.sgCrouch==162&&legacy.sgFps==240&&legacy.codes[4]==32,"SG rebind independent");
        }
        var ui=typeof(MainForm).Assembly.GetType("ThoNohT.NohBoard.Movement.BindingDialog");
        using(var editor=(Form)Activator.CreateInstance(ui)){
            editor.Show();Pump();
            using(var bmp=new Bitmap(editor.Width,editor.Height)){
                editor.DrawToBitmap(bmp,new Rectangle(0,0,bmp.Width,bmp.Height));bmp.Save("bindings-preview.png");
            }
            ((Button)editor.Controls["slot6"]).PerformClick();
            var msg=Message.Create(editor.Handle,0x100,new IntPtr(73),IntPtr.Zero);
            Check(((IMessageFilter)editor).PreFilterMessage(ref msg),"rebind forward");
            ((Button)editor.Controls["slot17"]).PerformClick();
            msg=Message.Create(editor.Handle,0x20b,new IntPtr(2<<16),IntPtr.Zero);
            Check(((IMessageFilter)editor).PreFilterMessage(ref msg),"bind mouse side button");
            ((Button)editor.Controls["slot19"]).PerformClick();
            msg=Message.Create(editor.Handle,0x204,IntPtr.Zero,IntPtr.Zero);
            Check(((IMessageFilter)editor).PreFilterMessage(ref msg),"right mouse binding");
            typeof(Control).GetMethod("OnMouseUp",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(editor.Controls["slot19"],new object[]{new MouseEventArgs(MouseButtons.Right,1,10,10,0)});
            editor.Controls.OfType<Button>().Single(button=>button.Text=="保存键位").PerformClick();editor.Close();
        }
        var saved=Bindings.Load();
        Check(saved.codes[6]==73&&saved.codes[17]==6&&saved.codes[19]==2,"panel save and reload");
        new Bindings().Save();
        Menu("recordItem");
        var priv=BindingFlags.Instance|BindingFlags.NonPublic;
        var raw=typeof(MainForm).GetField("input",priv).GetValue(f);
        Check(raw!=null,"manual start registers Raw Input");
        var analyzer=(ThoNohT.NohBoard.Movement.Analyzer)typeof(MainForm).GetField("analysis",priv).GetValue(f);
        Check(!analyzer.Data.gameSeen,"non-game foreground ignored");
        var menu=(ToolStripMenuItem)typeof(MainForm).GetField("recordItem",priv).GetValue(f);
        Console.WriteLine("ARMED "+menu.Text);
        Check(menu.Text.StartsWith("关闭录制") && menu.Text.Contains("前台 ") &&
              !menu.Text.Contains("跳跃") && !menu.Text.Contains("候选"),"recording menu shows state and time only");
        var presence=raw.GetType().GetField("presence",priv).GetValue(raw);
        var own=presence.GetType().GetMethod("Owns",priv);
        Check(!(bool)own.Invoke(presence,new object[]{(uint)System.Diagnostics.Process.GetCurrentProcess().Id}),"non-game PID rejected");
        var set=raw.GetType().GetMethod("SetActivity",priv);
        Action<long,int,bool> change=(ms,h,active)=>set.Invoke(raw,new object[]{ms,new IntPtr(h),active});
        change(100,1,true);
        Check(analyzer.Data.gameSeen,"simulated game focus");
        f.Refresh();
        Check(GetPixel(GetDC(f.Handle),11,11)==0x4763ff,"active red");
        change(160,2,false);
        change(200,1,true);
        change(320,2,false);
        Check(analyzer.Data.activeMs==180,"active time excludes background");
        Check(!((ToolStripMenuItem)typeof(MainForm).GetField("bindingItem",priv).GetValue(f)).Enabled,"binding edit disabled while recording");
        var parse=raw.GetType().GetMethod("Parse",priv);
        var d=Marshal.AllocHGlobal(32);
        Action<int,int,int,int,int> packet=(t,type,vk,bits,delta)=>{
            for(int i=0;i<32;i+=4)Marshal.WriteInt32(d,i,0);
            Marshal.WriteInt16(d,type==1?2:4,(short)bits);
            Marshal.WriteInt16(d,6,(short)(type==1?vk:delta));
            parse.Invoke(raw,new object[]{(long)t,type,d});
        };
        packet(500,1,65,0,0);
        packet(520,0,0,1024,-120);
        packet(535,1,66,0,0);
        packet(536,0,0,256,0);
        packet(537,0,0,512,0);
        packet(538,1,83,0,0);
        packet(540,0,0,1024,120);
        packet(550,0,0,1024,120);
        packet(558,1,65,1,0);
        packet(559,1,66,1,0);
        packet(560,1,68,0,0);
        packet(561,1,68,1,0);
        packet(562,1,83,1,0);

        typeof(MainForm).GetMethod("EndRecording",priv).Invoke(f,new object[]{false});
        Check(analyzer.Data.movementInputs==6 && analyzer.Data.jumpInputs==1,"count accepted movement inputs only");
        Check(analyzer.Total==1 && analyzer.Data.slices[0].attempts[0].events.Count==9,"binary packet parsing and key allowlist");
        Check(typeof(MainForm).GetField("input",priv).GetValue(f)==null,"manual stop unsubscribes");
        Check(analyzer.Data.primaryFirePresses==null && analyzer.Data.secondaryFirePresses==null,"fire key share off by default");
        Menu("fireStatsItem");
        var option=(ToolStripMenuItem)typeof(MainForm).GetField("fireStatsItem",priv).GetValue(f);
        Check(option.Checked,"opt in to fire key share");
        saved.Save();
        Menu("recordItem");
        raw=typeof(MainForm).GetField("input",priv).GetValue(f);
        analyzer=(Analyzer)typeof(MainForm).GetField("analysis",priv).GetValue(f);
        Check(!option.Enabled && analyzer.Data.secondaryFirePresses==0,"no presses yet, option locked during capture");
        change(1,1,true);
        // Left button and Mouse 5 down together. Ignore held repeats, count
        // the second physical press even while the other binding stays down.
        packet(10,0,0,257,0);packet(15,0,0,256,0);
        packet(20,0,0,512,0);packet(30,0,0,256,0);
        change(40,2,false);change(50,1,true);
        packet(60,0,0,256,0);packet(61,0,0,512,0);
        analyzer.Tick(1201000);
        typeof(MainForm).GetMethod("EndRecording",priv).Invoke(f,new object[]{false});
        Check(analyzer.Data.primaryFirePresses==1 && analyzer.Data.secondaryFirePresses==3 &&
              analyzer.Data.firingLurchCount==0,"fire counts across overlap, repeats, focus changes and discarded clips");
        Check(option.Enabled,"fire share editable after stop");
        Check(analyzer.Data.sgCounts==null && !analyzer.Data.showFire && !analyzer.Data.hasTapStats,"optional metrics default off");
        var options=(ToolStripMenuItem)typeof(MainForm).GetField("optional",priv).GetValue(f);
        options.DropDownItems[0].PerformClick();
        options.DropDownItems[2].PerformClick();
        options.DropDownItems[3].PerformClick();
        saved.adsToggle=saved.crouchToggle=true;
        saved.codes[0]=257;saved.codes[2]=256;saved.codes[7]=75;saved.Save();
        Menu("recordItem");
        raw=typeof(MainForm).GetField("input",priv).GetValue(f);
        analyzer=(Analyzer)typeof(MainForm).GetField("analysis",priv).GetValue(f);
        packet(10,0,0,4,0); packet(11,0,0,8,0);packet(12,0,0,256,0);
        packet(14,1,67,0,0);packet(16,1,67,1,0);
        packet(30,1,73,0,0);packet(35,1,75,0,0);packet(38,1,73,1,0);
        packet(40,0,0,1024,120);packet(50,1,75,1,0);packet(55,1,65,0,0);
        packet(60,0,0,1024,-120);packet(80,1,83,0,0);
        packet(81,0,0,512,0);packet(90,0,0,4,0);packet(91,0,0,8,0);
        packet(92,1,17,0,0);packet(93,1,17,1,0);
        Check(analyzer.Data.sgCounts.Sum()==0,"wheel and normal duck excluded from default SG");
        typeof(MainForm).GetMethod("EndRecording",priv).Invoke(f,new object[]{false});
        var item=analyzer.Data.slices[0].attempts.Single();
        Check(item.matched&&item.origin=="W"&&item.events.Single(z=>z.key=="↓").physical=="滚轮↑"&&item.events.Single(z=>z.key=="↑").physical=="滚轮↓","swapped wheels and secondary direction");
        Check(item.combat.Contains("开镜开火")&&item.events.Count(z=>z.key=="Ctrl"&&z.toggled)==2&&item.events.Count(z=>z.key=="ADS"&&z.toggled)==2,"toggle ADS, crouch and secondary mouse fire");
        Check(analyzer.Data.primaryFirePresses==0 && analyzer.Data.secondaryFirePresses==1,
              "fire share resets across recordings and counts secondary only");
        new Bindings{sgJump=74,sgCrouch=75,sgFps=240}.Save();
        Menu("recordItem");
        raw=typeof(MainForm).GetField("input",priv).GetValue(f);
        analyzer=(Analyzer)typeof(MainForm).GetField("analysis",priv).GetValue(f);
        change(20,1,true);
        packet(30,1,74,0,0);change(31,2,false);change(32,1,true);
        packet(34,1,75,0,0);packet(36,1,75,1,0);
        Check(analyzer.Data.primaryFirePresses==0 && analyzer.Data.secondaryFirePresses==null,"missing secondary binding distinguished from zero");
        Check(analyzer.Data.sgCounts.Sum()==0,"SG focus barrier");
        foreach(int ms in new[]{-34,-33,-1,0,4,33,34}){
            int t=1000+100*(ms+34);
            int first=ms<0?75:74,second=ms<0?74:75;
            packet(t,1,first,0,0);packet(t,1,first,0,0);
            packet(t+Math.Abs(ms),1,second,0,0);
            packet(t+40,1,first,1,0);packet(t+50,1,second,1,0);
        }
        analyzer.Tick(1201000);
        Check(analyzer.Data.sgCounts.Sum()==5&&new[]{0,32,33,37,66}.All(x=>analyzer.Data.sgCounts[x]==1)&&analyzer.Data.movementInputs==0,
              "SG ±33 ms inclusive, repeat filter, independent raw keys, no Lurch required");
        packet(1201100,1,74,0,0);packet(1201104,1,75,0,0);
        Check(analyzer.Data.sgCounts[37]==2,"SG survives slice trimming");
        typeof(MainForm).GetMethod("EndRecording",priv).Invoke(f,new object[]{false});
        Marshal.FreeHGlobal(d);
        new Bindings().Save();
        Menu("recordItem");
        raw=typeof(MainForm).GetField("input",priv).GetValue(f);
        analyzer=(Analyzer)typeof(MainForm).GetField("analysis",priv).GetValue(f);
        d=Marshal.AllocHGlobal(32);
        // Verify every bucket around one 144 Hz frame with the normal packet parser.
        for(int gap=1;gap<=12;gap++){
            int t=100*gap;
            packet(t,1,32,0,0);packet(t+gap,1,17,0,0);
            packet(t+20,1,17,1,0);packet(t+21,1,32,1,0);
        }
        Check(Enumerable.Range(1,12).All(i=>analyzer.Data.sgCounts[33+i]==1),
              "SG recorder resolves all 1 to 12 ms bins");
        packet(1300,1,32,0,0);packet(1306,1,17,0,0);
        Check(analyzer.Data.sgCounts[39]==2 && analyzer.Data.sgJump=="空格" && analyzer.Data.sgCrouch=="左 Ctrl","default space and left Ctrl at +6ms");
        Marshal.FreeHGlobal(d);
        typeof(MainForm).GetMethod("EndRecording",priv).Invoke(f,new object[]{false});
        Menu("recordItem");
        f.Close();bg.Close();
        Check(System.IO.Directory.GetFiles("Recordings","*.html").Length>=2,"auto save on exit");
        TrainingTests.Run();
        Console.WriteLine("OS "+Environment.OSVersion.Version);
    }
    [STAThread] static int Main(){
        Console.SetOut(new System.IO.StreamWriter("test.log"){AutoFlush=true});
        Console.WriteLine("started");
        try {Run();Console.WriteLine("PASS"); return 0;} catch(Exception e){Console.WriteLine(e);return 1;}
    }
}
