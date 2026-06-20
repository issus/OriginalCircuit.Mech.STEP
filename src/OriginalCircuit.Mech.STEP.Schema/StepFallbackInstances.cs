using OriginalCircuit.Mech.STEP.Core;

namespace OriginalCircuit.Mech.STEP.Schema;

/// <summary>
/// The typed wrapper for an entity whose keyword has no generated class (an entity type not in
/// the schema the model was generated from). Its attributes are still fully available through
/// the backing <see cref="StepInstance.Entity"/>, so nothing is lost.
/// </summary>
public sealed class StepUnknownInstance : StepInstance
{
    internal StepUnknownInstance(StepEntity entity, StepModel model)
        : base(entity, model)
    {
    }
}

/// <summary>
/// The typed wrapper for a complex instance (<c>#id=(A(..)B(..))</c>). The individual records
/// are available via <see cref="StepEntity.Records"/> on <see cref="StepInstance.Entity"/>.
/// </summary>
public sealed class StepComplexInstance : StepInstance
{
    internal StepComplexInstance(StepEntity entity, StepModel model)
        : base(entity, model)
    {
    }

    /// <summary>The simple records that make up this complex instance, in order.</summary>
    public IReadOnlyList<StepSimpleRecord> Records => Entity.Records;

    /// <summary>True if this complex instance contains a record with the given keyword.</summary>
    public bool Has(string keyword)
    {
        foreach (StepSimpleRecord r in Records)
        {
            if (string.Equals(r.Keyword, keyword, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
