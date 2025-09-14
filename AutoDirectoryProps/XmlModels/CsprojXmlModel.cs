using System.Xml.Serialization;

namespace AutoDirectoryProps.XmlModels;

[XmlRoot(ElementName="PropertyGroup")]
public class PropertyGroup { 

    [XmlElement(ElementName="OutputType")] 
    public string? OutputType { get; set; } 

    [XmlElement(ElementName="TargetFramework")] 
    public string? TargetFramework { get; set; } 

    [XmlElement(ElementName="ImplicitUsings")] 
    public string? ImplicitUsings { get; set; } 

    [XmlElement(ElementName="Nullable")] 
    public string? Nullable { get; set; } 

    [XmlElement(ElementName="PackAsTool")] 
    public List<bool>? PackAsTool { get; set; } 

    [XmlElement(ElementName="ToolCommandName")] 
    public string? ToolCommandName { get; set; } 

    [XmlElement(ElementName="GeneratePackageOnBuild")] 
    public bool? GeneratePackageOnBuild { get; set; } 

    [XmlElement(ElementName="Authors")] 
    public string? Authors { get; set; } 

    [XmlElement(ElementName="Company")] 
    public string? Company { get; set; } 

    [XmlElement(ElementName="Product")] 
    public string? Product { get; set; } 

    [XmlElement(ElementName="Description")] 
    public string? Description { get; set; } 

    [XmlElement(ElementName="PackageTags")] 
    public string? PackageTags { get; set; } 
}

[XmlRoot(ElementName="PackageReference")]
public class PackageReference { 

    [XmlAttribute(AttributeName="Include")] 
    public string? Include { get; set; } 

    [XmlAttribute(AttributeName="Version")] 
    public string? Version { get; set; } 
}

[XmlRoot(ElementName="ItemGroup")]
public class ItemGroup { 

    [XmlElement(ElementName="PackageReference")] 
    public List<PackageReference>? PackageReference { get; set; } 
}

[XmlRoot(ElementName="Project")]
public class CsProject { 

    [XmlElement(ElementName="PropertyGroup")] 
    public PropertyGroup? PropertyGroup { get; set; } 

    [XmlElement(ElementName="ItemGroup")] 
    public ItemGroup? ItemGroup { get; set; } 

    [XmlAttribute(AttributeName="Sdk")] 
    public string? Sdk { get; set; } 

    [XmlText] 
    public string? Text { get; set; }

    public static CsProject FromXml(string xmlCsproj)
    {
        XmlSerializer serializer = new(typeof(CsProject));
        using StringReader reader = new(xmlCsproj);
        return (CsProject)serializer.Deserialize(reader);
    }
}

