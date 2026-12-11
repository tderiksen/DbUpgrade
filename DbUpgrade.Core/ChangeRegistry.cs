using DbUpgrade.Core.Changes;
using System.Reflection;
using System.Xml.Linq;

namespace DbUpgrade.Core;

public class ChangeRegistry
{
    private readonly Dictionary<string, Func<XElement, List<IDatabaseChange>>> _factories = new(); 

    public void Register(string elementName, Func<XElement, List<IDatabaseChange>> factory) 
        => _factories[elementName] = factory;

    public static ChangeRegistry FromAssembly(Assembly assembly)
    {
        var registry = new ChangeRegistry();
        foreach (var type in assembly.GetTypes()
                     .Where(t => t is { IsClass: true, IsAbstract: false }
                              && t.IsAssignableTo(typeof(IDatabaseChangeXmlRegister))))
        {
            type.GetMethod(nameof(IDatabaseChangeXmlRegister.Register),
                           BindingFlags.Public | BindingFlags.Static)!
                .Invoke(null, [registry]);
        }
        return registry;
    }
    public List<IDatabaseChange> Create(XElement element)
    => _factories.TryGetValue(element.Name.LocalName, out var factory)
        ? factory(element)
        : throw new ChangeDefinitionException($"Unknown change type '{element.Name.LocalName}'");

}