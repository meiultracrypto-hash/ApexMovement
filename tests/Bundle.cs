using System;
using System.IO;
using System.Linq;
using ThoNohT.NohBoard.Extra;
using ThoNohT.NohBoard.Keyboard;

class Bundle
{
    static void Main(string[] args)
    {
        if(!Directory.Exists("Recordings") || Directory.Exists("keyboards") ||
            !string.Equals(Path.GetFullPath(".").TrimEnd('\\'),AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase))
            throw new Exception("Use the isolated tests/run.ps1 directory");
        var assembly=typeof(KeyboardDefinition).Assembly;
        if(assembly.GetReferencedAssemblies().Any(a=>a.Name!="mscorlib" && a.Name!="Microsoft.CSharp" &&
            a.Name!="System" && !a.Name.StartsWith("System.")))throw new Exception("External dependency");
        var root=Path.GetFullPath(args[0]).TrimEnd('\\')+"\\";
        var files=new[]{"LICENSE","AUTHORS.md","THIRD_PARTY_NOTICES.md",@"docs\PRIVACY.md"}
            .Concat(Directory.GetFiles(root+"LICENSES","*.txt").Select(p=>p.Substring(root.Length)))
            .Concat(Directory.GetFiles(root+"keyboards","*",SearchOption.AllDirectories)
                .Where(p=>new[]{".json",".style",".png"}.Contains(Path.GetExtension(p))).Select(p=>p.Substring(root.Length))).ToArray();
        foreach(string file in files){
            using(var stream=assembly.GetManifestResourceStream(@"Bundle\"+file))
            using(var bytes=new MemoryStream()){
                if(stream==null)throw new Exception("Missing resource: "+file);
                stream.CopyTo(bytes);
                if(!bytes.ToArray().SequenceEqual(File.ReadAllBytes(root+file)))throw new Exception("Mismatch: "+file);
            }
        }
        if(!GlobalSettings.Load() || GlobalSettings.Settings.LoadedKeyboard!="fps")throw new Exception("Default layout");
        var defs=files.Where(p=>p.EndsWith(@"\keyboard.json")).ToArray();
        foreach(var path in defs){
            var parts=path.Split('\\');
            KeyboardDefinition.Load(parts[1],parts[2]);
        }
        if(Directory.Exists("keyboards") || Directory.GetFiles(".","*.dll").Any())throw new Exception("Unexpected unpacked files");
        var layout=KeyboardDefinition.Load("joao7yt","fps");
        layout.Save();
        var pathOnDisk=@"keyboards\joao7yt\fps\keyboard.json";
        if(!File.Exists(pathOnDisk))throw new Exception("Custom layout not saved");
        File.WriteAllText(pathOnDisk,"{}");
        bool overridden=false;
        try { KeyboardDefinition.Load("joao7yt","fps"); } catch(Exception){overridden=true;}
        if(!overridden)throw new Exception("Custom file ignored");
        File.Delete(pathOnDisk);
        KeyboardDefinition.Load("joao7yt","fps");
        Console.WriteLine("PASS single EXE, framework-only references, "+files.Length+" bundled files, "+defs.Length+" layouts, local overrides");
    }
}
