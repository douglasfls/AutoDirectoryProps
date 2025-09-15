using System.Xml;

using AutoDirectoryProps.XmlModels;

namespace AutoDirectoryProps.Providers;

public interface ICsprojManagerProvider
{
    ErrorOr<Reference[]> GetReferences(string path);
    bool HasConflict(Reference[] references);
    void CleanBackup(string solutionPath);
    void CleanVersions(string csprojPath);
    CommonPropertyGroup[] GetCommonAttributes(string path);
    void RemoveCommonAttributesFromProjects(string[] csprojFilePaths, CommonPropertyGroup[] commonAttributes);
}

public sealed class CsprojManagerProvider : ICsprojManagerProvider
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
        var hasChange = false;
        _fileProvider.Copy(csprojPath, $"{csprojPath}.backup", true);
        var document = new XmlDocument();
        document.Load(csprojPath);
        var packageReferences = document.SelectNodes("Project/ItemGroup/PackageReference");
        foreach (XmlElement packageReference in packageReferences)
        {
            if (packageReference.HasAttribute("Version"))
            {
                packageReference.RemoveAttribute("Version");
                hasChange = true;
            }
        }
        if (hasChange)
            document.Save(csprojPath);
    }

    public CommonPropertyGroup[] GetCommonAttributes(string path)
    {
        var csProj = CsProject.FromXml(File.ReadAllText(path));
        if (csProj is not { PropertyGroup: { } propertyGroups })
            return [];

        var result = new List<CommonPropertyGroup>();
        foreach(var properties in typeof(PropertyGroup).GetProperties())
        {
            result.Add(new CommonPropertyGroup(properties.Name, properties.GetValue(csProj.PropertyGroup, null)?.ToString()));
        }
        return result.Where(p=> !string.IsNullOrEmpty(p.Value)).ToArray();
    }

    public void RemoveCommonAttributesFromProjects(string[] csprojFilePaths, CommonPropertyGroup[] commonAttributes)
    {
        foreach (var csprojFilePath in csprojFilePaths)
        {
            var hasChange = false;
            var document = new XmlDocument();
            document.Load(csprojFilePath);
            var propertyGroups = document.SelectNodes("Project/PropertyGroup");
            if (propertyGroups is null) continue;
            
            foreach (XmlElement propertyGroup in propertyGroups)
            {
                foreach (var commonAttribute in commonAttributes)
                {
                    var propertyNode = propertyGroup.SelectSingleNode(commonAttribute.PropertyName);
                    if (propertyNode is not null && propertyNode.InnerText == commonAttribute.Value)
                    {
                        propertyGroup.RemoveChild(propertyNode);
                        hasChange = true;
                    }
                }
            }
            if (hasChange)
                document.Save(csprojFilePath);
        }
    }
}
public record CommonPropertyGroup(string PropertyName, string? Value);
public record Reference(string Name, string Version);