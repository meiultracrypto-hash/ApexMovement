// Compile the project's trusted, local WinForms resources with .NET Framework.
using System;
using System.Collections;
using System.Resources;

internal static class CompileResources
{
    static int Main(string[] args)
    {
        try { Compile(args); return 0; }
        catch (Exception ex)
        {
            for (; ex != null; ex = ex.InnerException)
                Console.Error.WriteLine(ex.GetType().Name + " " + ex.Message);
            return 1;
        }
    }

    static void Compile(string[] args)
    {
        if (args.Length == 0 || args.Length % 2 != 0)
            throw new ArgumentException("Expected pairs of input and output paths.");
        for (int i = 0; i < args.Length; i += 2)
        {
            using (var reader = new ResXResourceReader(args[i]))
            using (var writer = new ResourceWriter(args[i + 1]))
            {
                reader.BasePath = System.IO.Path.GetDirectoryName(args[i]);
                foreach (DictionaryEntry item in reader)
                    writer.AddResource((string)item.Key, item.Value);
            }
        }
    }
}
