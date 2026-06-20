using OriginalCircuit.Mech.STEP.Core;

namespace OriginalCircuit.Mech.STEP.Schema;

/// <summary>
/// Maps Part 21 type keywords to factories for their generated typed classes. The mapping
/// itself is emitted by the SchemaGen tool into the generated partial (see Generated/). This
/// hand-written part declares the hook so the project compiles even if generation has not run
/// yet (in that case every instance resolves to <see cref="StepUnknownInstance"/>).
/// </summary>
internal static partial class SchemaRegistry
{
    private static Dictionary<string, Func<StepEntity, StepModel, StepInstance>>? _factories;

    public static Dictionary<string, Func<StepEntity, StepModel, StepInstance>> Factories =>
        _factories ??= Build();

    private static Dictionary<string, Func<StepEntity, StepModel, StepInstance>> Build()
    {
        var map = new Dictionary<string, Func<StepEntity, StepModel, StepInstance>>(StringComparer.Ordinal);
        RegisterAll(map);
        return map;
    }

    /// <summary>Implemented by the generated partial; a no-op until generation has run.</summary>
    static partial void RegisterAll(Dictionary<string, Func<StepEntity, StepModel, StepInstance>> map);
}
