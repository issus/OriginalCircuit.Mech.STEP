namespace OriginalCircuit.Mech.STEP.SchemaGen.Express;

internal enum ExpressTokenKind
{
    Word,    // identifier or keyword (letters, digits, underscore; starts with letter/underscore)
    Number,  // integer or real literal
    String,  // 'single quoted'
    Punct,   // a single punctuation character: ( ) [ ] : ; , = ? * \ . etc.
    EndOfFile,
}

internal readonly struct ExpressToken(ExpressTokenKind kind, string text)
{
    public ExpressTokenKind Kind { get; } = kind;

    public string Text { get; } = text;

    public override string ToString() => $"{Kind}:{Text}";
}

/// <summary>
/// Tokenizer for EXPRESS (ISO 10303-11) source. Skips whitespace, <c>-- line</c> comments
/// and <c>(* block *)</c> comments. Punctuation is emitted one character at a time, which is
/// all the structural parser needs (it never has to interpret operators like <c>:=</c>).
/// </summary>
internal sealed class ExpressLexer
{
    private readonly string _s;
    private int _pos;

    public ExpressLexer(string source) => _s = source;

    public List<ExpressToken> Tokenize()
    {
        var tokens = new List<ExpressToken>(_s.Length / 5);
        int len = _s.Length;

        while (true)
        {
            SkipTrivia();
            if (_pos >= len)
            {
                tokens.Add(new ExpressToken(ExpressTokenKind.EndOfFile, string.Empty));
                break;
            }

            char c = _s[_pos];

            if (IsWordStart(c))
            {
                int start = _pos;
                _pos++;
                while (_pos < len && IsWordChar(_s[_pos]))
                {
                    _pos++;
                }

                tokens.Add(new ExpressToken(ExpressTokenKind.Word, _s[start.._pos]));
            }
            else if (char.IsDigit(c))
            {
                tokens.Add(new ExpressToken(ExpressTokenKind.Number, ReadNumber()));
            }
            else if (c == '\'')
            {
                tokens.Add(new ExpressToken(ExpressTokenKind.String, ReadString()));
            }
            else
            {
                _pos++;
                tokens.Add(new ExpressToken(ExpressTokenKind.Punct, c.ToString()));
            }
        }

        return tokens;
    }

    private void SkipTrivia()
    {
        int len = _s.Length;
        while (_pos < len)
        {
            char c = _s[_pos];
            if (char.IsWhiteSpace(c))
            {
                _pos++;
                continue;
            }

            // -- line comment
            if (c == '-' && _pos + 1 < len && _s[_pos + 1] == '-')
            {
                _pos += 2;
                while (_pos < len && _s[_pos] != '\n')
                {
                    _pos++;
                }

                continue;
            }

            // (* block comment *)  (EXPRESS block comments do not nest)
            if (c == '(' && _pos + 1 < len && _s[_pos + 1] == '*')
            {
                _pos += 2;
                while (_pos < len && !(_s[_pos] == '*' && _pos + 1 < len && _s[_pos + 1] == ')'))
                {
                    _pos++;
                }

                if (_pos < len)
                {
                    _pos += 2;
                }

                continue;
            }

            break;
        }
    }

    private string ReadNumber()
    {
        int len = _s.Length;
        int start = _pos;
        while (_pos < len && char.IsDigit(_s[_pos]))
        {
            _pos++;
        }

        if (_pos < len && _s[_pos] == '.')
        {
            _pos++;
            while (_pos < len && char.IsDigit(_s[_pos]))
            {
                _pos++;
            }
        }

        if (_pos < len && (_s[_pos] == 'E' || _s[_pos] == 'e'))
        {
            _pos++;
            if (_pos < len && (_s[_pos] is '+' or '-'))
            {
                _pos++;
            }

            while (_pos < len && char.IsDigit(_s[_pos]))
            {
                _pos++;
            }
        }

        return _s[start.._pos];
    }

    private string ReadString()
    {
        int len = _s.Length;
        _pos++; // opening quote
        int start = _pos;
        while (_pos < len)
        {
            if (_s[_pos] == '\'')
            {
                if (_pos + 1 < len && _s[_pos + 1] == '\'')
                {
                    _pos += 2;
                    continue;
                }

                string value = _s[start.._pos];
                _pos++; // closing quote
                return value;
            }

            _pos++;
        }

        return _s[start.._pos];
    }

    private static bool IsWordStart(char c) => char.IsLetter(c) || c == '_';

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '_';
}
