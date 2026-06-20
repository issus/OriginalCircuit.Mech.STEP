namespace OriginalCircuit.Mech.STEP.SchemaGen.Express;

/// <summary>A parsed EXPRESS schema: its declared entities and named types.</summary>
internal sealed class ExpressSchema
{
    public string Name { get; set; } = string.Empty;

    public List<ExpressEntity> Entities { get; } = [];

    public List<ExpressNamedType> Types { get; } = [];

    public Dictionary<string, ExpressEntity> EntitiesByName { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, ExpressNamedType> TypesByName { get; } = new(StringComparer.Ordinal);

    public void AddEntity(ExpressEntity entity)
    {
        Entities.Add(entity);
        EntitiesByName[entity.Name] = entity;
    }

    public void AddType(ExpressNamedType type)
    {
        Types.Add(type);
        TypesByName[type.Name] = type;
    }

    /// <summary>
    /// The explicit attributes of <paramref name="entity"/> in Part 21 parameter order:
    /// inherited attributes first (supertypes depth-first, in declaration order), then the
    /// entity's own. This is the mapping between a simple instance's positional parameters
    /// and the typed attributes.
    /// </summary>
    public IReadOnlyList<ExpressAttribute> FlattenAttributes(ExpressEntity entity)
    {
        var result = new List<ExpressAttribute>();
        var visited = new HashSet<string>(StringComparer.Ordinal);
        Collect(entity, result, visited);
        return result;
    }

    private void Collect(ExpressEntity entity, List<ExpressAttribute> result, HashSet<string> visited)
    {
        if (!visited.Add(entity.Name))
        {
            return;
        }

        foreach (string super in entity.Supertypes)
        {
            if (EntitiesByName.TryGetValue(super, out ExpressEntity? parent))
            {
                Collect(parent, result, visited);
            }
        }

        result.AddRange(entity.Attributes);
    }
}

/// <summary>An EXPRESS ENTITY declaration.</summary>
internal sealed class ExpressEntity
{
    public ExpressEntity(string name) => Name = name;

    /// <summary>The entity name, lower-cased (EXPRESS identifiers are case-insensitive).</summary>
    public string Name { get; }

    public bool IsAbstract { get; set; }

    /// <summary>Direct supertype names from <c>SUBTYPE OF (...)</c>, lower-cased.</summary>
    public List<string> Supertypes { get; } = [];

    /// <summary>The entity's own explicit attributes, in declaration order (no DERIVE/INVERSE).</summary>
    public List<ExpressAttribute> Attributes { get; } = [];
}

/// <summary>An explicit attribute of an entity.</summary>
internal sealed class ExpressAttribute
{
    public ExpressAttribute(string name, bool optional, ExpressTypeRef type)
    {
        Name = name;
        Optional = optional;
        Type = type;
    }

    public string Name { get; }

    public bool Optional { get; }

    public ExpressTypeRef Type { get; }
}

// ---- declared named types (TYPE ... END_TYPE) ----------------------------------

/// <summary>Base for a declared <c>TYPE</c>.</summary>
internal abstract class ExpressNamedType
{
    protected ExpressNamedType(string name) => Name = name;

    /// <summary>The type name, lower-cased.</summary>
    public string Name { get; }
}

/// <summary><c>TYPE x = ENUMERATION OF (a, b, c);</c></summary>
internal sealed class ExpressEnumType(string name, List<string> items) : ExpressNamedType(name)
{
    public List<string> Items { get; } = items;
}

/// <summary><c>TYPE x = SELECT (a, b, c);</c></summary>
internal sealed class ExpressSelectType(string name, List<string> items) : ExpressNamedType(name)
{
    public List<string> Items { get; } = items;
}

/// <summary><c>TYPE x = &lt;underlying&gt;;</c> (a defined/alias type).</summary>
internal sealed class ExpressDefinedType(string name, ExpressTypeRef underlying) : ExpressNamedType(name)
{
    public ExpressTypeRef Underlying { get; } = underlying;
}

// ---- type references (attribute and underlying types) --------------------------

/// <summary>Base for a reference to a type used by an attribute or a defined type.</summary>
internal abstract class ExpressTypeRef
{
}

internal enum ExpressSimpleKind
{
    Integer,
    Real,
    Number,
    String,
    Boolean,
    Logical,
    Binary,
}

/// <summary>A built-in simple type (INTEGER, REAL, STRING, …).</summary>
internal sealed class ExpressSimpleType(ExpressSimpleKind kind) : ExpressTypeRef
{
    public ExpressSimpleKind Kind { get; } = kind;
}

/// <summary>A reference to a named entity or defined type.</summary>
internal sealed class ExpressNamedRef(string name) : ExpressTypeRef
{
    /// <summary>The referenced name, lower-cased.</summary>
    public string Name { get; } = name;
}

internal enum ExpressAggregateKind
{
    List,
    Set,
    Bag,
    Array,
}

/// <summary>A bound in an aggregate declaration; <see cref="Unbounded"/> means <c>?</c>.</summary>
internal readonly struct ExpressBound(bool unbounded, int value)
{
    public bool Unbounded { get; } = unbounded;

    public int Value { get; } = value;

    public static ExpressBound Unknown => new(true, 0);
}

/// <summary>An aggregate type: LIST/SET/BAG/ARRAY [bounds] OF element.</summary>
internal sealed class ExpressAggregateType(
    ExpressAggregateKind kind,
    ExpressBound lower,
    ExpressBound upper,
    bool unique,
    bool optionalElements,
    ExpressTypeRef element) : ExpressTypeRef
{
    public ExpressAggregateKind Kind { get; } = kind;

    public ExpressBound Lower { get; } = lower;

    public ExpressBound Upper { get; } = upper;

    public bool Unique { get; } = unique;

    public bool OptionalElements { get; } = optionalElements;

    public ExpressTypeRef Element { get; } = element;
}
