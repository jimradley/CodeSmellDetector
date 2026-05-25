using System.ComponentModel;
using System.IO;
using Microsoft.SemanticKernel;

namespace CodeSmellDetector;

public class CodeAnalysisPlugin
{
    [KernelFunction]
    [Description("Reads and returns the full source code of a C# file at the given path.")]
    public string ReadSourceFile(string filePath)
    {
        if (!File.Exists(filePath))
            return $"Error: file '{filePath}' not found.";

        return File.ReadAllText(filePath);
    }

    [KernelFunction]
    [Description("Returns the path of the most recently modified .cs file in the given folder, searching recursively.")]
    public string GetLastModifiedFile(string folderPath)
    {
        if (!Directory.Exists(folderPath))
            return $"Error: folder '{folderPath}' not found.";

        var files = Directory.GetFiles(folderPath, "*.cs", SearchOption.AllDirectories);
        if (files.Length == 0)
            return "No .cs files found in folder.";

        return files.MaxBy(File.GetLastWriteTime) ?? files[0];
    }

    [KernelFunction]
    [Description("Lists all .cs file paths in the given folder, one per line, searching recursively.")]
    public string ListCSharpFiles(string folderPath)
    {
        if (!Directory.Exists(folderPath))
            return $"Error: folder '{folderPath}' not found.";

        var files = Directory.GetFiles(folderPath, "*.cs", SearchOption.AllDirectories);
        return files.Length == 0 ? "No .cs files found." : string.Join("\n", files);
    }

    [KernelFunction]
    [Description("Returns metadata for a C# file: line count and last modified timestamp.")]
    public string GetFileInfo(string filePath)
    {
        if (!File.Exists(filePath))
            return $"Error: file '{filePath}' not found.";

        var lines = File.ReadAllLines(filePath).Length;
        var modified = File.GetLastWriteTime(filePath);
        return $"Lines: {lines} | Last modified: {modified:yyyy-MM-dd HH:mm:ss}";
    }
}
