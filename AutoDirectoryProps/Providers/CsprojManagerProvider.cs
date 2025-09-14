using System.Xml;

using AutoDirectoryProps.XmlModels;

namespace AutoDirectoryProps.Providers;

public interface ICsprojManagerProvider
{
    ErrorOr<Reference[]> GetReferences(string path);
    bool HasConflict(Reference[] references);
    void CleanBackup(string solutionPath);
    void CleanVersions(string csprojPath);
}

public class CsprojManagerProvider : ICsprojManagerProvider
{
    private readonly IDirectoryProvider _directoryProvider;
    private readonly IFileProvider _fileProvider;

    public CsprojManagerProvider(
        IDirectoryProvider directoryProvider,
        IFileProvider fileProvider)
    {
        _directoryProvider = directoryProvider;
        _fileProvider = fileProvider;
    }
    
    public ErrorOr<Reference[]> GetReferences(string path)
    {
        try
        {
            var csProj = CsProject.FromXml(File.ReadAllText(path));
            return csProj is not { ItemGroup: null }
                ? csProj
                    .ItemGroup
                    .PackageReference
                    .Select(p=> new Reference(p.Include, p.Version))
                    .ToArray()
                : [];
        }
        catch (InvalidOperationException)
        {
            return Error.Unexpected("InvalidCsproj", $"The csproj \"{path}\" content is not valid.");
        }
    }
    
    public bool HasConflict(Reference[] references)
        => references
            .GroupBy(p=> p.Name)
            .Any(g=> g.Count() > 1);
    
    public bool ValidateVersions(IEnumerable<Reference> references)
    {
        var referenceGroup = references
            .DistinctBy(p => p.Name)
            .GroupBy(p => p.Name);
        
        if (referenceGroup.Any(p => p.Count() > 1))
        {
            AnsiConsole.WriteLine("Conflicting package versions found:");
            foreach (var group in referenceGroup.Where(p => p.Count() > 1))
            {
                AnsiConsole.WriteLine($"Package: {group.Key}");
                foreach (var reference in group)
                {
                    AnsiConsole.WriteLine($" - Version: {reference.Version}");
                }
            }
            var confirmation = AnsiConsole.Prompt(
                new TextPrompt<bool>("Do you want to migrate all to latest?")
                    .AddChoice(true)
                    .AddChoice(false)
                    .DefaultValue(true)
                    .WithConverter(choice => choice ? "Y" : "n"));

            AnsiConsole.WriteLine(confirmation);
            
            return confirmation;
        }
        else
        {
            AnsiConsole.WriteLine("No conflicting package versions found.");
            return true;
        }
    }
    
    public void CleanBackup(string solutionPath)
    {
        var solutionDirectory = Path.GetDirectoryName(solutionPath)!;
        AnsiConsole.MarkupLine("Deleting backups...");
        var backupFiles = _directoryProvider.GetFiles(solutionDirectory, "*.csproj.backup", true);
        foreach (var backupFile in backupFiles.Where(p=> _fileProvider.Exists(p)))
        {
            _fileProvider.Delete(backupFile);
            AnsiConsole.MarkupLine($"[green]Deleted backup file[/] {Path.GetFileName(backupFile)}");
        }
    }

    public void CleanVersions(string csprojPath)
    {
        _fileProvider.Copy(csprojPath, $"{csprojPath}.backup", true);
        var document = new XmlDocument();
        document.Load(csprojPath);
        var packageReferences = document.SelectNodes("Project/ItemGroup/PackageReference");
        foreach (XmlElement packageReference in packageReferences)
        {
            if (packageReference.HasAttribute("Version"))
            {
                packageReference.RemoveAttribute("Version");
            }
        }
        document.Save(csprojPath);
    }
}

public record Reference(string Name, string Version);