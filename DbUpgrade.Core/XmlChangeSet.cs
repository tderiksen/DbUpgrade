using System.Xml;
using System.Xml.Linq;

namespace DbUpgrade.Core;

public class XmlChangeSet : ChangeSet
{
    private readonly string _path;
    private readonly XElement _root;
    private readonly ChangeRegistry _registry;

    public XmlChangeSet(string path, ChangeRegistry registry)
    {
        _path = path;
        _registry = registry;
        _root = XDocument.Load(path, LoadOptions.SetLineInfo).Root!; //Læser xml filen fra path og sætter root elementet til _root (som er <changeset versio="...".) LoadOptions.SetLineInfo gør at vi kan få linje nummer på xml elementer.
        Version = (string?)_root.Attribute("version")
            ?? throw new ChangeDefinitionException($"{path}: root element has no version");
    }

    public override string Version { get; }

    protected override void Define()
    {
        var errors = new List<string>();
        foreach (var element in _root.Elements())
        {
            try
            {
                AddChanges(_registry.Create(element)); //Danner en liste af changes ved at kalde Create metoden på _registry, som tager et XElement element som parameter. AddChanges tilføjer disse changes til _changes listen i ChangeSet klassen.
            }
            catch (ChangeDefinitionException e)
            {
                errors.Add($"line {((IXmlLineInfo)element).LineNumber}: {e.Message}");
            }
        }
        if (errors.Count > 0)
            throw new ChangeDefinitionException($"{_path} is invalid:\n" + string.Join("\n", errors));
    }
}