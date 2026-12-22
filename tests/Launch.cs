using System;
using System.Runtime.InteropServices;
using System.IO;
class Launch {
    [DllImport("user32.dll",SetLastError=true)] static extern IntPtr CreateDesktop(string name,IntPtr dev,IntPtr mode,uint flags,uint access,IntPtr attr);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    public struct SI { public int cb;public string reserved,desktop,title;public int x,y,w,h,cols,rows,fill,flags;public short show,res;public IntPtr r,input,output,error; }
    [StructLayout(LayoutKind.Sequential)]
    public struct PI {public IntPtr process,thread;public uint pid,tid;}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool CreateProcess(string app,string cmd,IntPtr pa,IntPtr ta,bool inherit,uint flags,IntPtr env,string dir,ref SI si,out PI pi);
    [DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr handle,uint ms);
    [DllImport("kernel32.dll")]static extern bool TerminateProcess(IntPtr handle,uint code);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr process, out uint code);
    static int Main(){
        var si =new SI{cb=Marshal.SizeOf(typeof(SI)),desktop="NohBoardTest"+Guid.NewGuid().ToString("N")};
        var desk=CreateDesktop(si.desktop,IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);
        PI pi;
        if(desk==IntPtr.Zero || !CreateProcess(Path.GetFullPath("Test.exe"),null,IntPtr.Zero,IntPtr.Zero,false,0x8000000,IntPtr.Zero,Environment.CurrentDirectory,ref si,out pi)){Console.WriteLine("error "+Marshal.GetLastWin32Error());return 1;}
        if(WaitForSingleObject(pi.process,45000)!=0){Console.WriteLine("Timeout");TerminateProcess(pi.process,1);return 1;}
        uint code;
        return GetExitCodeProcess(pi.process, out code) ? (int)code : 1;
    }
}
