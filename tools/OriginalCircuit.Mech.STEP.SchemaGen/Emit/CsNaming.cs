using System.Text;

namespace OriginalCircuit.Mech.STEP.SchemaGen.Emit;

/// <summary>Converts EXPRESS identifiers to idiomatic, collision-safe C# names.</summary>
internal static class CsNaming
{
    // Class names that the generated entity classes must not collide with (runtime types in
    // the Schema namespace / referenced Core types).
    private static readonly HashSet<string> ReservedTypeNames = new(StringComparer.Ordinal)
    {
        "StepInstance", "StepModel", "StepLogical", "StepComplexInstance", "StepUnknownInstance",
        "SchemaRegistry", "StepValue", "StepEntity", "StepFile", "StepHeader", "StepSimpleRecord",
    };

    // Member names already present on StepInstance / object that a property must not shadow.
    private static readonly HashSet<string> ReservedMemberNames = new(StringComparer.Ordinal)
    {
        "Entity", "Model", "Id", "Keyword", "ToString", "Equals", "GetHashCode", "GetType",
    };

    private static readonly HashSet<string> CsKeywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
        "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
        "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
        "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
        "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
        "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed", "short",
        "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw", "true",
        "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using", "virtual",
        "void", "volatile", "while",
    };

    /// <summary>Converts <c>snake_case</c> to <c>PascalCase</c>.</summary>
    public static string Pascal(string snake)
    {
        var sb = new StringBuilder(snake.Length);
        bool upcase = true;
        foreach (char c in snake)
        {
            if (c == '_')
            {
                upcase = true;
                continue;
            }

            sb.Append(upcase ? char.ToUpperInvariant(c) : c);
            upcase = false;
        }

        return sb.Length == 0 ? "_" : sb.ToString();
    }

    /// <summary>The C# class name for an entity, kept clear of runtime type-name collisions.</summary>
    public static string ClassName(string entityName)
    {
        string name = Pascal(entityName);
        return ReservedTypeNames.Contains(name) ? name + "Entity" : name;
    }

    /// <summary>The C# enum type name for an EXPRESS enumeration type.</summary>
    public static string EnumTypeName(string typeName)
    {
        string name = Pascal(typeName);
        return ReservedTypeNames.Contains(name) ? name + "Enum" : name;
    }

    /// <summary>
    /// The C# property name for an attribute on the given class, avoiding the enclosing type
    /// name and inherited member names.
    /// </summary>
    public static string PropertyName(string attributeName, string className)
    {
        string name = Pascal(attributeName);
        if (name == className || ReservedMemberNames.Contains(name))
        {
            name += "_";
        }

        return name;
    }

    /// <summary>The C# enum member name for an EXPRESS enumeration item.</summary>
    public static string EnumMemberName(string item)
    {
        string name = Pascal(item);
        if (name.Length == 0 || char.IsDigit(name[0]))
        {
            name = "_" + name;
        }

        if (CsKeywords.Contains(name))
        {
            name = "@" + name;
        }

        return name;
    }
}
