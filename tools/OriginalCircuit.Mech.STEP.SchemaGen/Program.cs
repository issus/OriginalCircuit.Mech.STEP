using System.Globalization;
using OriginalCircuit.Mech.STEP.Core;
using OriginalCircuit.Mech.STEP.SchemaGen.Emit;
using OriginalCircuit.Mech.STEP.SchemaGen.Express;

// Usage:
//   schemagen <schema.exp>                          parse + print stats
//   schemagen <schema.exp> --dump <entity_name>     print an entity's flattened attributes
//   schemagen <schema.exp> --validate <step files>  check param count == flattened attr count
//   schemagen <schema.exp> --emit <output dir>      generate the typed Schema C# files
string schemaPath = args.Length > 0 && !args[0].StartsWith("--", StringComparison.Ordinal)
    ? args[0]
    : "schemas/AP214E3_2010.exp";

if (!File.Exists(schemaPath))
{
    Console.Error.WriteLine($"Schema not found: {schemaPath}");
    return 2;
}

string text = File.ReadAllText(schemaPath);
var parser = new ExpressParser(text);
ExpressSchema schema = parser.Parse();

int enums = schema.Types.Count(t => t is ExpressEnumType);
int selects = schema.Types.Count(t => t is ExpressSelectType);
int defined = schema.Types.Count(t => t is ExpressDefinedType);

Console.WriteLine($"SCHEMA {schema.Name}");
Console.WriteLine($"  entities : {schema.Entities.Count}");
Console.WriteLine($"  types    : {schema.Types.Count}  (enum {enums}, select {selects}, defined {defined})");
Console.WriteLine($"  warnings : {parser.Warnings.Count}");
foreach (string w in parser.Warnings.Take(10))
{
    Console.WriteLine($"    ! {w}");
}

int dump = Array.IndexOf(args, "--dump");
if (dump >= 0 && dump + 1 < args.Length)
{
    string name = args[dump + 1].ToLowerInvariant();
    if (schema.EntitiesByName.TryGetValue(name, out ExpressEntity? e))
    {
        Console.WriteLine($"\nENTITY {e.Name}  (abstract={e.IsAbstract}, supertypes=[{string.Join(", ", e.Supertypes)}])");
        Console.WriteLine("  flattened explicit attributes (Part21 parameter order):");
        int idx = 0;
        foreach (ExpressAttribute a in schema.FlattenAttributes(e))
        {
            Console.WriteLine($"    [{idx++}] {a.Name}{(a.Optional ? " OPTIONAL" : "")} : {Describe(a.Type)}");
        }
    }
    else
    {
        Console.WriteLine($"\n(no entity named '{name}')");
    }
}

int emit = Array.IndexOf(args, "--emit");
if (emit >= 0 && emit + 1 < args.Length)
{
    string outDir = args[emit + 1];
    string summary = new CSharpEmitter(schema).Emit(outDir);
    Console.WriteLine($"\nGenerated into {outDir}: {summary}");
    return 0;
}

int validate = Array.IndexOf(args, "--validate");
if (validate >= 0)
{
    ValidateAgainstFixtures(schema, args.Skip(validate + 1).Where(a => !a.StartsWith("--", StringComparison.Ordinal)));
    return 0;
}

// Sanity self-checks on well-known geometry entities.
Console.WriteLine("\nSanity checks:");
Check("cartesian_point", ["name", "coordinates"]);
Check("direction", ["name", "direction_ratios"]);
Check("axis2_placement_3d", ["name", "location", "axis", "ref_direction"]);

return 0;

void Check(string entity, string[] expected)
{
    if (!schema.EntitiesByName.TryGetValue(entity, out ExpressEntity? e))
    {
        Console.WriteLine($"  {entity}: MISSING");
        return;
    }

    string[] actual = schema.FlattenAttributes(e).Select(a => a.Name).ToArray();
    bool ok = actual.SequenceEqual(expected);
    Console.WriteLine($"  {entity}: {(ok ? "OK" : "MISMATCH")}  [{string.Join(", ", actual)}]");
}

static string Describe(ExpressTypeRef t) => t switch
{
    ExpressSimpleType s => s.Kind.ToString().ToUpperInvariant(),
    ExpressNamedRef n => n.Name,
    ExpressAggregateType a =>
        $"{a.Kind.ToString().ToUpperInvariant()} [{Bound(a.Lower)}:{Bound(a.Upper)}] OF {Describe(a.Element)}",
    _ => "?",
};

static string Bound(ExpressBound b) => b.Unbounded ? "?" : b.Value.ToString(CultureInfo.InvariantCulture);

// For every SIMPLE instance, the Part21 parameter count must equal the number of flattened
// explicit attributes (optional-but-unset attributes still occupy a '$' slot). This validates
// the supertype flattening against real data across every entity type the fixtures use.
static void ValidateAgainstFixtures(ExpressSchema schema, IEnumerable<string> paths)
{
    var mismatches = new SortedDictionary<string, (int Expected, int Actual)>(StringComparer.Ordinal);
    var unknown = new SortedSet<string>(StringComparer.Ordinal);
    var okTypes = new SortedSet<string>(StringComparer.Ordinal);
    int simple = 0, complex = 0, total = 0;

    foreach (string path in paths)
    {
        if (!File.Exists(path))
        {
            Console.WriteLine($"  (missing: {path})");
            continue;
        }

        StepFile file = StepFile.Load(path);
        foreach (StepEntity e in file.Entities)
        {
            total++;
            if (e.IsComplex)
            {
                complex++;
                continue;
            }

            simple++;
            string key = e.Keyword.ToLowerInvariant();
            if (!schema.EntitiesByName.TryGetValue(key, out ExpressEntity? def))
            {
                unknown.Add(key);
                continue;
            }

            int expected = schema.FlattenAttributes(def).Count;
            int actual = e.Parameters.Count;
            if (expected == actual)
            {
                okTypes.Add(key);
            }
            else
            {
                mismatches[key] = (expected, actual);
            }
        }
    }

    Console.WriteLine("\nValidation (param count vs flattened attributes):");
    Console.WriteLine($"  instances           : {total} (simple {simple}, complex {complex})");
    Console.WriteLine($"  distinct OK types   : {okTypes.Count}");
    Console.WriteLine($"  mismatched types    : {mismatches.Count}");
    foreach ((string name, (int exp, int act)) in mismatches)
    {
        Console.WriteLine($"    MISMATCH {name}: expected {exp}, got {act}");
    }

    Console.WriteLine($"  unknown types       : {unknown.Count}");
    foreach (string u in unknown)
    {
        Console.WriteLine($"    UNKNOWN {u}");
    }
}
