using System.Globalization;
using OriginalCircuit.Mech.STEP.SchemaGen.Express;

namespace OriginalCircuit.Mech.STEP.SchemaGen.Emit;

/// <summary>The C# property type and the getter expression body for a mapped attribute.</summary>
internal readonly record struct CsMapping(string PropertyType, string Getter);

/// <summary>
/// Maps an EXPRESS attribute type to a C# property type and the matching
/// <see cref="StepInstance"/> getter call. Defined types are followed transitively to their
/// effective underlying type; selects, binaries and unmodelled shapes fall back to the raw
/// <c>StepValue</c> so nothing is unrepresentable.
/// </summary>
internal sealed class CsTypeMapper(ExpressSchema schema)
{
    private enum Eff
    {
        Entity,
        Enum,
        Select,
        Int,
        Real,
        String,
        Bool,
        Logical,
        Binary,
        Aggregate,
        Unknown,
    }

    public CsMapping Map(ExpressAttribute attribute, int index)
    {
        (Eff kind, string? name, ExpressAggregateType? agg) = Resolve(attribute.Type);
        bool optional = attribute.Optional;
        string i = index.ToString(CultureInfo.InvariantCulture);

        return kind switch
        {
            Eff.Entity => new CsMapping($"{CsNaming.ClassName(name!)}?", $"GetRef<{CsNaming.ClassName(name!)}>({i})"),
            Eff.Enum => new CsMapping($"{CsNaming.EnumTypeName(name!)}?", $"GetEnum<{CsNaming.EnumTypeName(name!)}>({i})"),
            Eff.Select => new CsMapping("StepValue?", $"GetSelect({i})"),
            Eff.Binary => new CsMapping("StepValue?", $"GetSelect({i})"),
            Eff.Unknown => new CsMapping("StepValue?", $"GetSelect({i})"),
            Eff.Int => optional
                ? new CsMapping("int?", $"GetInt({i})")
                : new CsMapping("int", $"GetInt({i}) ?? 0"),
            Eff.Real => optional
                ? new CsMapping("double?", $"GetDouble({i})")
                : new CsMapping("double", $"GetDouble({i}) ?? 0.0"),
            Eff.String => new CsMapping("string?", $"GetString({i})"),
            Eff.Bool => optional
                ? new CsMapping("bool?", $"GetBool({i})")
                : new CsMapping("bool", $"GetBool({i}) ?? false"),
            Eff.Logical => new CsMapping("StepLogical", $"GetLogical({i})"),
            Eff.Aggregate => MapAggregate(agg!, i),
            _ => new CsMapping("StepValue?", $"GetSelect({i})"),
        };
    }

    private CsMapping MapAggregate(ExpressAggregateType agg, string i)
    {
        (Eff kind, string? name, ExpressAggregateType? inner) = Resolve(agg.Element);
        return kind switch
        {
            Eff.Entity => new CsMapping($"IReadOnlyList<{CsNaming.ClassName(name!)}>", $"GetRefList<{CsNaming.ClassName(name!)}>({i})"),
            Eff.Real => new CsMapping("IReadOnlyList<double>", $"GetDoubleList({i})"),
            Eff.Int => new CsMapping("IReadOnlyList<int>", $"GetIntList({i})"),
            Eff.String => new CsMapping("IReadOnlyList<string>", $"GetStringList({i})"),
            Eff.Aggregate => MapNestedAggregate(inner!, i),
            _ => new CsMapping("IReadOnlyList<StepValue>", $"GetSelectList({i})"),
        };
    }

    private CsMapping MapNestedAggregate(ExpressAggregateType inner, string i)
    {
        (Eff kind, string? name, _) = Resolve(inner.Element);
        return kind switch
        {
            Eff.Entity => new CsMapping($"IReadOnlyList<IReadOnlyList<{CsNaming.ClassName(name!)}>>", $"GetRefListList<{CsNaming.ClassName(name!)}>({i})"),
            Eff.Real => new CsMapping("IReadOnlyList<IReadOnlyList<double>>", $"GetDoubleListList({i})"),
            _ => new CsMapping("IReadOnlyList<StepValue>", $"GetSelectList({i})"),
        };
    }

    private (Eff Kind, string? Name, ExpressAggregateType? Agg) Resolve(ExpressTypeRef type)
    {
        switch (type)
        {
            case ExpressSimpleType s:
                return (s.Kind switch
                {
                    ExpressSimpleKind.Integer => Eff.Int,
                    ExpressSimpleKind.Real => Eff.Real,
                    ExpressSimpleKind.Number => Eff.Real,
                    ExpressSimpleKind.String => Eff.String,
                    ExpressSimpleKind.Boolean => Eff.Bool,
                    ExpressSimpleKind.Logical => Eff.Logical,
                    ExpressSimpleKind.Binary => Eff.Binary,
                    _ => Eff.Unknown,
                }, null, null);

            case ExpressAggregateType a:
                return (Eff.Aggregate, null, a);

            case ExpressNamedRef n:
                if (schema.EntitiesByName.ContainsKey(n.Name))
                {
                    return (Eff.Entity, n.Name, null);
                }

                if (schema.TypesByName.TryGetValue(n.Name, out ExpressNamedType? t))
                {
                    return t switch
                    {
                        ExpressEnumType => (Eff.Enum, n.Name, null),
                        ExpressSelectType => (Eff.Select, n.Name, null),
                        ExpressDefinedType d => Resolve(d.Underlying), // follow defined types
                        _ => (Eff.Unknown, n.Name, null),
                    };
                }

                return (Eff.Unknown, n.Name, null);

            default:
                return (Eff.Unknown, null, null);
        }
    }
}
