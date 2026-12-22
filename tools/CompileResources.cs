// Compile the project's trusted, local WinForms resources with .NET Framework.
using System;
using System.Collections;
using System.Resources;

internal static class CompileResources
{
    static void Main(string[] args)
    {
        if (args.Length == 0 || args.Length % 2 != 0)
            throw new ArgumentException("Expected pairs of input and output paths.");
        for (int i = 0; i < args.Length; i += 2)
        {
            using (var reader = new ResXResourceReader(args[i]))
            using (var writer = new ResourceWriter(args[i + 1]))
            {
                foreach (DictionaryEntry item in reader)
                    writer.AddResource((string)item.Key, item.Value);
            }
        }
    }
}
