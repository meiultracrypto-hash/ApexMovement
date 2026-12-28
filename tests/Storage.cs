using System;
using System.IO;
using System.Reflection;
using ThoNohT.NohBoard.Movement;
class Storage {
  static readonly Type profile=typeof(Analyzer).Assembly.GetType("ThoNohT.NohBoard.Movement.TapProfile");
  static object Profile(Session data){
    var settings=profile.GetMethod("Load",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,null);
    profile.GetMethod("Apply",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(settings,new object[]{data});
    return settings;
  }
  static void Complete(object settings,Session data){
    if(!(bool)profile.GetMethod("Complete",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(settings,new object[]{data}))throw new Exception("profile save");
  }
  static void Calibrate(int latency,int count){
    var a=new Analyzer();var settings=Profile(a.Data);
    for(int n=0;n<count;n++){
      int t=n*1000;
      a.Input(t,"W","down");a.Input(t+5,"↓","wheel",-120);a.Input(t+10,"↑","wheel",120);
      a.Input(t+10+latency,"W","up");a.Input(t+12+latency,"↑","wheel",120);
    }
    int threshold=a.Data.tapReleaseMs;
    Complete(settings,a.Data);
    var interim=new Session();Profile(interim);
    if(interim.tapSamples!=a.Data.tapSamples)throw new Exception("checkpoint learned");
    a.Finish(count*1000+990);Complete(settings,a.Data);Complete(settings,a.Data);
    if(threshold!=a.Data.tapReleaseMs)throw new Exception("mutated current report");
  }
  static void Learning(){
    var s=new Session();
    Calibrate(10,6);Calibrate(10,6);Calibrate(10,7);Calibrate(110,10);
    Profile(s);
    if(s.tapReleaseMs!=40||s.tapReviews!=3||s.tapSamples!=19)throw new Exception("cold start, second burst or retry");
    Calibrate(10,1);Profile(s);
    if(s.tapReleaseMs!=38||s.tapSamples!=20)throw new Exception("first step");
    for(int n=0;n<14;n++)Calibrate(10,10);
    Profile(s);
    if(s.tapReleaseMs!=20||s.tapReviews!=12||s.tapSamples!=120)throw new Exception("rolling floor");
    for(int n=0;n<26;n++)Calibrate(70,10);
    Profile(s);
    if(s.tapReleaseMs!=65)throw new Exception("upward adaptation and ceiling");
    File.WriteAllText("ApexMovement.tap.json","{");
    Profile(s);
    if(s.tapReleaseMs!=40||s.tapSamples!=0)throw new Exception("invalid profile fallback");
    Console.WriteLine("PASS adaptive threshold, full sessions only, rolling bounds, persistence, corruption fallback");
  }
  static void Main() {
    try{
      Learning();
      var a=new Analyzer();
      var t=typeof(Analyzer).Assembly.GetType("ThoNohT.NohBoard.Movement.Report");
      var report=Activator.CreateInstance(t);
      var save=t.GetMethod("Save");
      var filename=(string)t.GetField("FileName").GetValue(report);
      a.Data.started="模拟存储测试";
      for(int i=0;i<8;i++) {
        for(int j=0;j<30+i;j++) {
          long start=i*300000L+(j+1)*3000;
          a.Input(start-10,"A","down");a.Input(start,"↓","wheel",-120);a.Input(start+29,"S","down");
          a.Input(start+35,"A","up");
          a.Input(start+50,"D","down");
          a.Input(start+65,"↑","wheel",120);a.Input(start+80,"↑","wheel",120);
          a.Input(start+120,"D","up");a.Input(start+135,"S","up");
        }
        a.Tick((i+1)*300000L+900);
        if(i%4==3)save.Invoke(report,new object[]{a.Data,false});
      }
      a.Finish(2400000+1920);
      save.Invoke(report,new object[]{a.Data,true});
      if(a.Total!=268 || a.Data.slices.Count!=9 || !File.ReadAllText(filename).Contains("\"finished\":true") || File.Exists(filename+".tmp")) throw new Exception("unexpected result");
      var flags=BindingFlags.Static|BindingFlags.NonPublic;
      var load=typeof(Performance).GetMethod("Load",flags);
      var done=typeof(Performance).GetMethod("Complete",flags);
      var count=((Performance)load.Invoke(null,null)).actions;
      if(a.Data.performance.actions!=268 || a.Data.history.actions!=count)throw new Exception("history snapshot");
      for(int i=0;i<2;i++)done.Invoke(null,new object[]{a.Data});
      if(((Performance)load.Invoke(null,null)).actions!=count+268)throw new Exception("history retry");
      var reset=typeof(Performance).GetMethod("ResetIfOutdated",flags);
      string current=File.ReadAllText("ApexMovement.profile.json");
      reset.Invoke(null,null);
      if(File.ReadAllText("ApexMovement.profile.json")!=current)throw new Exception("reset current scoring model");
      string tapBefore=File.ReadAllText("ApexMovement.tap.json");
      File.WriteAllText("ApexMovement.profile.json",current.Replace("\"version\":2","\"version\":1"));
      File.WriteAllText("ApexMovement.profile.html","legacy");
      reset.Invoke(null,null);
      var empty=(Performance)load.Invoke(null,null);
      if(empty.actions!=0 || empty.version!=2 || !File.ReadAllText("ApexMovement.profile.json").Contains("\"version\":2") ||
          File.ReadAllText("ApexMovement.profile.html")=="legacy" || !File.Exists(filename) ||
          File.ReadAllText("ApexMovement.tap.json")!=tapBefore)throw new Exception("reset boundary");
      File.WriteAllText("ApexMovement.profile.json",current);
      Console.WriteLine("PASS scoring migration resets old Lurch profiles only once");
      var check=t.GetMethod("CheckCapacity",flags);
      var folder=Path.GetDirectoryName(filename);
      var free=100000000L-(long)t.GetMethod("Used",flags).Invoke(null,new object[]{folder});
      check.Invoke(null,new object[]{folder,free});
      try{check.Invoke(null,new object[]{folder,free+1});throw new Exception("capacity exceeded");}
      catch(TargetInvocationException ex){if(!(ex.InnerException is IOException))throw;}
      if(!File.Exists(filename))throw new Exception("lost report");
      var ui=typeof(Analyzer).Assembly.GetType("ThoNohT.NohBoard.Ui");
      var pref=ui.GetMethod("Save",flags);
      foreach(var dir in new[]{Path.GetFullPath("Custom"),""}){
        pref.Invoke(null,new object[]{false,true,false,null,null,null,dir});
        var actual=(string)t.GetProperty("Folder",flags).GetValue(null);
        if(Path.GetFullPath(actual)!=Path.GetFullPath(dir==""?folder:dir))throw new Exception("folder fallback");
      }
      var secondary=typeof(Analyzer).GetMethod("Secondary",BindingFlags.Instance|BindingFlags.NonPublic);
      foreach(long at in new long[]{1,100,409,410}){
        var b=new Analyzer();
        b.Input(0,"Fire","down");
        if(at==1)secondary.Invoke(b,new object[]{at,true});
        b.Input(5,"A","down");b.Input(10,"↓","wheel",-120);b.Input(39,"S","down");
        b.Input(45,"A","up");b.Input(60,"D","down");b.Input(75,"↑","wheel",120);
        if(at!=1)secondary.Invoke(b,new object[]{at,true});
        secondary.Invoke(b,new object[]{at+120,false});
        b.Finish(900);
        var action=b.Data.slices[0].attempts[0];
        if(!action.complete||!action.fired||action.secondaryFire!=(at<410))throw new Exception("secondary overlap "+at);
      }
      Console.WriteLine("PASS profile retry, 100 MB boundary, custom folder and secondary fire overlap");
      Console.WriteLine("PASS checkpoint replace x2, final tail, simulated 40 min, "+a.Total+" retained events, "+new FileInfo(filename).Length+" bytes");
    }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
  }
}
