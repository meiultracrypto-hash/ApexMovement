// ApexMovement, 2026-12-27: full-session reviews, personal profiles and optional statistics.
// ApexMovement, 2026-12-26: support single-file startup, embedded assets and user data paths.
namespace ThoNohT.NohBoard
{
    using System;
    using System.IO;
    using System.Runtime.Serialization;
    using System.Runtime.Serialization.Json;

    // Keep these preferences available to the standalone trainer and review links,
    // which run without loading the overlay or its dependencies.
    [DataContract]
    internal sealed class Ui
    {
        [DataMember] internal bool AutoRecord;
        [DataMember] internal bool TrackFireKeys;
        [DataMember] internal bool FireShare;
        [DataMember] internal bool TapStats;
        [DataMember] internal bool GlideStats;
        [DataMember] internal string RecordingFolder;
        [DataMember] internal string Language = "en";
        private static readonly string FileName = Path.Combine(Constants.DataPath,"ApexMovement.preferences.json");
        internal static Ui Current { get; private set; } = Load();
        internal static bool Chinese => Current.Language=="zh-CN";
        internal static string T(string en,string zh) => Chinese ? zh : en;

        private static Ui Load()
        {
            try
            {
                using(var stream=File.OpenRead(FileName))
                    return (Ui)new DataContractJsonSerializer(typeof(Ui)).ReadObject(stream) ?? new Ui();
            }
            catch(IOException) { }
            catch(UnauthorizedAccessException) { }
            catch(SerializationException) { }
            return new Ui();
        }

        internal static void Save(bool autoRecord,bool chinese,bool trackFireKeys,bool? fire=null,bool? tap=null,bool? glide=null,string folder=null)
        {
            var next=new Ui{FireShare=fire??Current.FireShare,TapStats=tap??Current.TapStats,
                GlideStats=glide??Current.GlideStats,RecordingFolder=folder??Current.RecordingFolder,AutoRecord=autoRecord,TrackFireKeys=trackFireKeys,Language=chinese?"zh-CN":"en"};
            var tmp=FileName+".tmp";
            using(var stream=File.Create(tmp))
                new DataContractJsonSerializer(typeof(Ui)).WriteObject(stream,next);
            if(File.Exists(FileName))File.Replace(tmp,FileName,null);
            else File.Move(tmp,FileName);
            Current=next;
        }
    }
}
