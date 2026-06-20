using System.Text;
using OriginalCircuit.Mech.STEP.SchemaGen.Express;

namespace OriginalCircuit.Mech.STEP.SchemaGen.Emit;

/// <summary>
/// Emits the C# for the typed Schema layer from a parsed EXPRESS schema: one partial class per
/// entity (mirroring the first-supertype chain as C# inheritance), one enum per EXPRESS
/// enumeration, and the keyword→factory registry.
/// </summary>
internal sealed class CSharpEmitter(ExpressSchema schema)
{
    private const string Namespace = "OriginalCircuit.Mech.STEP.Schema";
    private readonly CsTypeMapper _mapper = new(schema);

    /// <summary>Writes the generated files into <paramref name="outputDir"/>. Returns a summary.</summary>
    public string Emit(string outputDir)
    {
        Directory.CreateDirectory(outputDir);

        List<ExpressEntity> entities = schema.Entities.OrderBy(e => e.Name, StringComparer.Ordinal).ToList();
        List<ExpressEnumType> enums = schema.Types.OfType<ExpressEnumType>()
            .OrderBy(e => e.Name, StringComparer.Ordinal).ToList();

        File.WriteAllText(Path.Combine(outputDir, "Enums.g.cs"), EmitEnums(enums));
        int props = 0;
        File.WriteAllText(Path.Combine(outputDir, "Entities.g.cs"), EmitEntities(entities, ref props));
        File.WriteAllText(Path.Combine(outputDir, "SchemaRegistry.g.cs"), EmitRegistry(entities));

        return $"entities {entities.Count}, enums {enums.Count}, properties {props}";
    }

    private static string EmitEnums(List<ExpressEnumType> enums)
    {
        var sb = new StringBuilder();
        Header(sb);
        sb.AppendLine($"namespace {Namespace};").AppendLine();

        foreach (ExpressEnumType e in enums)
        {
            string typeName = CsNaming.EnumTypeName(e.Name);
            sb.AppendLine($"/// <summary>EXPRESS enumeration <c>{e.Name}</c>.</summary>");
            sb.AppendLine($"public enum {typeName}");
            sb.AppendLine("{");

            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (string item in e.Items)
            {
                string member = CsNaming.EnumMemberName(item);
                if (used.Add(member))
                {
                    sb.AppendLine($"    {member},");
                }
            }

            sb.AppendLine("}").AppendLine();
        }

        return sb.ToString();
    }

    private string EmitEntities(List<ExpressEntity> entities, ref int propertyCount)
    {
        var sb = new StringBuilder();
        Header(sb);
        sb.AppendLine("using OriginalCircuit.Mech.STEP.Core;").AppendLine();
        sb.AppendLine($"namespace {Namespace};").AppendLine();

        foreach (ExpressEntity entity in entities)
        {
            propertyCount += EmitEntity(sb, entity);
        }

        return sb.ToString();
    }

    private int EmitEntity(StringBuilder sb, ExpressEntity entity)
    {
        string className = CsNaming.ClassName(entity.Name);

        string? firstSuper = entity.Supertypes.Count > 0 ? entity.Supertypes[0] : null;
        bool hasBase = firstSuper is not null && schema.EntitiesByName.ContainsKey(firstSuper);
        string baseClass = hasBase ? CsNaming.ClassName(firstSuper!) : "StepInstance";
        int baseCount = hasBase ? schema.FlattenAttributes(schema.EntitiesByName[firstSuper!]).Count : 0;

        IReadOnlyList<ExpressAttribute> flat = schema.FlattenAttributes(entity);

        // Names declared by the inherited (first-supertype) chain — avoid hiding them.
        var inheritedNames = new HashSet<string>(StringComparer.Ordinal);
        for (int k = 0; k < baseCount && k < flat.Count; k++)
        {
            inheritedNames.Add(CsNaming.Pascal(flat[k].Name));
        }

        sb.AppendLine($"/// <summary>AP214 entity <c>{entity.Name.ToUpperInvariant()}</c>.</summary>");
        sb.AppendLine($"public partial class {className} : {baseClass}");
        sb.AppendLine("{");
        sb.AppendLine($"    /// <summary>Wraps a <c>{entity.Name.ToUpperInvariant()}</c> entity within a model.</summary>");
        sb.AppendLine($"    public {className}(StepEntity entity, StepModel model) : base(entity, model) {{ }}");

        int count = 0;
        var used = new HashSet<string>(StringComparer.Ordinal);
        for (int idx = baseCount; idx < flat.Count; idx++)
        {
            ExpressAttribute attr = flat[idx];
            string basePascal = CsNaming.Pascal(attr.Name);
            if (inheritedNames.Contains(basePascal))
            {
                continue; // a multiple-inheritance duplicate already declared on a base
            }

            string propName = CsNaming.PropertyName(attr.Name, className);
            if (!used.Add(propName))
            {
                continue;
            }

            CsMapping map = _mapper.Map(attr, idx);
            sb.AppendLine();
            sb.AppendLine($"    /// <summary>EXPRESS <c>{attr.Name}{(attr.Optional ? " (OPTIONAL)" : "")}</c> — parameter {idx}.</summary>");
            sb.AppendLine($"    public {map.PropertyType} {propName} => {map.Getter};");
            count++;
        }

        sb.AppendLine("}").AppendLine();
        return count;
    }

    private static string EmitRegistry(List<ExpressEntity> entities)
    {
        var sb = new StringBuilder();
        Header(sb);
        sb.AppendLine("using System;");
        sb.AppendLine("using System.Collections.Generic;");
        sb.AppendLine("using OriginalCircuit.Mech.STEP.Core;").AppendLine();
        sb.AppendLine($"namespace {Namespace};").AppendLine();
        sb.AppendLine("internal static partial class SchemaRegistry");
        sb.AppendLine("{");
        sb.AppendLine("    static partial void RegisterAll(Dictionary<string, Func<StepEntity, StepModel, StepInstance>> map)");
        sb.AppendLine("    {");

        foreach (ExpressEntity entity in entities)
        {
            string keyword = entity.Name.ToUpperInvariant();
            string className = CsNaming.ClassName(entity.Name);
            sb.AppendLine($"        map[\"{keyword}\"] = static (e, m) => new {className}(e, m);");
        }

        sb.AppendLine("    }");
        sb.AppendLine("}");
        return sb.ToString();
    }

    private static void Header(StringBuilder sb)
    {
        sb.AppendLine("// <auto-generated/>");
        sb.AppendLine("// Generated from the EXPRESS schema by OriginalCircuit.Mech.STEP.SchemaGen. Do not edit.");
        sb.AppendLine("#nullable enable").AppendLine();
    }
}
