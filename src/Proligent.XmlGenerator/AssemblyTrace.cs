using System.Xml.Linq;

namespace Proligent.XmlGenerator;

/// <summary>Assembly action recorded by an <see cref="AssemblyTrace"/>.</summary>
public enum AssemblyAction
{
    /// <summary>A child was assembled onto the parent.</summary>
    ASSEMBLE,

    /// <summary>A child was removed from the parent.</summary>
    DISASSEMBLE,

    /// <summary>
    /// An existing assembly was observed and entered into the system. The action time is when it was
    /// identified and entered, not necessarily when it was physically assembled.
    /// </summary>
    SET_CURRENT,
}

/// <summary>Kind of run referenced by an <see cref="AssemblyTraceContext"/>.</summary>
public enum AssemblyTraceContextType
{
    /// <summary>The context is an operation run.</summary>
    OperationRun,
    /// <summary>The context is a sequence run.</summary>
    SequenceRun,
}
/// <summary>Execution context of an assembly trace: one operation run or sequence run reference.</summary>
public sealed class AssemblyTraceContext
{
    /// <summary>Create a context referencing a run by id.</summary>
    public AssemblyTraceContext(string runId, AssemblyTraceContextType type)
    {
        RunId = runId;
        Type = type;
    }
    /// <summary>Referenced run identifier.</summary>
    public string RunId { get; }
    /// <summary>Kind of the referenced run.</summary>
    public AssemblyTraceContextType Type { get; }
    internal XElement Build() =>
        new(
            XmlNamespaces.Dw + "AssemblyContext",
            new XElement(
                XmlNamespaces.Dw + Type.ToString(),
                new XAttribute("Id", RunId)
            )
        );
}
/// <summary>
/// Assembly/disassembly fact mapped to the top-level AssemblyTrace element. Traces are immutable facts in
/// Proligent identified by parent (including reference designator), child, action and action time.
/// </summary>
public sealed class AssemblyTrace : Buildable
{
    /// <summary>Create an assembly trace.</summary>
    public AssemblyTrace(
        ProductUnit parent,
        ComponentUnit child,
        AssemblyAction action,
        string? referenceDesignator,
        DateTime actionTime,
        AssemblyTraceContext? context = null,
        string? failureId = null,
        string? stationFullName = null,
        string? operatorName = null,
        int childComponentCount = 1
    )
    {
        Parent = parent;
        Child = child;
        Action = action;
        ReferenceDesignator = referenceDesignator;
        ActionTime = actionTime;
        Context = context;
        FailureId = failureId;
        StationFullName = stationFullName;
        Operator = operatorName;
        ChildComponentCount = childComponentCount;
    }
    /// <summary>Create an assembly trace linked to an operation run.</summary>
    public AssemblyTrace(
        ProductUnit parent,
        ComponentUnit child,
        AssemblyAction action,
        string? referenceDesignator,
        DateTime actionTime,
        OperationRun operationRun,
        string? failureId = null,
        string? stationFullName = null,
        string? operatorName = null,
        int childComponentCount = 1
    )
        : this(
            parent,
            child,
            action,
            referenceDesignator,
            actionTime,
            new AssemblyTraceContext(operationRun.Id, AssemblyTraceContextType.OperationRun),
            failureId,
            stationFullName,
            operatorName,
            childComponentCount
        ) { }
    /// <summary>Create an assembly trace linked to a sequence run.</summary>
    public AssemblyTrace(
        ProductUnit parent,
        ComponentUnit child,
        AssemblyAction action,
        string? referenceDesignator,
        DateTime actionTime,
        SequenceRun sequenceRun,
        string? failureId = null,
        string? stationFullName = null,
        string? operatorName = null,
        int childComponentCount = 1
    )
        : this(
            parent,
            child,
            action,
            referenceDesignator,
            actionTime,
            new AssemblyTraceContext(sequenceRun.Id, AssemblyTraceContextType.SequenceRun),
            failureId,
            stationFullName,
            operatorName,
            childComponentCount
        ) { }
    /// <summary>Parent product unit.</summary>
    public ProductUnit Parent { get; }
    /// <summary>Child component.</summary>
    public ComponentUnit Child { get; }
    /// <summary>Assembly action.</summary>
    public AssemblyAction Action { get; }
    /// <summary>Optional reference designator, part of the trace identity.</summary>
    public string? ReferenceDesignator { get; }
    /// <summary>Explicit action time. For SET_CURRENT, when the assembly was observed and entered.</summary>
    public DateTime ActionTime { get; }
    /// <summary>Optional execution context.</summary>
    public AssemblyTraceContext? Context { get; }
    /// <summary>Optional failure id.</summary>
    public string? FailureId { get; }
    /// <summary>Optional station full name.</summary>
    public string? StationFullName { get; }
    /// <summary>Optional operator.</summary>
    public string? Operator { get; }
    /// <summary>Number of identical child components (default 1, may be 0).</summary>
    public int ChildComponentCount { get; }
    /// <inheritdoc />
    public override XElement Build(Util? util = null)
    {
        util ??= Util.Default;
        return new XElement(
            XmlNamespaces.Dw + "AssemblyTrace",
            new XAttribute("Action", Action.ToString()),
            new XAttribute("ActionTime", util.FormatDateTime((DateTime?)ActionTime)),
            FailureId == null ? null : new XAttribute("FailureId", FailureId),
            StationFullName == null ? null : new XAttribute("StationFullName", StationFullName),
            Operator == null ? null : new XAttribute("Operator", Operator),
            new XAttribute(
                "ChildComponentCount",
                ChildComponentCount.ToString(System.Globalization.CultureInfo.InvariantCulture)
            ),
            new XElement(
                XmlNamespaces.Dw + "Parent",
                new XAttribute("ProductFullName", Parent.ProductFullName),
                new XAttribute("ProductUnitIdentifier", Parent.ProductUnitIdentifier),
                ReferenceDesignator == null
                    ? null
                    : new XAttribute("ReferenceDesignator", ReferenceDesignator)
            ),
            Child.Build(),
            Context?.Build()
        );
    }
}

