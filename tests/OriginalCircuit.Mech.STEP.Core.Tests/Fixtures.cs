namespace OriginalCircuit.Mech.STEP.Core.Tests;

/// <summary>
/// Helpers for locating the committed STEP fixture files, which are copied next to the
/// test assembly at build time.
/// </summary>
internal static class Fixtures
{
    /// <summary>The three committed round-trip fixtures (BGA part, B-spline connector, DFN assembly).</summary>
    public static readonly string[] All =
    [
        "bga-micron-96ball.step",
        "connector-molex-734150963.step",
        "dfn-assembly-ad-dfn12.step",
    ];

    public static string Dir => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures");

    public static string FullPath(string name) => System.IO.Path.Combine(Dir, name);

    public static byte[] Bytes(string name) => File.ReadAllBytes(FullPath(name));
}
