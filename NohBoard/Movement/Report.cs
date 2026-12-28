// ApexMovement, 2026-12-27: full-session reviews, personal profiles and optional statistics.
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
        private sealed class CapacityException : IOException
        {
            internal CapacityException(string message) : base(message) {}
        }

        internal static bool IsFull(Exception error)
        {
            // Include Windows ERROR_DISK_FULL and ERROR_HANDLE_DISK_FULL.
            return error is CapacityException || error is IOException &&
                (error.HResult==unchecked((int)0x80070070) || error.HResult==unchecked((int)0x80070027));
        }
        internal const long Limit=100000000;
        internal static string Folder => string.IsNullOrWhiteSpace(Ui.Current.RecordingFolder)
            ? Path.Combine(Constants.DataPath,"Recordings") : Path.GetFullPath(Ui.Current.RecordingFolder);
        internal static long Used(string folder)
        {
            if(!Directory.Exists(folder))return 0;
            var files=new DirectoryInfo(folder).EnumerateFiles("Apex-*.html");
            var clips=new DirectoryInfo(Path.Combine(folder,"Sequences"));
            if(clips.Exists)files=files.Concat(clips.EnumerateFiles("Clip-*.html"));
            return files.Sum(f=>f.Length);
        }
        internal static void CheckCapacity(string folder,long additional)
        {
            if(Used(folder)+additional>Limit)
                throw new CapacityException(Ui.T("100 MB review limit reached. Move existing reviews or choose another folder. No files were removed.",
                    "复盘已达 100 MB 上限。请移走已有复盘或更换录制目录。未删除任何文件。"));
        }
        internal static string Usage()
        {
            try{return (Used(Folder)/1000000d).ToString("0.00")+" / 100 MB";}
            catch(Exception){return Ui.T("Unavailable","不可用");}
        }
        internal string Destination => Path.Combine(Folder,Path.GetFileName(FileName));
        public readonly string FileName;
        private Task writing=Task.FromResult(0);
        public Report()
        {
            Directory.CreateDirectory(Folder);
            FileName=Path.Combine(Folder,"Apex-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+"-"+Guid.NewGuid().ToString("N").Substring(0,5)+".html");
        }
        public void Save(Session data,bool wait)
        {
            if(data.history==null)data.history=Performance.Load();
            Directory.CreateDirectory(Folder);
            var target=Destination;
            // Only closed slices are copied. Never serialize the rolling input buffer.
            var snapshot=new Session {started=data.started, duration=data.duration, finished=data.finished,
                                     gameSeen=data.gameSeen, detectedGame=data.detectedGame,
                                     activeMs=data.activeMs, movementInputs=data.movementInputs,
                                     showFire=data.showFire,history=data.history,hasTapStats=data.hasTapStats,tapAttempts=data.tapAttempts,tapConflicts=data.tapConflicts,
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
                if(!snapshot.finished)
                {
                    var matches=snapshot.slices.SelectMany(s=>s.attempts).Where(a=>a.matched).ToList();
                    snapshot.lurchCount=matches.Count;
                    snapshot.firingLurchCount=matches.Count(a=>a.fired);
                }
                Write(snapshot,target);
                if(wait)data.performance=snapshot.performance;
            });
            if(wait) writing.GetAwaiter().GetResult();
        }
        public void CheckWrite() { if(writing.IsFaulted) writing.GetAwaiter().GetResult(); }
        internal static string ProfilePage()
        {
            var path=Path.Combine(Constants.DataPath,"ApexMovement.profile.html");
            var snapshot=new Session { started="", finished=true, profileOnly=true, performance=Performance.Load() };
            Render(snapshot,path);
            return path;
        }
        internal static void Write(Session data,string path)
        {
            data.performance=new Performance();
            data.performance.Add(data);
            Render(data,path);
        }
        internal static void Render(Session data,string path,SequenceInfo clip=null)
        {
            string template;
            using(var reader=new StreamReader(typeof(Report).Assembly.GetManifestResourceStream("Movement.Review.html")))
                template=reader.ReadToEnd();
            foreach(var extension in new[]{"js","css"})
                using(var reader=new StreamReader(typeof(Report).Assembly.GetManifestResourceStream("Movement.Session."+extension)))
                    template=template.Replace("__SESSION_"+extension.ToUpperInvariant()+"__",reader.ReadToEnd());
            // Expand trusted bilingual template text only, before inserting session JSON.
            template=System.Text.RegularExpressions.Regex.Replace(template,@"⟦([^|⟧]*)\|([^⟧]*)⟧",
                match=>Ui.T(match.Groups[1].Value,match.Groups[2].Value));
            string json;
            using(var ms=new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(Session),new DataContractJsonSerializerSettings{MaxItemsInObjectGraph=int.MaxValue}).WriteObject(ms,data);
                json=Encoding.UTF8.GetString(ms.ToArray()).Replace("<","\\u003c");
            }
            var html=template.Replace("__SESSION_DATA__",json);
            // Insert user text last. It must not be expanded as a template.
            if(clip!=null)
            {
                var pos=html.IndexOf("<script id=\"data\"",StringComparison.Ordinal);
                html=html.Insert(pos,SequenceArchive.Header(clip));
            }
            var encoding=new UTF8Encoding(false);
            var tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            var dir=Path.GetDirectoryName(Path.GetFullPath(path));
            if(clip!=null)dir=Path.GetDirectoryName(dir);
            try
            {
                File.WriteAllText(tmp,html,encoding);
                // The protocol handler can save a clip while the overlay writes a checkpoint.
                using(var gate=new System.Threading.Mutex(false,@"Local\ApexMovementReviewStorage"))
                {
                    try{if(!gate.WaitOne(5000))throw new IOException(Ui.T("Storage is busy","存储正在使用中"));}
                    catch(System.Threading.AbandonedMutexException){}
                    try
                    {
                        if(!data.profileOnly)CheckCapacity(dir,new FileInfo(tmp).Length-(File.Exists(path)?new FileInfo(path).Length:0));
                        if(File.Exists(path))File.Replace(tmp,path,null);
                        else File.Move(tmp,path);
                    }
                    finally{gate.ReleaseMutex();}
                }
            }
            finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
}
