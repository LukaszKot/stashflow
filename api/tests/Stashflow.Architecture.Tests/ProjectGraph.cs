using System.Xml.Linq;

namespace Stashflow.Architecture.Tests;

public sealed record ProjectReference(string From, string To);

// The direct ProjectReference edges between the projects under api/src.
// Read from the csproj files rather than the compiled assemblies: the compiler
// drops a reference whose types are never used, so it wouldn't show up there.
public sealed record ProjectGraph(IReadOnlyList<string> Projects, IReadOnlyList<ProjectReference> References)
{
    public static ProjectGraph Load()
    {
        var files = Directory.GetFiles(Path.Combine(ApiDirectory(), "src"), "*.csproj", SearchOption.AllDirectories);

        var references = files
            .SelectMany(file => XDocument.Load(file)
                .Descendants("ProjectReference")
                .Select(reference => new ProjectReference(
                    NameOf(file),
                    NameOf((string)reference.Attribute("Include")!))))
            .ToArray();

        return new ProjectGraph(files.Select(NameOf).ToArray(), references);
    }

    private static string NameOf(string csprojPath) => Path.GetFileNameWithoutExtension(csprojPath);

    private static string ApiDirectory()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "Stashflow.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("Stashflow.slnx wasn't found above the test output directory.");
    }
}
