using AssayLab.Domain.Formulas;

namespace AssayLab.UnitTests.Formulas;

public sealed class FormulaVersionTests
{
    [Fact]
    public void Crear_ConservaDefinicionSinteticaYOrdenDeVariables()
    {
        var formula = Crear();

        Assert.True(formula.EsPrototipo);
        Assert.Equal(EstadoFormula.Borrador, formula.Estado);
        Assert.Equal(["masa_inicial", "masa_final"], formula.Variables.OrderBy(x => x.Orden).Select(x => x.Nombre));
        Assert.All(formula.Variables, x => Assert.False(string.IsNullOrWhiteSpace(x.Etiqueta)));
    }

    [Fact]
    public void Crear_RechazaNombresDuplicadosOInseguros()
    {
        Assert.Throws<ArgumentException>(() => new FormulaVersion(
            Guid.CreateVersion7(), 1, "x", "%", 2,
            [new("x", "X", "g", TipoVariableFormula.Decimal), new("x", "Otra", "g", TipoVariableFormula.Decimal)]));
        Assert.Throws<ArgumentException>(() => new FormulaVersion(
            Guid.CreateVersion7(), 1, "x", "%", 2,
            [new("x.valor", "X", "g", TipoVariableFormula.Decimal)]));
    }

    [Fact]
    public void ActivarYRetirar_RespetaTransicionesYUtc()
    {
        var formula = Crear();
        var activacion = DateTime.SpecifyKind(new DateTime(2026, 10, 20, 18, 0, 0), DateTimeKind.Utc);
        formula.Activar(activacion);
        Assert.Equal(EstadoFormula.Activa, formula.Estado);
        Assert.Equal(activacion, formula.VigenteDesde);
        Assert.Throws<InvalidOperationException>(() => formula.Activar(activacion));

        var retiro = activacion.AddMinutes(10);
        formula.Retirar(retiro);
        Assert.Equal(EstadoFormula.Retirada, formula.Estado);
        Assert.Equal(retiro, formula.VigenteHasta);
    }

    private static FormulaVersion Crear() => new(
        Guid.CreateVersion7(), 1, "(masa_inicial-masa_final)/masa_inicial*100", "%", 2,
        [
            new("masa_inicial", "Masa inicial", "g", TipoVariableFormula.Decimal),
            new("masa_final", "Masa final", "g", TipoVariableFormula.Decimal),
        ]);
}
