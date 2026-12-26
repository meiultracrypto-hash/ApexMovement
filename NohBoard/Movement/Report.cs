// ApexMovement, 2026-12-26: support single-file startup, embedded assets and user data paths.
namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Runtime.Serialization.Json;
    using System.Text;
    using System.Threading.Tasks;

    internal sealed class Report
    {
        public static readonly string Folder = Path.Combine(Constants.DataPath,"Recordings");
        public readonly string FileName;
        private Task writing=Task.FromResult(0);
        public Report()
        {
            Directory.CreateDirectory(Folder);
            FileName=Path.Combine(Folder,"Apex-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,5)+".html");
        }
        public void Save(Session data,bool wait)
        {
            // Only closed slices are copied. Never serialize the rolling input buffer.
            var snapshot=new Session {started=data.started, duration=data.duration, finished=data.finished,
                                     gameSeen=data.gameSeen, detectedGame=data.detectedGame,
                                     activeMs=data.activeMs, movementInputs=data.movementInputs,
                                     hasTapStats=data.hasTapStats,tapAttempts=data.tapAttempts,tapConflicts=data.tapConflicts,
                                     tapReleaseMs=data.tapReleaseMs,tapReviews=data.tapReviews,
                                     tapSamples=data.tapSamples,tapExcluded=data.tapExcluded,
                                     sgCounts=data.sgCounts==null?null:data.sgCounts.ToArray(),sgFps=data.sgFps,
                                     sgJump=data.sgJump,sgCrouch=data.sgCrouch,
                                     primaryKeys=data.primaryKeys,hasCombat=data.hasCombat,
                                     primaryFirePresses=data.primaryFirePresses,secondaryFirePresses=data.secondaryFirePresses,
                                     lurchCount=data.lurchCount,firingLurchCount=data.firingLurchCount,
                                     jumpInputs=data.jumpInputs, slices=data.slices.ToList()};
            var previous=writing;
            writing=Task.Run(() =>
            {
                try {previous.GetAwaiter().GetResult();} catch { /* The new snapshot supersedes the previous one. */ }
                Write(snapshot,FileName);
            });
            if(wait) writing.GetAwaiter().GetResult();
        }
        public void CheckWrite() { if(writing.IsFaulted) writing.GetAwaiter().GetResult(); }
        internal static void Write(Session data,string path)
        {
            string template;
            using(var reader=new StreamReader(typeof(Report).Assembly.GetManifestResourceStream("Movement.Review.html")))
                template=reader.ReadToEnd();
            // Expand trusted bilingual template text only, before inserting session JSON.
            template=System.Text.RegularExpressions.Regex.Replace(template,@"⟦([^|⟧]*)\|([^⟧]*)⟧",
                match=>Ui.T(match.Groups[1].Value,match.Groups[2].Value));
            string json;
            using(var ms=new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(Session),new DataContractJsonSerializerSettings{MaxItemsInObjectGraph=int.MaxValue}).WriteObject(ms,data);
                json=Encoding.UTF8.GetString(ms.ToArray()).Replace("<","\\u003c");
            }
            var tmp=path+".tmp";
            File.WriteAllText(tmp,template.Replace("__SESSION_DATA__",json),new UTF8Encoding(false));
            if(File.Exists(path)) File.Replace(tmp,path,null);
            else File.Move(tmp,path);
        }
    }
}
