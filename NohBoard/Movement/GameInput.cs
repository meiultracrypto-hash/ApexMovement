// ApexMovement, 2026-12-27: full-session reviews, personal profiles and optional statistics.
namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.Diagnostics;
    using System.Runtime.InteropServices;
    using System.Windows.Forms;

    // A separate message-only window stays alive across overlay style changes.
    // Subscribe only during recording. Never suppress or replay input.
    internal sealed class GameInput : NativeWindow, IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct Device
        {
            public ushort page,usage;
            public uint flags;
            public IntPtr target;
        }
        [DllImport("user32.dll", SetLastError=true)]
        static extern bool RegisterRawInputDevices(Device[] devices,uint count,uint size);
        [DllImport("user32.dll")]
        static extern uint GetRawInputData(IntPtr handle,uint command,IntPtr data,ref uint size,uint header);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint id);

        private readonly Analyzer analyzer;
        private readonly Bindings bindings;
        private readonly GlideStats glides=new GlideStats();
        private readonly HashSet<int> pressed=new HashSet<int>();
        private readonly HashSet<string> toggled=new HashSet<string>();
        private static readonly int[] MouseButtons={1,2,4,5,6};
        private readonly Stopwatch clock=Stopwatch.StartNew();
        private IntPtr buffer, foreground;
        private readonly ApexPresence presence = new ApexPresence();
        private long activeSince;
        internal bool Running => presence.Running;
        internal string GameName => presence.GameName;
        internal uint GameId => presence.GameId;
        internal bool GameEnded {get;private set;}
        internal long ActiveTime => analyzer.Data.activeMs +
            (Active ? Math.Max(0,Elapsed-activeSince) : 0);
        private long lastCheck = -2000;
        private bool subscribed;
        internal bool Active {get;private set;}
        public long Elapsed => clock.ElapsedMilliseconds;

        private bool Register(bool add)
        {
            var flags=add ? 0x100u : 1u; // RIDEV_INPUTSINK / RIDEV_REMOVE
            var hwnd=add ? Handle : IntPtr.Zero;
            var devices=new[] { new Device{ page=1,usage=2,flags=flags,target=hwnd },
                                new Device{ page=1,usage=6,flags=flags,target=hwnd } };
            return RegisterRawInputDevices(devices,2,(uint)Marshal.SizeOf(typeof(Device)));
        }

        internal GameInput(Analyzer target)
        {
            analyzer=target;bindings=Bindings.Load();
            analyzer.Data.primaryKeys=bindings.PrimaryLabels();
            if(Ui.Current.TrackFireKeys)
            {
                analyzer.Data.primaryFirePresses=0;
                if(bindings.codes[Array.IndexOf(Bindings.Roles,"Fire")*2+1]!=0)
                    analyzer.Data.secondaryFirePresses=0;
            }
            analyzer.Data.showFire=Ui.Current.FireShare;
            analyzer.Data.hasTapStats=Ui.Current.TapStats;
            if(Ui.Current.GlideStats)analyzer.Data.sgCounts=glides.Counts;
            analyzer.Data.sgFps=bindings.sgFps;
            analyzer.Data.sgJump=Bindings.Display(bindings.sgJump);
            analyzer.Data.sgCrouch=Bindings.Display(bindings.sgCrouch);
            try
            {
                CreateHandle(new CreateParams { Parent = new IntPtr(-3) });
                buffer=Marshal.AllocHGlobal(128);
                subscribed=Register(true);
                if (!subscribed) throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            catch { Dispose(); throw; }
        }

        private bool CheckFocus(long time)
        {
            var current=GetForegroundWindow();
            if(current!=foreground || time-lastCheck>=1000)
            {
                uint pid=0;
                if(current!=IntPtr.Zero) GetWindowThreadProcessId(current,out pid);
                // Do not enumerate processes on every tick during gameplay.
                if(current!=foreground || !Active || !presence.Owns(pid))
                {
                    RefreshGame();
                }
                lastCheck=time;
                SetActivity(time,current,presence.Owns(pid));
            }
            return Active;
        }

        private void SetActivity(long time,IntPtr window,bool game)
        {
            if(Active && (!game || window!=foreground))
            {
                analyzer.Data.activeMs+=Math.Max(0,time-activeSince);
                analyzer.ResetFocus(time);glides.BreakPair();pressed.Clear();toggled.Clear();
                Active=false;
            }
            foreground=window;
            if(!Active && game)
            {
                activeSince=time;
                Active=true;
                analyzer.Data.gameSeen=true;
            }
        }

        private bool gameObserved;
        internal void ExpectGame(){gameObserved=true;}

        internal void RefreshGame()
        {
            if(!presence.Refresh())return;
            if(Running)
            {
                gameObserved=true;
                analyzer.Data.detectedGame=GameName;
            }
            else if(gameObserved)GameEnded=true;
        }

        internal void Poll()
        {
            long t=Elapsed;
            CheckFocus(t);
            analyzer.Tick(t);
        }

        protected override void WndProc(ref Message m)
        {
            if(m.Msg==0x00FF && subscribed)
            {
                // Sample once on delivery, before focus checks or decoding. All edges in
                // one packet share this millisecond, even if processing takes longer.
                long time=Elapsed;
                if(CheckFocus(time))
                {
                    uint bytes=128, header=(uint)(8+2*IntPtr.Size);
                    var read=GetRawInputData(m.LParam,0x10000003,buffer,ref bytes,header);
                    if(read<=128 && read>=header+16)
                        Parse(time,Marshal.ReadInt32(buffer),IntPtr.Add(buffer,(int)header));
                }
            }
            base.WndProc(ref m);
        }

        private void Dispatch(long t,int code,bool down,int delta=0)
        {
            if(code<=0||code==255)return;
            // No recording slice, Lurch or action binding is required for an SG candidate.
            if(analyzer.Data.sgCounts!=null && (code==bindings.sgJump || code==bindings.sgCrouch))
                glides.Edge(code==bindings.sgJump,down,delta!=0,unchecked((int)t));
            int pos=Array.IndexOf(bindings.codes,code);
            if(pos<0)return;
            string role=Bindings.Roles[pos/2];
            if(delta==0){
                if(down?!pressed.Add(code):!pressed.Remove(code))return;
            }
            if(pos<4){
                if(down)analyzer.Input(t,role,"wheel",delta,Bindings.Display(code));
                return;
            }
            if(bindings.Toggle(role)){
                if(!down)return;
                bool on=toggled.Add(role);
                if(!on)toggled.Remove(role);
                analyzer.Input(t,role,on?"down":"up",0,Bindings.Display(code),true);
                return;
            }
            // Count physical presses after repeat filtering, before merging held bindings.
            if(role=="Fire" && pos%2==1 && analyzer.Data.secondaryFirePresses.HasValue)analyzer.Secondary(t,down);
            if(down && role=="Fire" && analyzer.Data.primaryFirePresses.HasValue)
            {
                if(pos%2==0)analyzer.Data.primaryFirePresses++;
                else analyzer.Data.secondaryFirePresses++;
            }
            // Both bindings may be held. Releasing just one must not lift the action.
            if(pressed.Contains(bindings.codes[pos^1]))return;
            analyzer.Input(t,role,down?"down":"up",0,Bindings.Display(code));
        }

        internal void Parse(long t,int type,IntPtr data)
        {
            if(type==1){
                int flags=Marshal.ReadInt16(data,2);
                int vk=Bindings.VirtualKey(Marshal.ReadInt16(data,6),Marshal.ReadInt16(data,0),(flags&2)!=0);
                Dispatch(t,vk,(flags&1)==0);
            }else if(type==0){
                int buttons=Marshal.ReadInt16(data,4);
                if(buttons==0)return;
                for(int i=0;i<MouseButtons.Length;i++){
                    if((buttons&(1<<(2*i)))!=0)Dispatch(t,MouseButtons[i],true);
                    if((buttons&(2<<(2*i)))!=0)Dispatch(t,MouseButtons[i],false);
                }
                if((buttons&0x400)!=0){
                    int delta=Marshal.ReadInt16(data,6);
                    if(delta!=0)Dispatch(t,delta>0?Bindings.Up:Bindings.Down,true,delta);
                }
            }
        }

        public void Dispose()
        {
            if(subscribed)
            {
                subscribed=false;
                Register(false);
                SetActivity(Elapsed,IntPtr.Zero,false);
            }
            if(Handle!=IntPtr.Zero) DestroyHandle();
            if(buffer!=IntPtr.Zero) {Marshal.FreeHGlobal(buffer);buffer=IntPtr.Zero;}
        }
    }

    // Find game instances in this login session, independent of window focus.
    // The process snapshot provides names and IDs even for a protected game.
    internal sealed class ApexPresence
    {
        private static readonly HashSet<string> Names = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "r5apex", "r5apex_dx11", "r5apex_dx12", "r5apex_dx12_beta"
        };
        private readonly Dictionary<uint,string> games = new Dictionary<uint,string>();
        private static readonly int SessionId = GetSessionId();
        private static int GetSessionId()
        {
            using(var current=Process.GetCurrentProcess()) return current.SessionId;
        }
        internal bool Running => games.Count>0;
        internal uint GameId {get;private set;}
        internal string GameName {get;private set;}
        internal bool Owns(uint id) => id!=0 && games.ContainsKey(id);

        // A failed snapshot must never be mistaken for a game exit.
        internal bool Refresh()
        {
            Process[] snapshot;
            try {snapshot=Process.GetProcesses();}
            catch(InvalidOperationException) {return false;}
            catch(Win32Exception) {return false;}
            games.Clear();
            GameName=null;
            uint previous=GameId;
            GameId=0;
            foreach(var p in snapshot)
            using(p)
            {
                try
                {
                    if(!Names.Contains(p.ProcessName) || p.SessionId!=SessionId)continue;
                    games[(uint)p.Id]=p.ProcessName;
                    if(GameId==0 || previous==(uint)p.Id)GameId=(uint)p.Id;
                }
                catch(InvalidOperationException) { } // Process exited during enumeration.
                catch(Win32Exception) { }
            }
            if(Running)GameName=games[GameId]+".exe";
            return true;
        }
    }
}
