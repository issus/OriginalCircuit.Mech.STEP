using System.Globalization;

namespace OriginalCircuit.Mech.STEP.Core.Part21;

/// <summary>The structured result of parsing a Part 21 file.</summary>
internal sealed class Part21ParseResult
{
    public Part21ParseResult(
        string source,
        List<Part21Element> elements,
        List<StepHeaderEntity> headerEntities,
        List<StepEntity> dataEntities,
        Dictionary<long, StepEntity> index,
        int epilogueStart)
    {
        Source = source;
        Elements = elements;
        HeaderEntities = headerEntities;
        DataEntities = dataEntities;
        Index = index;
        EpilogueStart = epilogueStart;
    }

    public string Source { get; }

    public List<Part21Element> Elements { get; }

    public List<StepHeaderEntity> HeaderEntities { get; }

    public List<StepEntity> DataEntities { get; }

    public Dictionary<long, StepEntity> Index { get; }

    /// <summary>Index into the source where the trailing epilogue trivia begins.</summary>
    public int EpilogueStart { get; }
}

/// <summary>
/// Recursive-descent parser that turns a Part 21 source string into the ordered,
/// ID-keyed syntactic model.
/// </summary>
/// <remarks>
/// Parsing proceeds in two decoupled passes per top-level construct:
/// <list type="number">
/// <item>
/// <description>
/// Boundary detection: scan tokens to the terminating depth-0 <c>;</c>. This only
/// needs balanced parentheses and is robust to anything the value grammar cannot model.
/// </description>
/// </item>
/// <item>
/// <description>
/// Value parsing: build the <see cref="StepValue"/> tree from the captured token slice.
/// This is sandboxed in a try/catch so a parameter form we do not model can never
/// affect the byte-faithful round-trip — the raw span is always preserved.
/// </description>
/// </item>
/// </list>
/// </remarks>
internal sealed class Part21Parser
{
    private readonly string _s;
    private List<Part21Token> _t = [];
    private int _i;

    // Upper bound (exclusive) used while parsing a single entity's value tree, so the
    // value parser can never wander past the entity's terminating ';'.
    private int _limit;

    public Part21Parser(string source) => _s = source ?? throw new ArgumentNullException(nameof(source));

    public Part21ParseResult Parse()
    {
        _t = new Part21Tokenizer(_s).Tokenize();
        _limit = _t.Count;

        var elements = new List<Part21Element>();
        var headerEntities = new List<StepHeaderEntity>();
        var dataEntities = new List<StepEntity>();
        var index = new Dictionary<long, StepEntity>();

        _i = 0;
        int n = _t.Count;

        while (_i < n && _t[_i].Kind != Part21TokenKind.EndOfFile)
        {
            int startTok = _i;
            Part21Token first = _t[startTok];

            if (first.Kind == Part21TokenKind.InstanceName)
            {
                int semi = ConsumeToSemicolonInclusive();
                int resume = _i;
                StepEntity entity = ParseDataEntity(startTok, semi);
                _i = resume;

                elements.Add(new Part21Element(Part21ElementKind.DataEntity, first.FullStart, _t[semi].End)
                {
                    DataEntity = entity,
                });
                dataEntities.Add(entity);
                index[entity.Id] = entity; // last wins on the (invalid) chance of a duplicate id
                continue;
            }

            if (first.Kind == Part21TokenKind.Keyword)
            {
                string kw = TokenText(first);
                Part21ElementKind? structural = kw switch
                {
                    "ISO-10303-21" => Part21ElementKind.StartTag,
                    "HEADER" => Part21ElementKind.HeaderStart,
                    "DATA" => Part21ElementKind.DataStart,
                    "ENDSEC" => Part21ElementKind.SectionEnd,
                    "END-ISO-10303-21" => Part21ElementKind.EndTag,
                    _ => null,
                };

                if (structural is { } kind)
                {
                    int semi = ConsumeToSemicolonInclusive();
                    elements.Add(new Part21Element(kind, first.FullStart, _t[semi].End));
                    continue;
                }

                // A keyword that is not a section marker: a header-section entity.
                {
                    int semi = ConsumeToSemicolonInclusive();
                    int resume = _i;
                    StepHeaderEntity he = ParseHeaderEntity(startTok, semi);
                    _i = resume;

                    elements.Add(new Part21Element(Part21ElementKind.HeaderEntity, first.FullStart, _t[semi].End)
                    {
                        HeaderEntity = he,
                    });
                    headerEntities.Add(he);
                    continue;
                }
            }

            // Anything else at top level is preserved verbatim so nothing is ever lost.
            {
                int semi = ConsumeToSemicolonInclusive();
                elements.Add(new Part21Element(Part21ElementKind.Unknown, first.FullStart, _t[semi].End));
            }
        }

        int epilogueStart = elements.Count > 0 ? elements[^1].RawEnd : 0;
        return new Part21ParseResult(_s, elements, headerEntities, dataEntities, index, epilogueStart);
    }

    /// <summary>
    /// Advances from the current token to the next depth-0 <see cref="Part21TokenKind.Semicolon"/>
    /// (inclusive), leaving <c>_i</c> just past it. Returns the index of the terminator
    /// token. If end-of-file is reached first, returns the EOF token index and parks
    /// <c>_i</c> on it (so the outer loop terminates cleanly and nothing is lost).
    /// </summary>
    private int ConsumeToSemicolonInclusive()
    {
        int n = _t.Count;
        int depth = 0;

        while (_i < n && _t[_i].Kind != Part21TokenKind.EndOfFile)
        {
            Part21TokenKind k = _t[_i].Kind;
            if (k == Part21TokenKind.LParen)
            {
                depth++;
            }
            else if (k == Part21TokenKind.RParen && depth > 0)
            {
                depth--;
            }

            if (k == Part21TokenKind.Semicolon && depth <= 0)
            {
                int idx = _i;
                _i++;
                return idx;
            }

            _i++;
        }

        return _i < n ? _i : n - 1; // EOF index
    }

    private StepEntity ParseDataEntity(int startTok, int semicolonIndex)
    {
        long id = ParseInstanceId(_t[startTok]);
        bool isComplex = false;
        IReadOnlyList<StepSimpleRecord> records;

        try
        {
            _i = startTok;
            _limit = semicolonIndex;
            Expect(Part21TokenKind.InstanceName); // #id
            Expect(Part21TokenKind.Equals);
            records = ParseEntityBody(out isComplex);
        }
        catch (Exception ex) when (ex is StepParseException or FormatException or OverflowException)
        {
            // Value-tree parsing failed; the entity is still preserved verbatim via its
            // raw span, which is all the round-trip needs.
            records = Array.Empty<StepSimpleRecord>();
            isComplex = false;
        }

        // RawText is the instance text itself, so it starts at the token text (Start),
        // not at FullStart which would include the preceding whitespace/comment trivia.
        int rawStart = _t[startTok].Start;
        int rawEnd = _t[semicolonIndex].End;
        return new StepEntity(id, isComplex, records, _s, rawStart, rawEnd);
    }

    private StepHeaderEntity ParseHeaderEntity(int startTok, int semicolonIndex)
    {
        string keyword = TokenText(_t[startTok]);
        IReadOnlyList<StepValue> parameters;

        try
        {
            _i = startTok;
            _limit = semicolonIndex;
            Expect(Part21TokenKind.Keyword);
            Expect(Part21TokenKind.LParen);
            parameters = ParseParameterList();
            Expect(Part21TokenKind.RParen);
        }
        catch (Exception ex) when (ex is StepParseException or FormatException or OverflowException)
        {
            parameters = Array.Empty<StepValue>();
        }

        int rawStart = _t[startTok].Start;
        int rawEnd = _t[semicolonIndex].End;
        return new StepHeaderEntity(keyword, parameters, _s, rawStart, rawEnd);
    }

    private IReadOnlyList<StepSimpleRecord> ParseEntityBody(out bool isComplex)
    {
        if (CurrentKind == Part21TokenKind.LParen)
        {
            // Complex instance: ( KEYWORD(..) KEYWORD(..) ... )
            isComplex = true;
            Advance(); // (
            var list = new List<StepSimpleRecord>();
            while (CurrentKind == Part21TokenKind.Keyword)
            {
                string kw = TokenText(_t[_i]);
                Advance();
                Expect(Part21TokenKind.LParen);
                IReadOnlyList<StepValue> pars = ParseParameterList();
                Expect(Part21TokenKind.RParen);
                list.Add(new StepSimpleRecord(kw, pars));
            }

            Expect(Part21TokenKind.RParen);
            return list;
        }

        if (CurrentKind == Part21TokenKind.Keyword)
        {
            isComplex = false;
            string kw = TokenText(_t[_i]);
            Advance();
            Expect(Part21TokenKind.LParen);
            IReadOnlyList<StepValue> pars = ParseParameterList();
            Expect(Part21TokenKind.RParen);
            return [new StepSimpleRecord(kw, pars)];
        }

        throw new StepParseException("Expected an entity body (a keyword or '(').", CurrentStart);
    }

    /// <summary>
    /// Parses a comma-separated parameter list. The opening <c>(</c> has already been
    /// consumed; on return the current token is the matching <c>)</c>.
    /// </summary>
    private IReadOnlyList<StepValue> ParseParameterList()
    {
        if (CurrentKind == Part21TokenKind.RParen)
        {
            return Array.Empty<StepValue>();
        }

        var items = new List<StepValue>();
        while (true)
        {
            items.Add(ParseValue());
            if (CurrentKind == Part21TokenKind.Comma)
            {
                Advance();
                continue;
            }

            break;
        }

        return items;
    }

    private StepValue ParseValue()
    {
        Part21Token tok = _i < _limit ? _t[_i] : default;
        switch (CurrentKind)
        {
            case Part21TokenKind.InstanceName:
            case Part21TokenKind.ValueInstanceName:
                Advance();
                return new StepReference(ParseInstanceId(tok));

            case Part21TokenKind.String:
                Advance();
                return new StepString(StringContent(tok));

            case Part21TokenKind.Binary:
                Advance();
                return new StepBinary(BinaryContent(tok));

            case Part21TokenKind.Integer:
            {
                Advance();
                string raw = TokenText(tok);
                return new StepInteger(long.Parse(raw, NumberStyles.Integer | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture), raw);
            }

            case Part21TokenKind.Real:
            {
                Advance();
                string raw = TokenText(tok);
                return new StepReal(double.Parse(raw, NumberStyles.Float, CultureInfo.InvariantCulture), raw);
            }

            case Part21TokenKind.Enumeration:
                Advance();
                return new StepEnumeration(EnumerationName(tok));

            case Part21TokenKind.Dollar:
                Advance();
                return StepUnset.Instance;

            case Part21TokenKind.Star:
                Advance();
                return StepRedeclared.Instance;

            case Part21TokenKind.LParen:
            {
                Advance();
                IReadOnlyList<StepValue> items = ParseParameterList();
                Expect(Part21TokenKind.RParen);
                return new StepList(items);
            }

            case Part21TokenKind.Keyword:
            {
                string kw = TokenText(tok);
                Advance();
                if (CurrentKind == Part21TokenKind.LParen)
                {
                    Advance();
                    IReadOnlyList<StepValue> pars = ParseParameterList();
                    Expect(Part21TokenKind.RParen);
                    return new StepTypedValue(kw, pars);
                }

                return new StepTypedValue(kw, Array.Empty<StepValue>());
            }

            default:
                throw new StepParseException("Unexpected token while parsing a value.", CurrentStart);
        }
    }

    // ---- token helpers -----------------------------------------------------

    private Part21TokenKind CurrentKind => _i < _limit ? _t[_i].Kind : Part21TokenKind.EndOfFile;

    private int CurrentStart => _i < _limit ? _t[_i].Start : _s.Length;

    private void Advance() => _i++;

    private void Expect(Part21TokenKind kind)
    {
        if (CurrentKind != kind)
        {
            throw new StepParseException($"Expected {kind} but found {CurrentKind}.", CurrentStart);
        }

        Advance();
    }

    private string TokenText(in Part21Token tok) => _s.Substring(tok.Start, tok.Length);

    private long ParseInstanceId(in Part21Token tok)
    {
        // tok text is "#123" or "@123"; parse the digits after the sigil.
        return long.Parse(_s.AsSpan(tok.Start + 1, tok.Length - 1), NumberStyles.None, CultureInfo.InvariantCulture);
    }

    private string StringContent(in Part21Token tok)
    {
        // Strip the surrounding single quotes; tolerate an unterminated literal.
        int innerStart = tok.Start + 1;
        int innerLen = tok.Length - 1;
        if (tok.Length >= 2 && _s[tok.End - 1] == '\'')
        {
            innerLen = tok.Length - 2;
        }

        return innerLen <= 0 ? string.Empty : _s.Substring(innerStart, innerLen);
    }

    private string BinaryContent(in Part21Token tok)
    {
        int innerStart = tok.Start + 1;
        int innerLen = tok.Length - 1;
        if (tok.Length >= 2 && _s[tok.End - 1] == '"')
        {
            innerLen = tok.Length - 2;
        }

        return innerLen <= 0 ? string.Empty : _s.Substring(innerStart, innerLen);
    }

    private string EnumerationName(in Part21Token tok)
    {
        // tok text is ".NAME."; strip the dots.
        int start = tok.Start + 1;
        int end = tok.End;
        if (end > start && _s[end - 1] == '.')
        {
            end--;
        }

        return end <= start ? string.Empty : _s.Substring(start, end - start);
    }
}
