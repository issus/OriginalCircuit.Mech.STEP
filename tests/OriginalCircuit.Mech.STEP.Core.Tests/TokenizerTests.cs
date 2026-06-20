using OriginalCircuit.Mech.STEP.Core.Part21;

namespace OriginalCircuit.Mech.STEP.Core.Tests;

/// <summary>
/// Lexer-level tests. The key invariant is <em>tiling</em>: every character of the
/// input belongs to exactly one token's full span, so re-concatenation is byte-exact.
/// </summary>
public sealed class TokenizerTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   \r\n\t  ")]
    [InlineData("ISO-10303-21;")]
    [InlineData("/* only a comment */")]
    [InlineData("#1 = CARTESIAN_POINT('a''b',(0.,-1.5E-2)); /* c */\r\n")]
    [InlineData("FILE_SCHEMA(('AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }'));")]
    [InlineData("#4=( NAMED_UNIT(*) SI_UNIT(.MILLI.,.METRE.) );")]
    [InlineData("'string with ; and ) and (' ")]
    public void Tokens_tile_the_source_exactly(string source)
    {
        List<Part21Token> tokens = new Part21Tokenizer(source).Tokenize();

        // Spans must be contiguous and cover the whole input.
        int cursor = 0;
        foreach (Part21Token t in tokens)
        {
            Assert.Equal(cursor, t.FullStart);
            Assert.True(t.Start >= t.FullStart);
            Assert.True(t.End >= t.Start);
            cursor = t.End;
        }

        Assert.Equal(source.Length, cursor);
        Assert.Equal(Part21TokenKind.EndOfFile, tokens[^1].Kind);

        string reassembled = string.Concat(tokens.Select(t => source.Substring(t.FullStart, t.End - t.FullStart)));
        Assert.Equal(source, reassembled);
    }

    [Fact]
    public void Number_classification_distinguishes_integers_and_reals()
    {
        Assert.Equal(Part21TokenKind.Integer, KindOf("42"));
        Assert.Equal(Part21TokenKind.Integer, KindOf("-7"));
        Assert.Equal(Part21TokenKind.Integer, KindOf("+5"));
        Assert.Equal(Part21TokenKind.Real, KindOf("1."));
        Assert.Equal(Part21TokenKind.Real, KindOf("0.5"));
        Assert.Equal(Part21TokenKind.Real, KindOf("-1.5E-2"));
        Assert.Equal(Part21TokenKind.Real, KindOf("6.02E23"));
    }

    [Fact]
    public void Magic_tags_are_single_keyword_tokens()
    {
        AssertSingleKeyword("ISO-10303-21");
        AssertSingleKeyword("END-ISO-10303-21");

        // ENDSEC must not be mistaken for the END- tag.
        List<Part21Token> t = new Part21Tokenizer("ENDSEC;").Tokenize();
        Assert.Equal(Part21TokenKind.Keyword, t[0].Kind);
        Assert.Equal("ENDSEC", "ENDSEC;".Substring(t[0].Start, t[0].Length));
        Assert.Equal(Part21TokenKind.Semicolon, t[1].Kind);
    }

    [Fact]
    public void Escaped_quotes_keep_the_string_one_token()
    {
        List<Part21Token> t = new Part21Tokenizer("'a''b'").Tokenize();
        Assert.Equal(Part21TokenKind.String, t[0].Kind);
        Assert.Equal("'a''b'", "'a''b'".Substring(t[0].Start, t[0].Length));
        Assert.Equal(Part21TokenKind.EndOfFile, t[1].Kind);
    }

    [Fact]
    public void Comment_is_leading_trivia_of_the_next_token()
    {
        const string src = "/* hi */#1";
        List<Part21Token> t = new Part21Tokenizer(src).Tokenize();
        Assert.Equal(Part21TokenKind.InstanceName, t[0].Kind);
        Assert.Equal(0, t[0].FullStart);          // trivia starts at 0
        Assert.Equal(8, t[0].Start);              // text "#1" starts after the comment
    }

    private static Part21TokenKind KindOf(string source) => new Part21Tokenizer(source).Tokenize()[0].Kind;

    private static void AssertSingleKeyword(string tag)
    {
        List<Part21Token> t = new Part21Tokenizer(tag).Tokenize();
        Assert.Equal(Part21TokenKind.Keyword, t[0].Kind);
        Assert.Equal(tag, tag.Substring(t[0].Start, t[0].Length));
        Assert.Equal(Part21TokenKind.EndOfFile, t[1].Kind);
    }
}
