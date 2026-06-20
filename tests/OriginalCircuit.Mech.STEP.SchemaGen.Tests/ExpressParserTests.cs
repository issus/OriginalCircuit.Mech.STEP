using OriginalCircuit.Mech.STEP.SchemaGen.Express;

namespace OriginalCircuit.Mech.STEP.SchemaGen.Tests;

public sealed class ExpressParserTests
{
    // A compact EXPRESS schema exercising inheritance flattening, OPTIONAL, DERIVE/WHERE
    // skipping, enums, selects, defined types, aggregates and comments.
    private const string Source = """
        SCHEMA test_schema;

        -- a line comment
        TYPE label = STRING; END_TYPE;
        TYPE length_measure = REAL; END_TYPE;
        (* a block comment *)
        TYPE ahead_or_behind = ENUMERATION OF (ahead, exact, behind); END_TYPE;
        TYPE geometric_set_select = SELECT (point, curve, surface); END_TYPE;

        ENTITY representation_item;
          name : label;
        END_ENTITY;

        ENTITY geometric_representation_item
          SUPERTYPE OF (point)
          SUBTYPE OF (representation_item);
        END_ENTITY;

        ENTITY point
          SUBTYPE OF (geometric_representation_item);
        END_ENTITY;

        ENTITY cartesian_point
          SUBTYPE OF (point);
          coordinates : LIST [1:3] OF length_measure;
        END_ENTITY;

        ENTITY direction
          SUBTYPE OF (geometric_representation_item);
          direction_ratios : LIST [2:3] OF REAL;
        END_ENTITY;

        ENTITY placement
          SUBTYPE OF (geometric_representation_item);
          location : cartesian_point;
        END_ENTITY;

        ENTITY axis2_placement_3d
          SUBTYPE OF (placement);
          axis : OPTIONAL direction;
          ref_direction : OPTIONAL direction;
        DERIVE
          p : LIST [3:3] OF direction := build_axes(axis, ref_direction);
        WHERE
          wr1 : SELF.location.dim = 3;
        END_ENTITY;

        END_SCHEMA;
        """;

    private static ExpressSchema Parse() => new ExpressParser(Source).Parse();

    [Fact]
    public void Schema_counts_are_correct()
    {
        var parser = new ExpressParser(Source);
        ExpressSchema schema = parser.Parse();

        Assert.Empty(parser.Warnings);
        Assert.Equal("test_schema", schema.Name);
        Assert.Equal(7, schema.Entities.Count);
        Assert.Equal(4, schema.Types.Count);
        Assert.Equal(1, schema.Types.Count(t => t is ExpressEnumType));
        Assert.Equal(1, schema.Types.Count(t => t is ExpressSelectType));
        Assert.Equal(2, schema.Types.Count(t => t is ExpressDefinedType));
    }

    [Fact]
    public void Flattening_orders_inherited_attributes_first()
    {
        ExpressSchema schema = Parse();

        string[] cp = schema.FlattenAttributes(schema.EntitiesByName["cartesian_point"]).Select(a => a.Name).ToArray();
        Assert.Equal(["name", "coordinates"], cp);

        string[] ax = schema.FlattenAttributes(schema.EntitiesByName["axis2_placement_3d"]).Select(a => a.Name).ToArray();
        Assert.Equal(["name", "location", "axis", "ref_direction"], ax); // DERIVE 'p' excluded
    }

    [Fact]
    public void Optional_is_detected()
    {
        ExpressSchema schema = Parse();
        IReadOnlyList<ExpressAttribute> attrs = schema.FlattenAttributes(schema.EntitiesByName["axis2_placement_3d"]);

        Assert.False(attrs.Single(a => a.Name == "location").Optional);
        Assert.True(attrs.Single(a => a.Name == "axis").Optional);
        Assert.True(attrs.Single(a => a.Name == "ref_direction").Optional);
    }

    [Fact]
    public void Enumeration_and_select_items_are_captured()
    {
        ExpressSchema schema = Parse();

        var en = Assert.IsType<ExpressEnumType>(schema.TypesByName["ahead_or_behind"]);
        Assert.Equal(["ahead", "exact", "behind"], en.Items);

        var sel = Assert.IsType<ExpressSelectType>(schema.TypesByName["geometric_set_select"]);
        Assert.Equal(["point", "curve", "surface"], sel.Items);
    }

    [Fact]
    public void Defined_type_underlying_is_captured()
    {
        ExpressSchema schema = Parse();

        var lm = Assert.IsType<ExpressDefinedType>(schema.TypesByName["length_measure"]);
        var simple = Assert.IsType<ExpressSimpleType>(lm.Underlying);
        Assert.Equal(ExpressSimpleKind.Real, simple.Kind);
    }

    [Fact]
    public void Aggregate_type_bounds_and_element_are_captured()
    {
        ExpressSchema schema = Parse();
        ExpressAttribute coords = schema.EntitiesByName["cartesian_point"].Attributes.Single();

        var agg = Assert.IsType<ExpressAggregateType>(coords.Type);
        Assert.Equal(ExpressAggregateKind.List, agg.Kind);
        Assert.False(agg.Lower.Unbounded);
        Assert.Equal(1, agg.Lower.Value);
        Assert.Equal(3, agg.Upper.Value);
        Assert.Equal("length_measure", Assert.IsType<ExpressNamedRef>(agg.Element).Name);
    }

    [Fact]
    public void Unbounded_upper_bound_is_parsed()
    {
        var schema = new ExpressParser("""
            SCHEMA s;
            ENTITY e; items : LIST [2:?] OF INTEGER; END_ENTITY;
            END_SCHEMA;
            """).Parse();

        var agg = Assert.IsType<ExpressAggregateType>(schema.EntitiesByName["e"].Attributes.Single().Type);
        Assert.Equal(2, agg.Lower.Value);
        Assert.True(agg.Upper.Unbounded);
    }
}
