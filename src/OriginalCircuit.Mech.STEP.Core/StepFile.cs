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
    private readonly List<StepEntity> _dataEntities;
    private readonly string _newLine;
    private long _maxId;

    private StepFile(Part21ParseResult result)
    {
        _source = result.Source;
        _elements = result.Elements;
        _epilogueStart = result.EpilogueStart;
        _index = result.Index;
        _dataEntities = result.DataEntities;
        Header = new StepHeader(result.HeaderEntities);

        _newLine = _source.Contains("\r\n", StringComparison.Ordinal) ? "\r\n" : "\n";
        foreach (long id in _index.Keys)
        {
            if (id > _maxId)
            {
                _maxId = id;
            }
        }
    }

    /// <summary>The typed view over the file's <c>HEADER</c> section.</summary>
    public StepHeader Header { get; }

    /// <summary>
    /// The <c>DATA</c>-section entity instances in their original file order. This ordered,
    /// ID-keyed table is the source of truth for serialization.
    /// </summary>
    public IReadOnlyList<StepEntity> Entities => _dataEntities;

    /// <summary>Looks up a data instance by its id in O(1); returns null if absent.</summary>
    public StepEntity? GetEntity(long id) => _index.TryGetValue(id, out StepEntity? e) ? e : null;

    /// <summary>True if a data instance with the given id exists.</summary>
    public bool ContainsEntity(long id) => _index.ContainsKey(id);

    // ---- mutation ----------------------------------------------------------

    /// <summary>Returns an unused entity id (one greater than the current maximum).</summary>
    public long AllocateId() => ++_maxId;

    /// <summary>
    /// Attaches a created entity (see <see cref="StepEntity.Create"/>) to the <c>DATA</c> section,
    /// appended after the existing instances. The id must be unused. Returns the entity.
    /// </summary>
    public StepEntity Add(StepEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        if (_index.ContainsKey(entity.Id))
        {
            throw new InvalidOperationException($"An entity with id #{entity.Id} already exists.");
        }

        _index[entity.Id] = entity;
        _dataEntities.Add(entity);
        if (entity.Id > _maxId)
        {
            _maxId = entity.Id;
        }

        var element = new Part21Element(Part21ElementKind.DataEntity, Part21Element.SyntheticSpan, Part21Element.SyntheticSpan)
        {
            DataEntity = entity,
            SyntheticSeparator = _newLine,
        };

        _elements.Insert(DataSectionEndIndex(), element);
        return entity;
    }

    /// <summary>Creates a simple entity, attaches it, and returns it.</summary>
    public StepEntity AddEntity(string keyword, params StepValue[] parameters) =>
        Add(StepEntity.Create(AllocateId(), keyword, parameters));

    /// <summary>
    /// Creates a complex (multi-record) entity such as
    /// <c>(LENGTH_UNIT() NAMED_UNIT(*) SI_UNIT(.MILLI.,.METRE.))</c>, attaches it, and returns it.
    /// Part 21 requires the records of a complex instance in alphabetical keyword order; they are
    /// sorted here so callers cannot write an invalid instance.
    /// </summary>
    public StepEntity AddComplexEntity(params StepSimpleRecord[] records)
    {
        ArgumentNullException.ThrowIfNull(records);
        if (records.Length == 0)
        {
            throw new ArgumentException("A complex instance needs at least one record.", nameof(records));
        }

        StepSimpleRecord[] sorted = [.. records.OrderBy(r => r.Keyword, StringComparer.Ordinal)];
        return Add(StepEntity.CreateComplex(AllocateId(), sorted));
    }

    /// <summary>Removes the data instance with the given id. Returns true if it existed.</summary>
    public bool RemoveEntity(long id)
    {
        if (!_index.Remove(id, out StepEntity? entity))
        {
            return false;
        }

        _dataEntities.Remove(entity);
        _elements.RemoveAll(e => ReferenceEquals(e.DataEntity, entity));
        return true;
    }

    private int DataSectionEndIndex()
    {
        // Fast path: entities are almost always appended to the last DATA section, whose ENDSEC
        // sits near the end of the element list. Scanning backwards keeps building a large model
        // linear instead of quadratic.
        for (int i = _elements.Count - 1; i >= 0; i--)
        {
            Part21ElementKind kind = _elements[i].Kind;
            if (kind == Part21ElementKind.SectionEnd)
            {
                for (int j = i - 1; j >= 0; j--)
                {
                    Part21ElementKind before = _elements[j].Kind;
                    if (before == Part21ElementKind.DataStart)
                    {
                        return i;
                    }

                    if (before == Part21ElementKind.SectionEnd || before == Part21ElementKind.HeaderStart)
                    {
                        break;
                    }
                }

                break;
            }
        }

        bool inData = false;
        for (int i = 0; i < _elements.Count; i++)
        {
            if (_elements[i].Kind == Part21ElementKind.DataStart)
            {
                inData = true;
            }
            else if (inData && _elements[i].Kind == Part21ElementKind.SectionEnd)
            {
                return i; // insert before the DATA section's ENDSEC
            }
        }

        // No DATA section terminator found; insert before the end tag, else at the end.
        for (int i = 0; i < _elements.Count; i++)
        {
            if (_elements[i].Kind == Part21ElementKind.EndTag)
            {
                return i;
            }
        }

        return _elements.Count;
    }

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
            if (element.DataEntity is { } entity)
            {
                if (element.SyntheticSeparator is { } separator)
                {
                    // An entity added through the API: write the separator + fresh serialization.
                    writer.Write(separator);
                    writer.Write(entity.RawText);
                    continue;
                }

                if (entity.IsDirty)
                {
                    // A modified original: keep its leading trivia, reformat the entity text.
                    writer.Write(src.Slice(element.RawStart, entity.RawStart - element.RawStart));
                    writer.Write(entity.RawText);
                    continue;
                }
            }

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
