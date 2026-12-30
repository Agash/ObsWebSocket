using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace ObsWebSocket.Codegen.Tasks;

/// <summary>The directory of the generated files.</summary>
[SuppressMessage("Design", "MA0045", Justification = "MSBuild calls a task synchronously.")]
internal static class SourceDirectory
{
    /// <summary>Writes the files, and deletes the generated ones that are no longer among them.</summary>
    /// <param name="directory">The directory.</param>
    /// <param name="sources">The content of the files by their paths.</param>
    public static void Write(string directory, IReadOnlyDictionary<string, string> sources)
    {
        _ = Directory.CreateDirectory(directory);
        foreach (
            string file in Directory.EnumerateFiles(
                directory,
                "*.g.cs",
                SearchOption.AllDirectories
            )
        )
        {
            if (!sources.ContainsKey(Path.GetRelativePath(directory, file)))
            {
                File.Delete(file);
            }
        }

        foreach ((string path, string source) in sources)
        {
            Write(Path.Combine(directory, path), source.ReplaceLineEndings());
        }
    }

    private static void Write(string path, string content)
    {
        // Every framework of a build generates the same files, some while another one compiles them already. One that is
        // right stays as it is.
        if (File.Exists(path) && File.ReadAllText(path).ReplaceLineEndings() == content)
        {
            return;
        }

        _ = Directory.CreateDirectory(Path.GetDirectoryName(path) ?? string.Empty);
        File.WriteAllText(path, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }
}
