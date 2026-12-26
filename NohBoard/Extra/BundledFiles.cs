// ApexMovement, 2026-12-26. Editable files overlay immutable executable resources.
namespace ThoNohT.NohBoard.Extra
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;

    internal static class BundledFiles
    {
        private const string Prefix=@"Bundle\";
        private static readonly System.Reflection.Assembly Assembly=typeof(BundledFiles).Assembly;
        private static readonly Dictionary<string,string> Resources=Assembly.GetManifestResourceNames()
            .Where(s=>s.StartsWith(Prefix,StringComparison.Ordinal))
            .ToDictionary(s=>Path.Combine(Constants.DataPath,s.Substring(Prefix.Length)),s=>s,StringComparer.OrdinalIgnoreCase);

        internal static bool Exists(string path) => File.Exists(path) || Resources.ContainsKey(path);

        internal static Stream Open(string path)
        {
            string name;
            if(!File.Exists(path) && Resources.TryGetValue(path,out name))
                return Assembly.GetManifestResourceStream(name);
            return File.OpenRead(path);
        }

        internal static string Notice(string name)
        {
            using(var reader=new StreamReader(Assembly.GetManifestResourceStream(Prefix+name)))
                return reader.ReadToEnd();
        }

        internal static IEnumerable<string> Lines(string path)
        {
            using(var reader=new StreamReader(Open(path)))
            {
                string line;
                while((line=reader.ReadLine())!=null)yield return line;
            }
        }

        // Merge on-disk user layouts and built-ins using Windows filename semantics.
        private static IEnumerable<string> Children(DirectoryInfo directory,bool folders)
        {
            string prefix=directory.FullName.TrimEnd('\\')+"\\";
            if(directory.Exists)
                foreach(string path in folders?Directory.EnumerateDirectories(prefix):Directory.EnumerateFiles(prefix))
                    yield return path;
            foreach(string path in Resources.Keys)
            {
                if(!path.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))continue;
                int next=path.IndexOf('\\',prefix.Length);
                if(folders && next>=0)yield return path.Substring(0,next);
                if(!folders && next<0)yield return path;
            }
        }

        internal static IEnumerable<FileInfo> Files(DirectoryInfo directory) =>
            Children(directory,false).Distinct(StringComparer.OrdinalIgnoreCase).Select(p=>new FileInfo(p));
        internal static IEnumerable<DirectoryInfo> Folders(DirectoryInfo directory) =>
            Children(directory,true).Distinct(StringComparer.OrdinalIgnoreCase).Select(p=>new DirectoryInfo(p));
    }
}
