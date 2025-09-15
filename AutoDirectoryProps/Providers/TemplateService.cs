using System.Reflection;
using System.Xml;

namespace AutoDirectoryProps.Providers;

public interface ITemplateService
{
    ErrorOr<bool> CreateFiles(string solutionDirectory, string fileName, bool force);
    void AddOrUpdateReferences(string solutionPath, string file, Reference[] allReferences);
    void AddOrUpdateBuildPropertyGroup(string solutionDirectory, string directoryBuildFileName, CommonPropertyGroup[] commonAttributes);
}

public sealed class TemplateService : ITemplateService
{
    private readonly IFileProvider _fileProvider;

    public TemplateService(IFileProvider fileProvider)
    {
        _fileProvider = fileProvider;
    }

    public ErrorOr<bool> CreateFiles(string solutionDirectory, string fileName, bool force)
    {
        if (_fileProvider.Exists(Path.Combine(solutionDirectory, fileName)) && !force)
        {
            return Error.Conflict("FileConflict", $"File {fileName} already exists. Use -f to force overwrite.");
        }

        // Read embbed files
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = $"AutoDirectoryProps.Templates.{fileName}";
        using var stream = assembly.GetManifestResourceStream(resourceName);
        using var reader = new StreamReader(stream!);
        var content = reader.ReadToEnd();
        _fileProvider.WriteAllText(Path.Combine(solutionDirectory, fileName), content);
        AnsiConsole.MarkupLine($"[green]Created[/] {fileName}");
        return true;
    }

    public void AddOrUpdateReferences(string solutionPath, string file, Reference[] allReferences)
    {
        var fullPath = Path.Combine(solutionPath, file);
        var document = new XmlDocument();
        document.Load(fullPath);
        var node = document.SelectSingleNode("/Project/ItemGroup");
        foreach (var reference in allReferences)
        {
            XmlNode packageNode = document.CreateElement("PackageVersion");
            var includeAttr = document.CreateAttribute("Include");
            includeAttr.Value = reference.Name;
            packageNode.Attributes.Append(includeAttr);
            var versionAttr = document.CreateAttribute("Version");
            versionAttr.Value = reference.Version;
            packageNode.Attributes.Append(versionAttr);
            node.AppendChild(packageNode);
        }

        document.Save(fullPath);
    }

    public void AddOrUpdateBuildPropertyGroup(string solutionDirectory, string directoryBuildFileName, CommonPropertyGroup[] commonPropertyGroups)
    {
        if (!commonPropertyGroups.Any()) return;
        
        var fullPath = Path.Combine(solutionDirectory, directoryBuildFileName);
        var document = new XmlDocument();
        document.Load(fullPath);
        var node = document.SelectSingleNode("/Project/PropertyGroup");

        foreach (var property in commonPropertyGroups)
        {
            XmlNode propertyNode = document.CreateElement(property.PropertyName);
            propertyNode.InnerText = property.Value;
            node.AppendChild(propertyNode);
        }
        
        document.Save(fullPath);
    }
}