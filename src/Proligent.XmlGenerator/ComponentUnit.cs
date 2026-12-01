using System.Xml.Linq;

namespace Proligent.XmlGenerator;

/// <summary>Supplier component identification (ComponentUnitIdentifier element).</summary>
public sealed class ComponentUnitIdentifier : Buildable
{
    /// <summary>Create a component unit identifier.</summary>
    public ComponentUnitIdentifier(
        string manufacturer,
        string manufacturerPartNumber,
        string componentFullName,
        string? manufacturerLot = null,
        string? manufacturerSerialNumber = null
    )
    {
        Manufacturer = manufacturer;
        ManufacturerPartNumber = manufacturerPartNumber;
        ComponentFullName = componentFullName;
        ManufacturerLot = manufacturerLot;
        ManufacturerSerialNumber = manufacturerSerialNumber;
    }

    /// <summary>Original manufacturer.</summary>
    public string Manufacturer { get; }

    /// <summary>Manufacturer part number.</summary>
    public string ManufacturerPartNumber { get; }

    /// <summary>Component full name.</summary>
    public string ComponentFullName { get; }

    /// <summary>Optional manufacturer lot.</summary>
    public string? ManufacturerLot { get; }

    /// <summary>Optional manufacturer serial number.</summary>
    public string? ManufacturerSerialNumber { get; }

    /// <inheritdoc />
    public override XElement Build(Util? util = null)
    {
        return new XElement(
            XmlNamespaces.Dw + "ComponentUnitIdentifier",
            new XAttribute("Manufacturer", Manufacturer),
            new XAttribute("ManufacturerPartNumber", ManufacturerPartNumber),
            string.IsNullOrWhiteSpace(ManufacturerLot)
                ? null
                : new XAttribute("ManufacturerLot", ManufacturerLot),
            string.IsNullOrWhiteSpace(ManufacturerSerialNumber)
                ? null
                : new XAttribute("ManufacturerSerialNumber", ManufacturerSerialNumber),
            new XAttribute("ComponentFullName", ComponentFullName)
        );
    }
}

/// <summary>
/// Child component of an assembly trace (ComponentUnitReferenceType): either a <see cref="ProductUnit"/>
/// or a <see cref="ComponentUnitIdentifier"/>.
/// </summary>
public sealed class ComponentUnit
{
    /// <summary>Create a component that is a product unit.</summary>
    public ComponentUnit(ProductUnit productUnit)
    {
        ProductUnit = productUnit;
    }

    /// <summary>Create a component identified as a supplier component.</summary>
    public ComponentUnit(ComponentUnitIdentifier componentUnitIdentifier)
    {
        ComponentUnitIdentifier = componentUnitIdentifier;
    }

    /// <summary>Product unit, when the component is a product unit.</summary>
    public ProductUnit? ProductUnit { get; }

    /// <summary>Supplier component identifier, when the component is not a product unit.</summary>
    public ComponentUnitIdentifier? ComponentUnitIdentifier { get; }

    /// <summary>A product unit can be used directly as a component.</summary>
    public static implicit operator ComponentUnit(ProductUnit productUnit) => new(productUnit);

    /// <summary>A component unit identifier can be used directly as a component.</summary>
    public static implicit operator ComponentUnit(ComponentUnitIdentifier identifier) =>
        new(identifier);

    internal XElement Build(Util? util = null) =>
        new(
            XmlNamespaces.Dw + "Child",
            ProductUnit != null
                ? new XElement(
                    XmlNamespaces.Dw + "ProductUnitUniqueIdentifier",
                    new XAttribute("ProductFullName", ProductUnit.ProductFullName),
                    new XAttribute("ProductUnitIdentifier", ProductUnit.ProductUnitIdentifier)
                )
                : ComponentUnitIdentifier!.Build(util)
        );
}

