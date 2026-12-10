using OriginalCircuit.Mech.STEP.Geometry;
using OriginalCircuit.Mech.STEP.Modeling;

namespace OriginalCircuit.Mech.STEP.Components.Tests;

public sealed class TwoTerminalTests
{
    public static TheoryData<string> Diodes => [.. DiodeTable.Keys];

    private static readonly Dictionary<string, Func<Sod>> DiodeTable = new()
    {
        ["SOD-123"] = Sod.Sod123,
        ["SOD-323"] = Sod.Sod323,
        ["SOD-123F"] = Sod.Sod123F,
        ["SOD-323F"] = Sod.Sod323F,
        ["SOD-523"] = Sod.Sod523,
        ["SMA"] = Sod.Sma,
        ["SMB"] = Sod.Smb,
        ["SMC"] = Sod.Smc,
    };

    [Theory]
    [MemberData(nameof(Diodes))]
    public void Diodes_put_the_cathode_on_the_left_under_a_band(string preset)
    {
        Sod p = DiodeTable[preset]();
        ComponentModel m = Checks.AssertClean(p.Build(), export: preset is "SOD-123" or "SOD-123F" or "SMA");
        Assert.Equal(preset, m.Part.Name);
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("K", m.Pin("1").Function);
        Assert.True(m.Pin("1").Position.X < 0 && m.Pin("2").Position.X > 0);
        Checks.AssertPinAt(m, "1", null, 0);
        Assert.Equal(-m.Pin("2").Position.X, m.Pin("1").Position.X, 9);
        if (p.Form == LeadForm.GullWing)
        {
            Checks.AssertGullWing(m, "2", p.E1.Nominal / 2, p.LeadThickness.Nominal, p.E.Nominal / 2, p.L.Nominal);
        }

        // The band is painted on the top at the cathode end.
        Face band = Assert.Single(m.Body("body").Faces, f => f.Lineage?.Feature == "polarity band" && f.Appearance is not null);
        Assert.True(band.Loops[0].Coedges.Max(c => c.Edge.Start.Point.X) < 0);
    }

    [Fact]
    public void J_bend_leads_fold_under_the_body_for_their_contact_length()
    {
        ComponentModel m = Sod.Sma().Build();

        // The foot's flat underside runs in from the bend at the outer end: L less the bend's
        // outer radius (1.5 c), across b.
        Terminal t = m.Pin("2");
        Assert.Equal((1.00 - 0.30) * 1.40, t.ContactArea, 9);
        Assert.Equal(2.60 - 1.00, t.ContactBounds.Min.X, 9);

        // The lead's outer face is the overall length; the body sits on the folded feet.
        Assert.Equal(2.60, m.Body("pin2").Bounds.Max.X, 9);
        Assert.Equal(0.20, m.Body("body").Bounds.Min.Z, 9);
    }

    [Fact]
    public void Flat_lead_diodes_sit_on_their_leads()
    {
        ComponentModel m = Sod.Sod123F().Build();
        Assert.Equal(0, m.Body("body").Bounds.Min.Z, 12);
        Assert.Equal(0.85, m.Pin("1").ContactBounds.Max.Y - m.Pin("1").ContactBounds.Min.Y, 9);
        Assert.Equal(-1.825, m.Pin("1").ContactBounds.Min.X, 9);
    }

    public static TheoryData<string, CapacitorDielectric> Capacitors => new()
    {
        { "A", CapacitorDielectric.Tantalum },
        { "B", CapacitorDielectric.Tantalum },
        { "C", CapacitorDielectric.Niobium },
        { "D", CapacitorDielectric.Polymer },
        { "E", CapacitorDielectric.Tantalum },
        { "T", CapacitorDielectric.Polymer },
        { "W", CapacitorDielectric.Polymer },
    };

    [Theory]
    [MemberData(nameof(Capacitors))]
    public void Moulded_capacitors_wrap_their_terminations_round_the_ends(string code, CapacitorDielectric dielectric)
    {
        MouldedCapacitor p = MouldedCapacitor.Case(code, dielectric);
        ComponentModel m = Checks.AssertClean(p.Build(), export: code is "B" or "D");
        Checks.AssertFillsEnvelope(m);
        Assert.Equal("+", m.Pin("1").Function);
        Assert.True(m.Pin("1").Position.X < 0);

        // The terminations' outer faces are the overall length; the body fills the rest.
        double l = p.L.Nominal;
        Assert.Equal(l / 2, m.Body("pin2").Bounds.Max.X, 9);
        Assert.Equal((l / 2) - 0.10, m.Body("body").Bounds.Max.X, 9);
        Assert.Equal(p.F.Nominal, m.Body("pin2").Bounds.Size.Y, 9);
        Assert.Contains(m.Report.Assumptions, d => d.Name == "termination thickness");
    }

    [Fact]
    public void Undertab_capacitors_have_plates_under_the_body_only()
    {
        ComponentModel m = Checks.AssertClean(DocumentationExamples.UndertabCapacitor());
        Checks.AssertFillsEnvelope(m);

        // The moulding runs the full length; each plate is F x S from its end, set into the underside.
        Assert.Equal(1.00, m.Body("body").Bounds.Max.X, 9);
        Assert.Equal(0, m.Body("body").Bounds.Min.Z, 9);
        Box3 plate = m.Body("pin2").Bounds;
        Assert.Equal(1.00, plate.Max.X, 9);
        Assert.Equal(1.00 - 0.50, plate.Min.X, 9);
        Assert.Equal(0.05, plate.Max.Z, 9);
        Assert.Equal(0.90 * 0.50, m.Pin("1").ContactArea, 9);
        Assert.Equal("+", m.Pin("1").Function);
        Assert.True(m.Pin("1").Position.X < 0);

        // Standing on the plates instead.
        MouldedCapacitor p = Undertab();
        ComponentModel on = Checks.AssertClean((p with { Standoff = 0.05 }).Build());
        Assert.Equal(0.05, on.Body("body").Bounds.Min.Z, 9);
        Assert.Contains(Checks.AssertClean(p.Build()).Report.Assumptions, d => d.Name == "standoff");

        Assert.Throws<ArgumentException>(() => (p with { Standoff = 0.08 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { S = 1.0 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { F = 1.4 }).Build());
        Assert.Throws<ArgumentException>(() => (MouldedCapacitor.Case("B") with { Standoff = 0 }).Build());
    }

    [Fact]
    public void A_moulded_capacitor_can_have_a_centre_cathode_terminal()
    {
        // A 7343-19 polymer chip with bottom-only plates and a third, centre cathode plate.
        MouldedCapacitor p = new()
        {
            Dielectric = CapacitorDielectric.Polymer, Terminations = CapacitorTerminations.BottomOnly,
            L = 7.3, W = 4.3, H = 1.9, F = 2.4, S = 1.3, CentreTerminalLength = 1.6,
        };
        ComponentModel m = Checks.AssertClean(p.Build());
        Checks.AssertFillsEnvelope(m);
        Assert.Equal(["1", "2", "3"], m.Terminals.Select(t => t.Name));
        Assert.Equal("-", m.Pin("3").Function);
        Checks.AssertPinAt(m, "3", 0, 0);
        Assert.Equal(1.6 * 2.4, m.Pin("3").ContactArea, 9);

        // Flush in the underside: the moulding has a pocket for it, as for the end plates.
        Box3 plate = m.Body("pin3").Bounds;
        Assert.Equal(0, plate.Min.Z, 9);
        Assert.Equal(2.4, plate.Size.Y, 9);
        Assert.True(m.Body("body").Bounds.Min.Z < 1e-9);
        double withCentre = m.Body("body").MassProperties.Volume;
        double without = (p with { CentreTerminalLength = null }).Build().Body("body").MassProperties.Volume;
        Assert.Equal(without - (1.6 * 2.4 * 0.10), withCentre, 6);

        // Off centre, narrower, and under a J-bend part standing on its leads.
        ComponentModel moved = Checks.AssertClean((p with { CentreTerminalOffset = 0.5, CentreTerminalWidth = 1.2 }).Build(), export: false);
        Checks.AssertPinAt(moved, "3", 0.5, 0);
        ComponentModel wrapped = Checks.AssertClean((MouldedCapacitor.Case("V", CapacitorDielectric.Polymer) with { CentreTerminalLength = 1.2 }).Build(), export: false);
        Assert.Equal(0, wrapped.Body("pin3").Bounds.Min.Z, 9);

        // It must clear the end terminals, fit the width, and have a length to go with its width.
        Assert.Throws<ArgumentException>(() => (p with { CentreTerminalLength = 4.6 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { CentreTerminalOffset = 1.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { CentreTerminalWidth = 4.5 }).Build());
        Assert.Throws<ArgumentException>(() => (p with { CentreTerminalLength = null, CentreTerminalWidth = 1.0 }).Build());
    }

    private static MouldedCapacitor Undertab() => new()
    {
        Terminations = CapacitorTerminations.BottomOnly,
        L = 2.00, W = 1.25, H = 0.90, F = 0.90, S = 0.50, TerminationThickness = 0.05,
    };
}
