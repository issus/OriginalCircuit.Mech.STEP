using System.Text;
using OriginalCircuit.Mech.STEP.Core.Part21;

namespace OriginalCircuit.Mech.STEP.Core;

/// <summary>
/// A parsed STEP (ISO 10303-21, "Part 21") exchange file: its header plus the ordered,
/// ID-keyed table of <c>DATA</c>-section entity instances.
/// </summary>
/// <remarks>
/// <para>
/// This is the lossless syntactic foundation of the library. The model preserves the
/// original entity ids, the exact <c>DATA</c>-section ordering, and the verbatim text of
/// every instance — including instance types the rest of the library does not understand.
/// Writing a file that was parsed and not modified reproduces the original bytes
/// (the file is treated as Latin-1 so any byte content round-trips exactly).
/// </para>
/// <para>
/// The typed object graph built by higher layers is a <em>view</em> over this table; it
/// never drives serialization order.
/// </para>
/// </remarks>
public sealed class StepFile
{
    /// <summary>
    /// Latin-1 (ISO-8859-1) maps every byte 0–255 to the identical code point, so decoding
    /// then re-encoding is byte-exact for any input regardless of its true encoding.
    /// </summary>
    private static readonly Encoding ExchangeEncoding = Encoding.Latin1;

    private readonly string _source;
    private readonly List<Part21Element> _elements;
    private readonly int _epilogueStart;
    private readonly Dictionary<long, StepEntity> _index;

    private StepFile(Part21ParseResult result)
    {
        _source = result.Source;
        _elements = result.Elements;
        _epilogueStart = result.EpilogueStart;
        _index = result.Index;
        Header = new StepHeader(result.HeaderEntities);
        Entities = result.DataEntities;
    }

    /// <summary>The typed view over the file's <c>HEADER</c> section.</summary>
    public StepHeader Header { get; }

    /// <summary>
    /// The <c>DATA</c>-section entity instances in their original file order. This ordered,
    /// ID-keyed table is the source of truth for serialization.
    /// </summary>
    public IReadOnlyList<StepEntity> Entities { get; }

    /// <summary>Looks up a data instance by its id in O(1); returns null if absent.</summary>
    public StepEntity? GetEntity(long id) => _index.TryGetValue(id, out StepEntity? e) ? e : null;

    /// <summary>True if a data instance with the given id exists.</summary>
    public bool ContainsEntity(long id) => _index.ContainsKey(id);

    // ---- parsing -----------------------------------------------------------

    /// <summary>Parses a STEP file from a string already decoded from its bytes.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
    public static StepFile Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return new StepFile(new Part21Parser(text).Parse());
    }

    /// <summary>Parses a STEP file from its raw bytes (decoded as Latin-1 for byte-exact fidelity).</summary>
    public static StepFile ParseBytes(ReadOnlySpan<byte> bytes) => Parse(ExchangeEncoding.GetString(bytes));

    /// <summary>Reads and parses a STEP file from disk.</summary>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
    public static StepFile Load(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return ParseBytes(File.ReadAllBytes(path));
    }

    /// <summary>Asynchronously reads and parses a STEP file from disk.</summary>
    public static async Task<StepFile> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(path);
        byte[] bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        return ParseBytes(bytes);
    }

    // ---- serialization -----------------------------------------------------

    /// <summary>
    /// Writes the file to a <see cref="TextWriter"/>. For an unmodified document this
    /// reproduces the original text exactly, by emitting each top-level element's captured
    /// source span in order, followed by the trailing epilogue trivia.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="writer"/> is null.</exception>
    public void Write(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ReadOnlySpan<char> src = _source;
        foreach (Part21Element element in _elements)
        {
            writer.Write(src.Slice(element.RawStart, element.RawEnd - element.RawStart));
        }

        writer.Write(src[_epilogueStart..]);
    }

    /// <summary>Writes the file to a stream as Latin-1 bytes (byte-exact for an unmodified document).</summary>
    /// <exception cref="ArgumentNullException"><paramref name="stream"/> is null.</exception>
    public void Write(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        // Latin-1, no BOM. Leave the stream open for the caller.
        using var writer = new StreamWriter(stream, ExchangeEncoding, leaveOpen: true);
        Write(writer);
    }

    /// <summary>Writes the file to disk (byte-exact for an unmodified document).</summary>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is null.</exception>
    public void Save(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        File.WriteAllBytes(path, ToBytes());
    }

    /// <summary>Serializes the file to a string (byte-for-byte the original text when unmodified).</summary>
    public string ToText()
    {
        var sb = new StringBuilder(_source.Length);
        using var writer = new StringWriter(sb);
        Write(writer);
        return sb.ToString();
    }

    /// <summary>Serializes the file to a Latin-1 byte array (byte-exact when unmodified).</summary>
    public byte[] ToBytes() => ExchangeEncoding.GetBytes(ToText());
}
