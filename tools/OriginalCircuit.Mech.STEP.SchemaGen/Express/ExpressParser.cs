using System.Globalization;

namespace OriginalCircuit.Mech.STEP.SchemaGen.Express;

/// <summary>
/// A pragmatic structural parser for EXPRESS schemas. It extracts exactly what the C#
/// generator needs — schema name, entities (supertypes + explicit attributes), and named
/// types (enumerations, selects, defined types) — and deliberately skips the parts that do
/// not affect the data mapping (DERIVE / INVERSE / UNIQUE / WHERE clauses, functions, rules,
/// procedures, constants).
/// </summary>
internal sealed class ExpressParser
{
    private readonly List<ExpressToken> _t;
    private int _i;
    private readonly List<string> _warnings = [];

    public ExpressParser(string source) => _t = new ExpressLexer(source).Tokenize();

    public IReadOnlyList<string> Warnings => _warnings;

    public ExpressSchema Parse()
    {
        var schema = new ExpressSchema();

        while (Kind != ExpressTokenKind.EndOfFile)
        {
            if (Kind != ExpressTokenKind.Word)
            {
                Advance();
                continue;
            }

            switch (Upper)
            {
                case "SCHEMA":
                    Advance();
                    if (Kind == ExpressTokenKind.Word)
                    {
                        schema.Name = Text;
                    }

                    SkipToPunct(";");
                    break;

                case "ENTITY":
                    Advance();
                    TryParse(() => schema.AddEntity(ParseEntity()), "END_ENTITY");
                    break;

                case "TYPE":
                    Advance();
                    TryParse(() => schema.AddType(ParseType()), "END_TYPE");
                    break;

                case "FUNCTION":
                    Advance();
                    SkipUntilWord("END_FUNCTION");
                    break;

                case "RULE":
                    Advance();
                    SkipUntilWord("END_RULE");
                    break;

                case "PROCEDURE":
                    Advance();
                    SkipUntilWord("END_PROCEDURE");
                    break;

                case "CONSTANT":
                    Advance();
                    SkipUntilWord("END_CONSTANT");
                    break;

                case "REFERENCE":
                case "USE":
                    Advance();
                    SkipToPunct(";");
                    break;

                default:
                    Advance();
                    break;
            }
        }

        return schema;
    }

    // ---- entity ------------------------------------------------------------

    private ExpressEntity ParseEntity()
    {
        string name = Text.ToLowerInvariant();
        Advance();
        var entity = new ExpressEntity(name);

        // Header: optional ABSTRACT / SUPERTYPE OF (...) / SUBTYPE OF (...) up to ';'.
        while (Kind != ExpressTokenKind.EndOfFile && !IsPunct(";"))
        {
            if (Kind == ExpressTokenKind.Word)
            {
                switch (Upper)
                {
                    case "ABSTRACT":
                        entity.IsAbstract = true;
                        Advance();
                        break;

                    case "SUPERTYPE":
                        Advance();
                        if (IsWord("OF"))
                        {
                            Advance();
                            SkipBalancedParens();
                        }

                        break;

                    case "SUBTYPE":
                        Advance();
                        if (IsWord("OF"))
                        {
                            Advance();
                        }

                        ReadNameList(entity.Supertypes);
                        break;

                    default:
                        Advance();
                        break;
                }
            }
            else if (IsPunct("("))
            {
                SkipBalancedParens();
            }
            else
            {
                Advance();
            }
        }

        Expect(";");

        // Body: explicit attributes until a section keyword or END_ENTITY.
        while (Kind != ExpressTokenKind.EndOfFile)
        {
            if (Kind == ExpressTokenKind.Word)
            {
                string kw = Upper;
                if (kw is "DERIVE" or "INVERSE" or "UNIQUE" or "WHERE")
                {
                    SkipUntilWord("END_ENTITY");
                    SkipOptionalSemicolon();
                    return entity;
                }

                if (kw == "END_ENTITY")
                {
                    Advance();
                    SkipOptionalSemicolon();
                    return entity;
                }

                ExpressAttribute? attr = ParseAttribute();
                if (attr is not null)
                {
                    entity.Attributes.Add(attr);
                }
            }
            else if (IsPunct(";"))
            {
                Advance();
            }
            else
            {
                Advance();
            }
        }

        return entity;
    }

    private ExpressAttribute? ParseAttribute()
    {
        string name = Text;
        Advance();

        // Redeclaration of an inherited attribute (SELF\super.attr or qualified name):
        // it refines an existing slot rather than adding one, so skip it.
        if (string.Equals(name, "SELF", StringComparison.OrdinalIgnoreCase) || IsPunct("\\") || IsPunct("."))
        {
            SkipToPunct(";");
            return null;
        }

        if (!Expect(":"))
        {
            SkipToPunct(";");
            return null;
        }

        bool optional = false;
        if (IsWord("OPTIONAL"))
        {
            optional = true;
            Advance();
        }

        ExpressTypeRef type = ParseTypeRef();
        SkipToPunct(";");
        return new ExpressAttribute(name.ToLowerInvariant(), optional, type);
    }

    // ---- type declaration --------------------------------------------------

    private ExpressNamedType ParseType()
    {
        string name = Text.ToLowerInvariant();
        Advance();
        Expect("=");

        // Skip leading select/enum modifiers (EXTENSIBLE, GENERIC_ENTITY, …).
        while (Kind == ExpressTokenKind.Word && Upper is "EXTENSIBLE" or "GENERIC_ENTITY")
        {
            Advance();
        }

        ExpressNamedType result;
        if (IsWord("ENUMERATION"))
        {
            Advance();
            if (IsWord("OF"))
            {
                Advance();
            }

            var items = new List<string>();
            ReadNameList(items);
            result = new ExpressEnumType(name, items);
        }
        else if (IsWord("SELECT"))
        {
            Advance();
            var items = new List<string>();
            ReadNameList(items);
            result = new ExpressSelectType(name, items);
        }
        else
        {
            ExpressTypeRef underlying = ParseTypeRef();
            result = new ExpressDefinedType(name, underlying);
        }

        SkipUntilWord("END_TYPE");
        SkipOptionalSemicolon();
        return result;
    }

    // ---- type references ---------------------------------------------------

    private ExpressTypeRef ParseTypeRef()
    {
        if (Kind != ExpressTokenKind.Word)
        {
            // Unexpected; consume one token and fall back to a generic named ref.
            string unexpected = Text;
            Advance();
            return new ExpressNamedRef(unexpected.ToLowerInvariant());
        }

        switch (Upper)
        {
            case "INTEGER": Advance(); return new ExpressSimpleType(ExpressSimpleKind.Integer);
            case "REAL": Advance(); return new ExpressSimpleType(ExpressSimpleKind.Real);
            case "NUMBER": Advance(); return new ExpressSimpleType(ExpressSimpleKind.Number);
            case "BOOLEAN": Advance(); return new ExpressSimpleType(ExpressSimpleKind.Boolean);
            case "LOGICAL": Advance(); return new ExpressSimpleType(ExpressSimpleKind.Logical);

            case "STRING":
                Advance();
                SkipWidth();
                return new ExpressSimpleType(ExpressSimpleKind.String);

            case "BINARY":
                Advance();
                SkipWidth();
                return new ExpressSimpleType(ExpressSimpleKind.Binary);

            case "LIST": return ParseAggregate(ExpressAggregateKind.List);
            case "SET": return ParseAggregate(ExpressAggregateKind.Set);
            case "BAG": return ParseAggregate(ExpressAggregateKind.Bag);
            case "ARRAY": return ParseAggregate(ExpressAggregateKind.Array);

            default:
                string named = Text.ToLowerInvariant();
                Advance();
                return new ExpressNamedRef(named);
        }
    }

    private ExpressTypeRef ParseAggregate(ExpressAggregateKind kind)
    {
        Advance(); // the aggregate keyword

        ExpressBound lower = ExpressBound.Unknown;
        ExpressBound upper = ExpressBound.Unknown;
        if (IsPunct("["))
        {
            Advance();
            lower = ReadBound();
            Expect(":");
            upper = ReadBound();
            Expect("]");
        }

        if (IsWord("OF"))
        {
            Advance();
        }

        bool unique = false;
        bool optionalElements = false;
        while (Kind == ExpressTokenKind.Word && Upper is "UNIQUE" or "OPTIONAL")
        {
            if (Upper == "UNIQUE")
            {
                unique = true;
            }
            else
            {
                optionalElements = true;
            }

            Advance();
        }

        ExpressTypeRef element = ParseTypeRef();
        return new ExpressAggregateType(kind, lower, upper, unique, optionalElements, element);
    }

    private ExpressBound ReadBound()
    {
        if (IsPunct("?"))
        {
            Advance();
            return ExpressBound.Unknown;
        }

        if (Kind == ExpressTokenKind.Number && int.TryParse(Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
        {
            Advance();
            return new ExpressBound(false, value);
        }

        // A bound expressed as something other than a literal (rare in attribute types).
        SkipBoundExpression();
        return ExpressBound.Unknown;
    }

    private void SkipWidth()
    {
        if (IsPunct("("))
        {
            SkipBalancedParens();
        }

        if (IsWord("FIXED"))
        {
            Advance();
        }
    }

    // ---- helpers -----------------------------------------------------------

    private ExpressTokenKind Kind => _t[_i].Kind;

    private string Text => _t[_i].Text;

    private string Upper => _t[_i].Text.ToUpperInvariant();

    private void Advance()
    {
        if (_i < _t.Count - 1)
        {
            _i++;
        }
    }

    private bool IsWord(string keyword) =>
        Kind == ExpressTokenKind.Word && string.Equals(_t[_i].Text, keyword, StringComparison.OrdinalIgnoreCase);

    private bool IsPunct(string p) => Kind == ExpressTokenKind.Punct && _t[_i].Text == p;

    private bool Expect(string punct)
    {
        if (IsPunct(punct))
        {
            Advance();
            return true;
        }

        return false;
    }

    /// <summary>Reads <c>( name {, name} )</c> (lower-cased) into <paramref name="into"/>.</summary>
    private void ReadNameList(List<string> into)
    {
        if (!Expect("("))
        {
            return;
        }

        while (Kind != ExpressTokenKind.EndOfFile && !IsPunct(")"))
        {
            if (Kind == ExpressTokenKind.Word)
            {
                into.Add(Text.ToLowerInvariant());
                Advance();
            }
            else
            {
                Advance(); // commas and stray tokens
            }
        }

        Expect(")");
    }

    private void SkipBalancedParens()
    {
        if (!IsPunct("("))
        {
            return;
        }

        int depth = 0;
        while (Kind != ExpressTokenKind.EndOfFile)
        {
            if (IsPunct("("))
            {
                depth++;
            }
            else if (IsPunct(")"))
            {
                depth--;
                if (depth == 0)
                {
                    Advance();
                    return;
                }
            }

            Advance();
        }
    }

    private void SkipBoundExpression()
    {
        // Consume tokens up to the ':' or ']' that delimits a bound.
        while (Kind != ExpressTokenKind.EndOfFile && !IsPunct(":") && !IsPunct("]"))
        {
            if (IsPunct("("))
            {
                SkipBalancedParens();
            }
            else
            {
                Advance();
            }
        }
    }

    private void SkipToPunct(string punct)
    {
        while (Kind != ExpressTokenKind.EndOfFile && !IsPunct(punct))
        {
            Advance();
        }

        Expect(punct);
    }

    private void SkipUntilWord(string keyword)
    {
        while (Kind != ExpressTokenKind.EndOfFile && !IsWord(keyword))
        {
            Advance();
        }

        if (IsWord(keyword))
        {
            Advance();
        }
    }

    private void SkipOptionalSemicolon()
    {
        if (IsPunct(";"))
        {
            Advance();
        }
    }

    private void TryParse(Action parse, string resyncKeyword)
    {
        int before = _i;
        try
        {
            parse();
        }
        catch (Exception ex)
        {
            _warnings.Add($"Parse error near token {before} ({_t[Math.Min(before, _t.Count - 1)].Text}): {ex.Message}");
            if (_i <= before)
            {
                Advance();
            }

            SkipUntilWord(resyncKeyword);
            SkipOptionalSemicolon();
        }
    }
}
