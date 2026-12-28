using System;
using System.Linq;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using ThoNohT.NohBoard.Movement;

class ArchiveTests
{
    static readonly Type archive=typeof(Analyzer).Assembly.GetType("ThoNohT.NohBoard.Movement.SequenceArchive");
    static object Call(Type type,string name,params object[] args){
        return type.GetMethod(name,BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,args);
    }
    static object Invoke(string name,params object[] args){return Call(archive,name,args);}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static string Key(Attempt a){
        return a.at+"|"+a.kind+"|"+string.Join("/",a.events.Select(e=>e.t+":"+e.key+":"+e.action+":"+e.state+":"+e.issue+":"+e.note));
    }
    [STAThread]
    static void Main(){
        string filename="hops.html";
        string id="20261228-120000-000-00001";
        string dir=Path.GetFullPath("Recordings");
        string path=Path.Combine(dir,"Sequences","Clip-"+id+"-1000.html");
        var session=(Session)Invoke("ReadReview",filename);
        {
            File.Copy(filename,Path.Combine(dir,"Apex-"+id+".html"),true);
            var first=session.slices[0].attempts;
            session.slices.Add(new Slice{attempts=first.Skip(2).ToList()});
            first.RemoveRange(2,first.Count-2);
        }
        var info=((IEnumerable<SequenceInfo>)Invoke("Groups",session,id)).Single(x=>x.at==1000);
        Check(info.jumps==4,"whole sequence");
        var expected=session.slices.SelectMany(s=>s.attempts).SkipWhile(a=>a.at!=info.at).Take(4).Select(Key).ToArray();
        var report=archive.Assembly.GetType("ThoNohT.NohBoard.Movement.Report");
        var used=(long)Call(report,"Used",dir)-(File.Exists(path)?new FileInfo(path).Length:0);
        const string note="test </script><script>alert(1)</script> & __SESSION_DATA__\n第二行";
        Invoke("Save",session,info,"favorite",note);
        var meta=(SequenceInfo)Invoke("ReadInfo",path);
        Check(meta.label=="favorite" && meta.note==note && meta.number==info.number,"metadata");
        Check((long)Call(report,"Used",dir)==used+new FileInfo(path).Length,"archive capacity");
        var saved=(Session)Invoke("ReadReview",path);
        Check(saved.history==null && saved.sgCounts==null && saved.slices.Single().attempts.Select(Key).SequenceEqual(expected),"grade or event changed");
        Invoke("Save",saved,meta,"blacklist",note);
        Check(((SequenceInfo)Invoke("ReadInfo",path)).label=="blacklist" && Directory.GetFiles(Path.GetDirectoryName(path),"Clip-"+id+"-*.html").Length==1,"reclassification");
        Check(!File.ReadAllText(path).Contains("<script>alert(1)</script>"),"HTML injection");
        var full=Path.Combine(dir,"Apex-full.html");
        using(var dummy=File.Create(full)){
            dummy.SetLength(100000000L-(long)Call(report,"Used",dir)+5000);
            try{Invoke("Save",saved,meta,"favorite","");throw new Exception("over limit");}
            catch(TargetInvocationException ex){if(!(ex.InnerException is IOException))throw;}
        }
        File.Delete(full);
        Check(((SequenceInfo)Invoke("ReadInfo",path)).label=="blacklist","quota must preserve existing clip");
        var window=archive.Assembly.GetType("ThoNohT.NohBoard.Movement.ArchiveWindow");
        foreach(var link in new[]{"apexmovement://archive/../1/favorite","apexmovement://archive/"+id+"/1000/delete","apexmovement://archive/"+id+"/1000/favorite?other"})
            Check(!(bool)Call(window,"HandleLink",link),"unsafe link");
        Console.WriteLine("PASS archive "+info.number+" "+info.jumps+" steps, atomic replacement, input fidelity, capacity, isolated data, note escaping, protocol allowlist");
    }
}
