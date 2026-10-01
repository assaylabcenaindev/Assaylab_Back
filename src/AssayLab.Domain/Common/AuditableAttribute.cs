namespace AssayLab.Domain.Common;

/// <summary>Marca una entidad cuyo ciclo de vida debe quedar registrado en auditoría.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true)]
public sealed class AuditableAttribute : Attribute;
