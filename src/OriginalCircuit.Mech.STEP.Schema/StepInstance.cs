using OriginalCircuit.Mech.STEP.Core;

namespace OriginalCircuit.Mech.STEP.Schema;

/// <summary>
/// Base class for every typed entity instance. It wraps the underlying lossless
/// <see cref="StepEntity"/> and provides the conversion helpers the generated entity classes
/// use to read their attributes by Part 21 parameter index. Reference attributes are resolved
/// lazily through the owning <see cref="StepModel"/>.
/// </summary>
public abstract class StepInstance
{
    /// <summary>Creates a typed instance over a backing entity within a model.</summary>
    protected StepInstance(StepEntity entity, StepModel model)
    {
        Entity = entity ?? throw new ArgumentNullException(nameof(entity));
        Model = model ?? throw new ArgumentNullException(nameof(model));
    }

    /// <summary>The backing lossless entity (the authority for serialization).</summary>
    public StepEntity Entity { get; }

    /// <summary>The model this instance belongs to (used to resolve references).</summary>
    public StepModel Model { get; }

    /// <summary>The instance id (<c>#id</c>).</summary>
    public long Id => Entity.Id;

    /// <summary>The Part 21 type keyword (e.g. <c>CARTESIAN_POINT</c>).</summary>
    public string Keyword => Entity.Keyword;

    /// <summary>The raw parameter at <paramref name="index"/>, or null if out of range.</summary>
    protected StepValue? Param(int index) =>
        index >= 0 && index < Entity.Parameters.Count ? Entity.Parameters[index] : null;

    // ---- scalar getters ----------------------------------------------------

    /// <summary>Reads a string attribute; null if unset.</summary>
    protected string? GetString(int index) => Param(index) is StepString s ? s.Value : null;

    /// <summary>Reads an integer attribute; null if unset or not numeric.</summary>
    protected int? GetInt(int index) => Param(index) switch
    {
        StepInteger v => (int)v.Value,
        StepReal r => (int)r.Value,
        _ => null,
    };

    /// <summary>Reads a long integer attribute; null if unset or not numeric.</summary>
    protected long? GetLong(int index) => Param(index) switch
    {
        StepInteger v => v.Value,
        StepReal r => (long)r.Value,
        _ => null,
    };

    /// <summary>Reads a real attribute; null if unset or not numeric.</summary>
    protected double? GetDouble(int index) => Param(index) switch
    {
        StepReal r => r.Value,
        StepInteger v => v.Value,
        _ => null,
    };

    /// <summary>Reads a BOOLEAN attribute (<c>.T.</c>/<c>.F.</c>); null if unset.</summary>
    protected bool? GetBool(int index) => Param(index) is StepEnumeration e
        ? e.Name switch { "T" => true, "F" => false, _ => null }
        : null;

    /// <summary>Reads a LOGICAL attribute (<c>.T.</c>/<c>.F.</c>/<c>.U.</c>).</summary>
    protected StepLogical GetLogical(int index) => Param(index) is StepEnumeration e
        ? e.Name switch { "T" => StepLogical.True, "F" => StepLogical.False, _ => StepLogical.Unknown }
        : StepLogical.Unknown;

    /// <summary>Reads the raw enumeration symbol (without dots); null if unset.</summary>
    protected string? GetEnumName(int index) => Param(index) is StepEnumeration e ? e.Name : null;

    /// <summary>Reads an enumeration attribute as a generated C# enum; null if unset/unmatched.</summary>
    protected TEnum? GetEnum<TEnum>(int index)
        where TEnum : struct, Enum =>
        Param(index) is StepEnumeration e && EnumLookup<TEnum>.ByStepName.TryGetValue(Normalize(e.Name), out TEnum v)
            ? v
            : null;

    /// <summary>The raw value of a SELECT (or otherwise unmodelled) attribute.</summary>
    protected StepValue? GetSelect(int index) => Param(index);

    /// <summary>Resolves an entity-reference attribute to its typed instance; null if unset/missing/mismatched.</summary>
    protected T? GetRef<T>(int index)
        where T : StepInstance =>
        Param(index) is StepReference r ? Model.Resolve(r.Id) as T : null;

    // ---- aggregate getters -------------------------------------------------

    /// <summary>Reads a LIST/SET OF REAL.</summary>
    protected IReadOnlyList<double> GetDoubleList(int index) =>
        MapList(index, v => v switch { StepReal r => r.Value, StepInteger i => (double?)i.Value, _ => null });

    /// <summary>Reads a LIST/SET OF INTEGER.</summary>
    protected IReadOnlyList<int> GetIntList(int index) =>
        MapList(index, v => v switch { StepInteger i => (int?)(int)i.Value, StepReal r => (int)r.Value, _ => null });

    /// <summary>Reads a LIST/SET OF STRING.</summary>
    protected IReadOnlyList<string> GetStringList(int index) =>
        MapList(index, v => v is StepString s ? s.Value : null);

    /// <summary>Reads a LIST/SET OF entity references, resolved to typed instances.</summary>
    protected IReadOnlyList<T> GetRefList<T>(int index)
        where T : StepInstance =>
        MapList(index, v => v is StepReference r ? Model.Resolve(r.Id) as T : null);

    /// <summary>Reads the raw items of an aggregate attribute (e.g. a list of SELECTs).</summary>
    protected IReadOnlyList<StepValue> GetSelectList(int index) =>
        Param(index) is StepList list ? list.Items : Array.Empty<StepValue>();

    /// <summary>Reads a LIST OF LIST OF REAL (e.g. a B-spline surface control-point grid).</summary>
    protected IReadOnlyList<IReadOnlyList<double>> GetDoubleListList(int index)
    {
        if (Param(index) is not StepList outer)
        {
            return Array.Empty<IReadOnlyList<double>>();
        }

        var rows = new List<IReadOnlyList<double>>(outer.Items.Count);
        foreach (StepValue row in outer.Items)
        {
            if (row is StepList inner)
            {
                var values = new List<double>(inner.Items.Count);
                foreach (StepValue cell in inner.Items)
                {
                    if (cell is StepReal r)
                    {
                        values.Add(r.Value);
                    }
                    else if (cell is StepInteger n)
                    {
                        values.Add(n.Value);
                    }
                }

                rows.Add(values);
            }
        }

        return rows;
    }

    /// <summary>Reads a LIST OF LIST OF entity references (e.g. a surface control-point grid).</summary>
    protected IReadOnlyList<IReadOnlyList<T>> GetRefListList<T>(int index)
        where T : StepInstance
    {
        if (Param(index) is not StepList outer)
        {
            return Array.Empty<IReadOnlyList<T>>();
        }

        var rows = new List<IReadOnlyList<T>>(outer.Items.Count);
        foreach (StepValue row in outer.Items)
        {
            if (row is StepList inner)
            {
                var refs = new List<T>(inner.Items.Count);
                foreach (StepValue cell in inner.Items)
                {
                    if (cell is StepReference r && Model.Resolve(r.Id) is T typed)
                    {
                        refs.Add(typed);
                    }
                }

                rows.Add(refs);
            }
        }

        return rows;
    }

    /// <inheritdoc/>
    public override string ToString() => $"#{Id}={Keyword}";

    private IReadOnlyList<TResult> MapList<TResult>(int index, Func<StepValue, TResult?> map)
        where TResult : struct
    {
        if (Param(index) is not StepList list)
        {
            return Array.Empty<TResult>();
        }

        var result = new List<TResult>(list.Items.Count);
        foreach (StepValue item in list.Items)
        {
            if (map(item) is { } mapped)
            {
                result.Add(mapped);
            }
        }

        return result;
    }

    private IReadOnlyList<TResult> MapList<TResult>(int index, Func<StepValue, TResult?> map)
        where TResult : class
    {
        if (Param(index) is not StepList list)
        {
            return Array.Empty<TResult>();
        }

        var result = new List<TResult>(list.Items.Count);
        foreach (StepValue item in list.Items)
        {
            if (map(item) is { } mapped)
            {
                result.Add(mapped);
            }
        }

        return result;
    }

    private static string Normalize(string name) => name.Replace("_", string.Empty).ToUpperInvariant();

    /// <summary>
    /// Maps a Part 21 enumeration symbol to a generated C# enum member, tolerating the
    /// PascalCase-vs-SCREAMING_CASE difference by normalising (drop underscores, upper-case).
    /// </summary>
    private static class EnumLookup<TEnum>
        where TEnum : struct, Enum
    {
        public static readonly Dictionary<string, TEnum> ByStepName = Build();

        private static Dictionary<string, TEnum> Build()
        {
            var map = new Dictionary<string, TEnum>(StringComparer.Ordinal);
            foreach (string name in Enum.GetNames<TEnum>())
            {
                map[Normalize(name)] = Enum.Parse<TEnum>(name);
            }

            return map;
        }
    }
}
