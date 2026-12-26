// ApexMovement, 2026-12-26: support single-file startup, embedded assets and user data paths.
namespace ThoNohT.NohBoard.Movement
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Runtime.Serialization;
    using System.Runtime.Serialization.Json;

    // Per-installation history. Only a latency histogram per contributing recording
    // is retained. No key events, timestamps, file names or game identifiers.
    [DataContract]
    internal sealed class TapProfile
    {
        internal const int DefaultMs=40, BurstMs=75;
        private const int Window=12, MinReviews=3, MinSamples=20, Step=2;
        private static readonly string FileName=Path.Combine(Constants.DataPath,"ApexMovement.tap.json");
        [DataMember] private int threshold=DefaultMs;
        [DataMember] private List<int[]> history=new List<int[]>();

        internal static TapProfile Load()
        {
            try
            {
                using(var stream=File.OpenRead(FileName))
                {
                    if(stream.Length>65536)return new TapProfile();
                    var profile=(TapProfile)new DataContractJsonSerializer(typeof(TapProfile)).ReadObject(stream);
                    if(profile!=null && profile.threshold>=20 && profile.threshold<=65 &&
                        profile.history!=null && profile.history.Count<=Window &&
                        profile.history.All(h=>h!=null && h.Length==BurstMs+1 &&
                            h.All(n=>n>=0 && n<=1000000) && h.Sum()>0))return profile;
                }
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
            catch(SerializationException) { }
            return new TapProfile();
        }

        internal void Apply(Session data)
        {
            data.tapReleaseMs=threshold;
            data.tapReviews=history.Count;
            data.tapSamples=history.Sum(h=>h.Sum());
        }

        internal bool Complete(Session data)
        {
            if(!data.finished || data.learned || !data.releaseBins.Any(n=>n!=0))return true;
            var next=new TapProfile { threshold=threshold, history=history.Concat(new[]{data.releaseBins}).ToList() };
            if(next.history.Count>Window)next.history.RemoveAt(0);
            int total=next.history.Sum(h=>h.Sum());
            if(next.history.Count>=MinReviews && total>=MinSamples)
            {
                // Cover 90% of observed releases followed by a valid pulse in the
                // same burst. Limit changes so one recording cannot reset the cutoff.
                int remaining=(int)Math.Ceiling(total*0.90), target=0;
                while(target<BurstMs && (remaining-=next.history.Sum(h=>h[target]))>0)target++;
                target=Math.Max(20,Math.Min(65,target));
                next.threshold+=Math.Max(-Step,Math.Min(Step,target-threshold));
            }
            try
            {
                string tmp=FileName+".tmp";
                using(var stream=File.Create(tmp))
                    new DataContractJsonSerializer(typeof(TapProfile)).WriteObject(stream,next);
                if(File.Exists(FileName))File.Replace(tmp,FileName,null);
                else File.Move(tmp,FileName);
                data.learned=true;
                return true;
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
            catch(SerializationException) { }
            return false;
        }
    }
}
