using System;
using System.IO;
using System.Reflection;
using ThoNohT.NohBoard.Movement;
class Storage {
  static void Main() {
    try{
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
      if(a.Total!=204 || a.Data.slices.Count!=7 || !File.ReadAllText(filename).Contains("\"finished\":true") || File.Exists(filename+".tmp")) throw new Exception("unexpected result");
      Console.WriteLine("PASS checkpoint replace x2, final tail, simulated 40 min, "+a.Total+" retained events, "+new FileInfo(filename).Length+" bytes");
    }catch(Exception e){Console.WriteLine(e);Environment.ExitCode=1;}
  }
}
