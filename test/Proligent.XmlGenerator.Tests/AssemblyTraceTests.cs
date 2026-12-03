#nullable enable

using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace Proligent.XmlGenerator.Tests;

public class AssemblyTraceTests
{
    private static readonly DateTime T = new(2025, 3, 4, 5, 6, 7, DateTimeKind.Unspecified);
    private const string Guid1 = "11111111-2222-3333-4444-555555555555";

    private static ProductUnit Parent() => new("P-1", "Product/Parent");

    private static ProductUnit Child() => new("C-1", "Product/Child");

    private static ComponentUnitIdentifier Supplier() => new("Acme", "PN-1", "Comp/Name");

    private static XElement Build(AssemblyTrace t) => t.Build();

    [Theory]
    [InlineData(AssemblyAction.ASSEMBLE, "ASSEMBLE")]
    [InlineData(AssemblyAction.DISASSEMBLE, "DISASSEMBLE")]
    [InlineData(AssemblyAction.SET_CURRENT, "SET_CURRENT")]
    public void Actions_Serialize(AssemblyAction action, string expected)
    {
        var e = Build(new AssemblyTrace(Parent(), Child(), action, null, T));
        e.Name.Should().Be(XmlNamespaces.Dw + "AssemblyTrace");
        e.Attribute("Action")!.Value.Should().Be(expected);
        e.Attribute("ActionTime")!.Value.Should().Be(Util.Default.FormatDateTime((DateTime?)T));
        e.Attribute("ChildComponentCount")!.Value.Should().Be("1");
    }

    [Fact]
    public void Parent_And_ReferenceDesignator()
    {
        var e = Build(new AssemblyTrace(Parent(), Child(), AssemblyAction.ASSEMBLE, "R1", T));
        var p = e.Element(XmlNamespaces.Dw + "Parent")!;
        p.Attribute("ProductFullName")!.Value.Should().Be("Product/Parent");
        p.Attribute("ProductUnitIdentifier")!.Value.Should().Be("P-1");
        p.Attribute("ReferenceDesignator")!.Value.Should().Be("R1");

        var none = Build(new AssemblyTrace(Parent(), Child(), AssemblyAction.ASSEMBLE, null, T));
        none.Element(XmlNamespaces.Dw + "Parent")!.Attribute("ReferenceDesignator").Should().BeNull();
    }

    [Fact]
    public void ProductUnit_Child_Has_Single_Branch()
    {
        var e = Build(new AssemblyTrace(Parent(), Child(), AssemblyAction.ASSEMBLE, null, T));
        var pu = e.Element(XmlNamespaces.Dw + "Child")!.Elements().Should().ContainSingle().Subject;
        pu.Name.Should().Be(XmlNamespaces.Dw + "ProductUnitUniqueIdentifier");
        pu.Attribute("ProductFullName")!.Value.Should().Be("Product/Child");
        pu.Attribute("ProductUnitIdentifier")!.Value.Should().Be("C-1");
    }

    [Fact]
    public void Supplier_Child_With_And_Without_Optionals()
    {
        var full = new ComponentUnitIdentifier("Acme", "PN-1", "Comp/Name", "LOT", "SN");
        var e = Build(new AssemblyTrace(Parent(), full, AssemblyAction.DISASSEMBLE, null, T));
        var c = e.Element(XmlNamespaces.Dw + "Child")!.Elements().Should().ContainSingle().Subject;
        c.Name.Should().Be(XmlNamespaces.Dw + "ComponentUnitIdentifier");
        c.Attribute("ManufacturerLot")!.Value.Should().Be("LOT");
        c.Attribute("ManufacturerSerialNumber")!.Value.Should().Be("SN");

        var min = Build(new AssemblyTrace(Parent(), Supplier(), AssemblyAction.DISASSEMBLE, null, T));
        var m = min.Element(XmlNamespaces.Dw + "Child")!.Elements().Single();
        m.Attribute("ManufacturerLot").Should().BeNull();
        m.Attribute("ManufacturerSerialNumber").Should().BeNull();
    }

    [Fact]
    public void Context_Absent_Operation_And_Sequence()
    {
        Build(new AssemblyTrace(Parent(), Child(), AssemblyAction.ASSEMBLE, null, T))
            .Element(XmlNamespaces.Dw + "AssemblyContext").Should().BeNull();

        var op = new OperationRun(station: "Station/A", name: "Op");
        var seq = new SequenceRun(name: "Seq", status: ExecutionStatusKind.PASS);

        var e1 = Build(new AssemblyTrace(Parent(), Child(), AssemblyAction.ASSEMBLE, null, T, op));
        var c1 = e1.Element(XmlNamespaces.Dw + "AssemblyContext")!.Elements().Single();
        c1.Name.Should().Be(XmlNamespaces.Dw + "OperationRun");
        c1.Attribute("Id")!.Value.Should().Be(op.Id);

        var e2 = Build(new AssemblyTrace(Parent(), Child(), AssemblyAction.ASSEMBLE, null, T, seq));
        var c2 = e2.Element(XmlNamespaces.Dw + "AssemblyContext")!.Elements().Single();
        c2.Name.Should().Be(XmlNamespaces.Dw + "SequenceRun");
        c2.Attribute("Id")!.Value.Should().Be(seq.Id);

        var e3 = Build(new AssemblyTrace(Parent(), Child(), AssemblyAction.ASSEMBLE, null, T,
            new AssemblyTraceContext(Guid1, AssemblyTraceContextType.SequenceRun)));
        e3.Descendants(XmlNamespaces.Dw + "SequenceRun").Single().Attribute("Id")!.Value.Should().Be(Guid1);
    }

    [Fact]
    public void Optional_Attributes_Serialized_Or_Omitted()
    {
        var e = Build(new AssemblyTrace(Parent(), Child(), AssemblyAction.ASSEMBLE, null, T,
            failureId: Guid1, stationFullName: "Root/Station", operatorName: "Jane"));
        e.Attribute("FailureId")!.Value.Should().Be(Guid1);
        e.Attribute("StationFullName")!.Value.Should().Be("Root/Station");
        e.Attribute("Operator")!.Value.Should().Be("Jane");

        var n = Build(new AssemblyTrace(Parent(), Child(), AssemblyAction.ASSEMBLE, null, T));
        n.Attribute("FailureId").Should().BeNull();
        n.Attribute("StationFullName").Should().BeNull();
        n.Attribute("Operator").Should().BeNull();
    }

    [Fact]
    public void Warehouse_Exports_Traces_And_Validates()
    {
        var primary = Parent();
        var wh = new DataWareHouse(productUnit: primary, generationTime: T, sourceFingerprint: Guid1);
        var child = Child();
        wh.AddProductUnit(child);

        wh.AddAssemblyTrace(new AssemblyTrace(primary, child, AssemblyAction.ASSEMBLE, "R1", T,
            new AssemblyTraceContext(Guid1, AssemblyTraceContextType.OperationRun), Guid1, "Root/Station", "Jane", 2));
        wh.AddAssemblyTrace(new AssemblyTrace(primary, Supplier(), AssemblyAction.DISASSEMBLE, null, T));
        wh.AddAssemblyTrace(new AssemblyTrace(primary, new ComponentUnitIdentifier("Acme", "PN", "Comp", "L", "S"),
            AssemblyAction.SET_CURRENT, null, T, new AssemblyTraceContext(Guid1, AssemblyTraceContextType.SequenceRun),
            childComponentCount: 0));

        var root = wh.Build();
        root.Elements(XmlNamespaces.Dw + "ProductUnit").Should().HaveCount(2);
        root.Elements(XmlNamespaces.Dw + "AssemblyTrace").Should().HaveCount(3);

        var path = Path.Combine(Path.GetTempPath(), $"asm_{Guid.NewGuid()}.xml");
        try
        {
            File.WriteAllText(path, wh.ToXml());
            XmlValidator.ValidateXml(path);
        }
        finally
        {
            File.Delete(path);
        }
    }
}

