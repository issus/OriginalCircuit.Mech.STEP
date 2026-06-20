namespace OriginalCircuit.Mech.STEP.Core.Part21;

/// <summary>
/// Lexical categories produced by <see cref="Part21Tokenizer"/> for an
/// ISO 10303-21 (STEP "Part 21") exchange file.
/// </summary>
internal enum Part21TokenKind
{
    /// <summary>End of input. Carries any trailing trivia in its full span.</summary>
    EndOfFile,

    /// <summary>
    /// A standard keyword: an entity type name, a section keyword
    /// (<c>HEADER</c>, <c>DATA</c>, <c>ENDSEC</c>) or the file start/end tags
    /// (<c>ISO-10303-21</c>, <c>END-ISO-10303-21</c>).
    /// </summary>
    Keyword,

    /// <summary>A user-defined keyword, e.g. <c>!FOO</c>.</summary>
    UserKeyword,

    /// <summary>An entity instance name / reference, e.g. <c>#123</c>.</summary>
    InstanceName,

    /// <summary>A value instance name, e.g. <c>@123</c> (Part 21 edition 3).</summary>
    ValueInstanceName,

    /// <summary>An integer literal (no decimal point), e.g. <c>-42</c>.</summary>
    Integer,

    /// <summary>A real literal (contains a decimal point and/or exponent), e.g. <c>1.</c>, <c>0.5E-3</c>.</summary>
    Real,

    /// <summary>A string literal delimited by single quotes, e.g. <c>'abc'</c>.</summary>
    String,

    /// <summary>A binary literal delimited by double quotes, e.g. <c>"0A1F"</c>.</summary>
    Binary,

    /// <summary>An enumeration / boolean / logical value, e.g. <c>.T.</c>, <c>.MILLI.</c>.</summary>
    Enumeration,

    /// <summary>The unset/omitted value <c>$</c>.</summary>
    Dollar,

    /// <summary>The redeclared/derived value placeholder <c>*</c>.</summary>
    Star,

    /// <summary><c>(</c></summary>
    LParen,

    /// <summary><c>)</c></summary>
    RParen,

    /// <summary><c>,</c></summary>
    Comma,

    /// <summary><c>;</c></summary>
    Semicolon,

    /// <summary><c>=</c></summary>
    Equals,

    /// <summary>A character that does not begin any known token. Preserved so nothing is lost.</summary>
    Unknown,
}

/// <summary>
/// A single lexical token. Positions are character indices into the source
/// string (which, because the source is decoded as Latin-1, equal byte offsets).
/// </summary>
/// <remarks>
/// <para>
/// <see cref="FullStart"/> is the start of this token's <em>leading trivia</em>
/// (whitespace and <c>/* */</c> comments); <see cref="Start"/> is the start of
/// the token text itself; <see cref="End"/> is one past the token text.
/// </para>
/// <para>
/// Tokens tile the source contiguously: each token's <see cref="End"/> equals the
/// next token's <see cref="FullStart"/>. Concatenating <c>source[FullStart..End]</c>
/// for every token (including the trailing <see cref="Part21TokenKind.EndOfFile"/>
/// token) reproduces the source exactly. This is what makes byte-faithful
/// re-serialization possible.
/// </para>
/// </remarks>
internal readonly struct Part21Token
{
    public Part21Token(Part21TokenKind kind, int fullStart, int start, int end)
    {
        Kind = kind;
        FullStart = fullStart;
        Start = start;
        End = end;
    }

    /// <summary>The lexical category of this token.</summary>
    public Part21TokenKind Kind { get; }

    /// <summary>Start index of the token's leading trivia.</summary>
    public int FullStart { get; }

    /// <summary>Start index of the token text.</summary>
    public int Start { get; }

    /// <summary>End index (exclusive) of the token text.</summary>
    public int End { get; }

    /// <summary>Length of the token text in characters.</summary>
    public int Length => End - Start;
}

/// <summary>
/// A hand-rolled, allocation-light tokenizer for ISO 10303-21 exchange files.
/// It is fully lossless: every character of the input is accounted for by exactly
/// one token's full span (text + preceding trivia), so the token stream alone is
/// sufficient to reproduce the input byte-for-byte.
/// </summary>
internal sealed class Part21Tokenizer
{
    private readonly string _s;
    private int _pos;

    public Part21Tokenizer(string source)
    {
        _s = source ?? throw new ArgumentNullException(nameof(source));
    }

    /// <summary>
    /// Tokenizes the whole input. The returned list always ends with a single
    /// <see cref="Part21TokenKind.EndOfFile"/> token whose full span captures any
    /// trailing trivia.
    /// </summary>
    public List<Part21Token> Tokenize()
    {
        var tokens = new List<Part21Token>(EstimateTokenCount());
        int len = _s.Length;

        while (true)
        {
            int fullStart = _pos;
            SkipTrivia();
            int start = _pos;

            if (_pos >= len)
            {
                tokens.Add(new Part21Token(Part21TokenKind.EndOfFile, fullStart, start, start));
                break;
            }

            char c = _s[_pos];
            Part21TokenKind kind;

            switch (c)
            {
                case '(': _pos++; kind = Part21TokenKind.LParen; break;
                case ')': _pos++; kind = Part21TokenKind.RParen; break;
                case ',': _pos++; kind = Part21TokenKind.Comma; break;
                case ';': _pos++; kind = Part21TokenKind.Semicolon; break;
                case '=': _pos++; kind = Part21TokenKind.Equals; break;
                case '$': _pos++; kind = Part21TokenKind.Dollar; break;
                case '*': _pos++; kind = Part21TokenKind.Star; break;
                case '#': ReadInstanceName(); kind = Part21TokenKind.InstanceName; break;
                case '@': ReadInstanceName(); kind = Part21TokenKind.ValueInstanceName; break;
                case '\'': ReadString(); kind = Part21TokenKind.String; break;
                case '"': ReadBinary(); kind = Part21TokenKind.Binary; break;
                case '.': ReadEnumeration(); kind = Part21TokenKind.Enumeration; break;
                case '!': ReadUserKeyword(); kind = Part21TokenKind.UserKeyword; break;
                default:
                    if (c is '+' or '-' || IsDigit(c))
                    {
                        kind = ReadNumber();
                    }
                    else if (IsKeywordStart(c))
                    {
                        kind = ReadKeywordOrTag();
                    }
                    else
                    {
                        // A stray character that begins no known token. Preserve it as a
                        // single Unknown token so re-serialization stays byte-exact.
                        _pos++;
                        kind = Part21TokenKind.Unknown;
                    }

                    break;
            }

            tokens.Add(new Part21Token(kind, fullStart, start, _pos));
        }

        return tokens;
    }

    /// <summary>Rough heuristic to size the token list and avoid repeated growth.</summary>
    private int EstimateTokenCount() => Math.Max(16, _s.Length / 6);

    /// <summary>Skips whitespace and <c>/* ... */</c> block comments.</summary>
    private void SkipTrivia()
    {
        int len = _s.Length;
        while (_pos < len)
        {
            char c = _s[_pos];
            if (c is ' ' or '\t' or '\r' or '\n' or '\f' or '\v')
            {
                _pos++;
                continue;
            }

            if (c == '/' && _pos + 1 < len && _s[_pos + 1] == '*')
            {
                _pos += 2;
                while (_pos < len && !(_s[_pos] == '*' && _pos + 1 < len && _s[_pos + 1] == '/'))
                {
                    _pos++;
                }

                if (_pos < len)
                {
                    _pos += 2; // consume the closing */
                }

                continue;
            }

            break;
        }
    }

    private void ReadInstanceName()
    {
        _pos++; // consume '#' or '@'
        int len = _s.Length;
        while (_pos < len && IsDigit(_s[_pos]))
        {
            _pos++;
        }
    }

    private void ReadString()
    {
        int len = _s.Length;
        _pos++; // opening quote
        while (_pos < len)
        {
            char ch = _s[_pos];
            if (ch == '\'')
            {
                if (_pos + 1 < len && _s[_pos + 1] == '\'')
                {
                    _pos += 2; // '' is an escaped single quote, part of the string
                    continue;
                }

                _pos++; // closing quote
                return;
            }

            _pos++;
        }

        // Unterminated string: consumed to EOF. Still lossless.
    }

    private void ReadBinary()
    {
        int len = _s.Length;
        _pos++; // opening double-quote
        while (_pos < len && _s[_pos] != '"')
        {
            _pos++;
        }

        if (_pos < len)
        {
            _pos++; // closing double-quote
        }
    }

    private void ReadEnumeration()
    {
        int len = _s.Length;
        _pos++; // opening '.'
        while (_pos < len && IsKeywordChar(_s[_pos]))
        {
            _pos++;
        }

        if (_pos < len && _s[_pos] == '.')
        {
            _pos++; // closing '.'
        }
    }

    private void ReadUserKeyword()
    {
        int len = _s.Length;
        _pos++; // '!'
        while (_pos < len && IsKeywordChar(_s[_pos]))
        {
            _pos++;
        }
    }

    private Part21TokenKind ReadNumber()
    {
        int len = _s.Length;
        if (_s[_pos] is '+' or '-')
        {
            _pos++;
        }

        while (_pos < len && IsDigit(_s[_pos]))
        {
            _pos++;
        }

        bool isReal = false;

        if (_pos < len && _s[_pos] == '.')
        {
            isReal = true;
            _pos++;
            while (_pos < len && IsDigit(_s[_pos]))
            {
                _pos++;
            }
        }

        if (_pos < len && (_s[_pos] == 'E' || _s[_pos] == 'e'))
        {
            isReal = true;
            _pos++;
            if (_pos < len && (_s[_pos] is '+' or '-'))
            {
                _pos++;
            }

            while (_pos < len && IsDigit(_s[_pos]))
            {
                _pos++;
            }
        }

        return isReal ? Part21TokenKind.Real : Part21TokenKind.Integer;
    }

    private Part21TokenKind ReadKeywordOrTag()
    {
        // The two hyphenated magic tokens must be recognised before normal keyword
        // scanning, because '-' is not a keyword character. Check the longer one first
        // (END-ISO-10303-21 vs the ordinary keyword ENDSEC, both starting with "END").
        if (MatchLiteral("END-ISO-10303-21") || MatchLiteral("ISO-10303-21"))
        {
            return Part21TokenKind.Keyword;
        }

        int len = _s.Length;
        _pos++; // first character (already verified as a keyword start)
        while (_pos < len && IsKeywordChar(_s[_pos]))
        {
            _pos++;
        }

        return Part21TokenKind.Keyword;
    }

    /// <summary>
    /// If the literal <paramref name="lit"/> occurs at the current position and is
    /// not immediately followed by a keyword character, consumes it and returns true.
    /// </summary>
    private bool MatchLiteral(string lit)
    {
        if (_pos + lit.Length > _s.Length)
        {
            return false;
        }

        for (int k = 0; k < lit.Length; k++)
        {
            if (_s[_pos + k] != lit[k])
            {
                return false;
            }
        }

        int after = _pos + lit.Length;
        if (after < _s.Length && IsKeywordChar(_s[after]))
        {
            return false;
        }

        _pos += lit.Length;
        return true;
    }

    private static bool IsDigit(char c) => c is >= '0' and <= '9';

    private static bool IsKeywordStart(char c) =>
        c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or '_';

    private static bool IsKeywordChar(char c) =>
        c is (>= 'A' and <= 'Z') or (>= 'a' and <= 'z') or (>= '0' and <= '9') or '_';
}
