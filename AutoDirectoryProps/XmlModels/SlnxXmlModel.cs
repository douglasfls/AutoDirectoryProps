using System.Xml.Serialization;

namespace AutoDirectoryProps.XmlModels;

[XmlRoot(ElementName="Project")]
public class Project { 

    [XmlAttribute(AttributeName="Path")] 
    public string? Path { get; set; } 
}

[XmlRoot(ElementName="Folder")]
public class Folder { 

    [XmlElement(ElementName="Project")] 
    public List<Project>? Project { get; set; } 

    [XmlAttribute(AttributeName="Name")] 
    public string? Name { get; set; } 
}

public class Solution { 

    [XmlElement(ElementName="Folder")] 
    public List<Folder>? Folder { get; set; }

    public static Solution Load(string solutionXml)
    {
        XmlSerializer serializer = new(typeof(Solution));
        using StringReader reader = new(solutionXml);
        return (Solution)serializer.Deserialize(reader);
    }
}

