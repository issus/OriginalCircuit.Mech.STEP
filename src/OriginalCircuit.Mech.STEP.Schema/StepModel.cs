using OriginalCircuit.Mech.STEP.Core;

namespace OriginalCircuit.Mech.STEP.Schema;

/// <summary>
/// A typed, reference-resolving graph over a <see cref="StepFile"/>. It materializes typed
/// <see cref="StepInstance"/> wrappers on demand (cached by id) and resolves <c>#id</c>
/// references to those wrappers. It is a read-only view: the underlying <see cref="StepFile"/>
/// remains the authority for serialization, so round-tripping is unaffected.
/// </summary>
public sealed class StepModel
{
    private readonly Dictionary<long, StepInstance> _cache = new();

    /// <summary>Creates a typed model over a parsed file.</summary>
    public StepModel(StepFile file) => File = file ?? throw new ArgumentNullException(nameof(file));

    /// <summary>The underlying lossless file.</summary>
    public StepFile File { get; }

    /// <summary>The file header.</summary>
    public StepHeader Header => File.Header;

    /// <summary>Loads a file from disk and wraps it in a typed model.</summary>
    public static StepModel Load(string path) => new(StepFile.Load(path));

    /// <summary>Parses a file from text and wraps it in a typed model.</summary>
    public static StepModel Parse(string text) => new(StepFile.Parse(text));

    /// <summary>Resolves an id to its typed instance, or null if no such instance exists.</summary>
    public StepInstance? Resolve(long id)
    {
        if (_cache.TryGetValue(id, out StepInstance? cached))
        {
            return cached;
        }

        StepEntity? entity = File.GetEntity(id);
        if (entity is null)
        {
            return null;
        }

        StepInstance created = Create(entity);
        _cache[id] = created;
        return created;
    }

    /// <summary>Resolves an id to a typed instance of the requested type, or null.</summary>
    public T? Resolve<T>(long id)
        where T : StepInstance => Resolve(id) as T;

    /// <summary>All instances, materialized in file order.</summary>
    public IEnumerable<StepInstance> Instances
    {
        get
        {
            foreach (StepEntity e in File.Entities)
            {
                StepInstance? inst = Resolve(e.Id);
                if (inst is not null)
                {
                    yield return inst;
                }
            }
        }
    }

    /// <summary>All instances assignable to <typeparamref name="T"/> (e.g. all curves).</summary>
    public IEnumerable<T> OfType<T>()
        where T : StepInstance => Instances.OfType<T>();

    private StepInstance Create(StepEntity entity)
    {
        if (entity.IsComplex)
        {
            return new StepComplexInstance(entity, this);
        }

        return SchemaRegistry.Factories.TryGetValue(entity.Keyword, out Func<StepEntity, StepModel, StepInstance>? factory)
            ? factory(entity, this)
            : new StepUnknownInstance(entity, this);
    }
}
