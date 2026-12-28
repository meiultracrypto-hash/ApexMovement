// ApexMovement, 2026-12-28. User-curated samples, separate from scoring and learning.
namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Runtime.Serialization.Json;
    using System.Text;
    using System.Text.RegularExpressions;

    public sealed class SequenceInfo
    {
        public string source, label, note, route;
        public long at;
        public int number, jumps;
        internal string PathName => Path.Combine(SequenceArchive.Folder,"Clip-"+source+"-"+at+".html");
        internal string Time => (at/60000).ToString("00")+":"+((at/1000)%60).ToString("00")+"."+(at%1000).ToString("000");
        internal string Date => source.Substring(0,4)+"-"+source.Substring(4,2)+"-"+source.Substring(6,2)+" "+
            source.Substring(9,2)+":"+source.Substring(11,2)+":"+source.Substring(13,2);
    }

    internal static class SequenceArchive
    {
        internal const string Id=@"[0-9]{8}-[0-9]{6}-[0-9]{3}-[0-9a-f]{5}";
        internal static string Folder => Path.Combine(Report.Folder,"Sequences");
        internal static InvalidDataException Invalid() => new InvalidDataException(Ui.T(
            "No compatible sequence found. Select the original ApexMovement review.","找不到可用的序列，请选择原始 ApexMovement 复盘。"));
        private const string Meta="<script id=\"clip\" type=\"application/json\">";
        private const string Data="<script id=\"data\" type=\"application/json\">";
        internal static string Header(SequenceInfo info)
        {
            using(var buffer=new MemoryStream())
            {
                new DataContractJsonSerializer(typeof(SequenceInfo)).WriteObject(buffer,info);
                return Meta+Encoding.UTF8.GetString(buffer.ToArray()).Replace("<","\\u003c")+"</script>\n";
            }
        }

        // Read the embedded JSON only. Never run a script from an imported review.
        private static T Read<T>(string file,string marker)
        {
            using(var stream=File.OpenRead(file))
            {
                if(stream.Length>Report.Limit)throw Invalid();
                using(var reader=new StreamReader(stream,Encoding.UTF8))
                {
                    string line;
                    while((line=reader.ReadLine())!=null)
                    {
                        if(!line.StartsWith(marker,StringComparison.Ordinal))continue;
                        int end=line.IndexOf("</script>",marker.Length,StringComparison.Ordinal);
                        if(end<0)throw Invalid();
                        var bytes=Encoding.UTF8.GetBytes(line.Substring(marker.Length,end-marker.Length));
                        using(var ms=new MemoryStream(bytes))
                            return (T)new DataContractJsonSerializer(typeof(T),
                                new DataContractJsonSerializerSettings{MaxItemsInObjectGraph=int.MaxValue}).ReadObject(ms);
                    }
                }
            }
            throw Invalid();
        }
        internal static SequenceInfo ReadInfo(string file)
        {
            var info=Read<SequenceInfo>(file,Meta);
            if(info==null || !Regex.IsMatch(info.source??"",@"\A"+Id+@"\z") || info.at<0 ||
                (info.label!="favorite" && info.label!="blacklist") ||
                !String.Equals(info.PathName,file,StringComparison.OrdinalIgnoreCase))throw Invalid();
            return info;
        }
        internal static Session ReadReview(string file)
        {
            var data=Read<Session>(file,Data);
            if(data==null || data.slices==null || data.profileOnly || data.slices.Any(s=>s==null||s.attempts==null))throw Invalid();
            return data;
        }
        // Mirror Review.html membership over the entire session, including slice boundaries.
        private static bool Joined(Attempt a,Attempt b)
        {
            return b.link==1 && (a.matched||a.hop) && (b.matched||b.hop) && b.at>=a.at && b.at-a.at<=800;
        }
        internal static IEnumerable<SequenceInfo> Groups(Session data,string source)
        {
            if(!Regex.IsMatch(source??"",@"\A"+Id+@"\z"))throw Invalid();
            var all=data.slices.SelectMany(s=>s.attempts).ToArray();
            int number=0;
            for(int i=0;i<all.Length;)
            {
                int first=i++;
                while(i<all.Length && Joined(all[i-1],all[i]))i++;
                if(i-first<2)continue;
                yield return new SequenceInfo{source=source,at=all[first].at,number=++number,jumps=i-first,
                    route=string.Join("  ·  ",all.Skip(first).Take(i-first).Select(a=>a.origin+"→"+a.finish))};
            }
        }
        internal static void Save(Session data,SequenceInfo info,string label,string note)
        {
            if(label!="favorite" && label!="blacklist" || note==null || note.Length>500)throw Invalid();
            var group=Groups(data,info.source).FirstOrDefault(g=>g.at==info.at);
            if(group==null || group.jumps!=info.jumps)throw Invalid();
            var steps=data.slices.SelectMany(s=>s.attempts).SkipWhile(a=>a.at!=info.at).Take(group.jumps).ToList();
            var end=steps.Last().at+Math.Max(400,steps.Last().end);
            var sample=new Session{started=data.started??"",duration=end,gameSeen=true,finished=true,
                primaryKeys=data.primaryKeys,hasCombat=data.hasCombat,showFire=data.showFire,sgFps=data.sgFps,
                tapReleaseMs=data.tapReleaseMs,lurchCount=steps.Count(a=>a.matched),
                firingLurchCount=steps.Count(a=>a.matched && a.fired)};
            sample.slices.Add(new Slice{attempts=steps,duration=end});
            sample.performance=new Performance();
            sample.performance.Add(sample);
            group.number=info.number;
            group.label=label;
            group.note=note.Trim();
            Directory.CreateDirectory(Folder);
            Report.Render(sample,group.PathName,group);
        }
    }
}
