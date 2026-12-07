using System.Diagnostics.CodeAnalysis;
using TopModel.Core.FileModel;

namespace TopModel.Core.Model;

public class ClassValue
{
    public const string Null = "null";
    public const string Undefined = "undefined";

    private readonly Dictionary<IProperty, string> _values = [];

    public required string Name { get; init; }

    public required Class Class { get; init; }

    public required Declaration Reference { get; init; }

    public string ResourceKey => $"{Class.Namespace.ModuleCamel}.{Class.NameCamel}.values.{Name}";

    public IEnumerable<(IProperty Property, string Value)> Values =>
        _values.Select(kv => (kv.Key is InheritedProperty ip ? ip.Property : kv.Key, kv.Value));

    [Obsolete("Utiliser []/HasValue/TryGetValue/Values à la place")]
    public IDictionary<IProperty, string> Value => _values;

    public string this[IProperty property] => _values[property is InheritedProperty ip ? ip.Property : property];

    public string GetLabel(Class classe)
    {
        return classe.DefaultProperty != null ? this[classe.DefaultProperty] : Name;
    }

    public bool HasValue(IProperty property)
    {
        return _values.ContainsKey(property is InheritedProperty ip ? ip.Property : property);
    }

    public bool TryGetValue(IProperty property, [MaybeNullWhen(false)] out string value)
    {
        return _values.TryGetValue(property is InheritedProperty ip ? ip.Property : property, out value);
    }

    internal void AddValue(IProperty property, string value)
    {
        _values.Add(property is InheritedProperty ip ? ip.Property : property, value);
    }
}
