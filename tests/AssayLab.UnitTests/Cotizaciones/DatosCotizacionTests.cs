using AssayLab.Domain.Cotizaciones;
using AssayLab.Domain.Formulas;

namespace AssayLab.UnitTests.Cotizaciones;

public sealed class DatosCotizacionTests
{
    [Fact]
    public void Datos_OmiteVaciosYNormalizaContacto()
    {
        var d = new DatosDocumentoCotizacion("  Empresa sintética  ", "  Persona de prueba ", "prueba@example.test",
            "  0000  ", " ", "", null, "60 días").Normalizar();
        Assert.Equal("Empresa sintética", d.Titulo);
        Assert.Null(d.Introduccion);
        Assert.Null(d.Nota);
        Assert.Equal("0000", d.Telefono);
    }

    [Theory]
    [InlineData("")]
    [InlineData("correo-invalido")]
    [InlineData("Persona <prueba@example.test>")]
    public void Datos_RechazaCorreoInvalidoOTituloVacio(string email)
    {
        var d = new DatosDocumentoCotizacion(email.Length == 0 ? "" : "Empresa", null, email, null);
        Assert.Throws<ArgumentException>(() => d.Normalizar());
    }

    [Fact]
    public void Datos_EmitidosSonInmutablesYNuevaVersionConservaOrigen()
    {
        var c = CotizacionPrueba();
        var fecha = new DateTime(2026, 12, 6, 3, 0, 0, DateTimeKind.Utc);
        c.CompletarDatos(new("Empresa sintética", null, null, null, Nota: "Nota de prueba"), "4474-00-FQ1", fecha);
        c.Emitir("clave-1", Guid.NewGuid(), fecha);
        var antes = c.DatosDocumentoJson;
        Assert.Throws<InvalidOperationException>(() => c.CompletarDatos(new("Cambio", null, null, null), "4474-00-FQ1", fecha));
        var nueva = Cotizacion.CrearNuevaVersion(c, 2, "Corrección documental", "clave-2");
        nueva.CompletarDatos(new("Nuevo título", null, null, null), "4474-00-FQ1", fecha.AddMinutes(1));
        Assert.Equal(antes, c.DatosDocumentoJson);
        Assert.Equal("4474-00-FQ1", nueva.NumeroDocumento);
        Assert.Equal("Nuevo título", nueva.DatosDocumento!.Titulo);
    }

    [Fact]
    public void Lineas_ConservanFormulaLimiteYServicioComercialEnRecotizacion()
    {
        var f = Guid.NewGuid();
        var c = new Cotizacion(Guid.NewGuid(), "2026-00001", 1,
            new("0999999999001", "Sintético", null, null, null, null),
            [new(Guid.NewGuid(), "TN", "Tabla Nutricional", "Cálculo según Norma INEN 1334-2", "",
                1, 5, f, null, true, "ANÁLISIS PARA TABLA NUTRICIONAL")], porcentajeImpuesto: 15);
        Assert.Equal(5.75m, c.Total);
        c.Emitir("v1", Guid.NewGuid(), DateTime.UtcNow);
        var n = Cotizacion.CrearNuevaVersion(c, 2, "Verificación", "v2");
        var l = Assert.Single(n.Lineas);
        Assert.True(l.SoloCotizacion);
        Assert.Equal(f, l.FormulaVersionId);
        Assert.Null(l.LimiteCuantificacion);
        Assert.Equal("Cálculo según Norma INEN 1334-2", l.MetodoNorma);
    }

    [Fact]
    public void Formula_DocumentaMetodoObligatorioYLimiteOpcional()
    {
        var f = FormulaVersion.CrearResultadoDirecto(Guid.NewGuid(), 1, "%", DateTime.UtcNow);
        Assert.Throws<ArgumentException>(() => f.Documentar(" ", null));
        f.Documentar("  Método oficial de prueba ", " ");
        Assert.Equal("Método oficial de prueba", f.MetodoNorma);
        Assert.Null(f.LimiteCuantificacion);
    }

    [Fact]
    public void Formula_ServicioComercialNoNecesitaUnidad()
    {
        var f = FormulaVersion.CrearResultadoDirecto(Guid.NewGuid(), 1, "N/A", DateTime.UtcNow);
        f.Documentar("Cálculo según Norma INEN 1334-2", null, true);
        Assert.True(f.SoloCotizacion);
        Assert.Equal("", f.UnidadResultado);
        Assert.True(f.EsResultadoDirecto());
    }

    [Fact]
    public void Formula_CalculoTecnicoNoSeConvierteEnServicioComercial()
    {
        var f = new FormulaVersion(Guid.NewGuid(), 1, "x*2", "%", 2,
            [new("x", "Entrada", "%", TipoVariableFormula.Decimal)]);
        Assert.Throws<ArgumentException>(() => f.Documentar("Método", null, true));
    }

    [Fact]
    public void RevisionDocumental_CopiaDefinicionYCasoSinCambiarFormulaDeOrigen()
    {
        var ahora = DateTime.UtcNow;
        var responsable = Guid.NewGuid();
        var fuente = new FormulaVersion(Guid.NewGuid(), 1, "x*2", "%", 2,
            [new("x", "Entrada", "%", TipoVariableFormula.Decimal)], nombre: "Ensayo sintético");
        fuente.CasosPrueba.Add(new CasoPruebaFormula(fuente.Id, "Caso sintético", "{\"x\":\"3\"}", 6, 0));
        fuente.Validar(ahora); fuente.Aprobar(responsable, ahora); fuente.Activar(ahora);
        var nueva = FormulaVersion.CrearRevisionDocumental(fuente, 2, "Ensayo sintético", "Método de la fuente",
            responsable, ahora.AddMinutes(1));
        Assert.Null(fuente.MetodoNorma);
        Assert.Equal(EstadoFormula.Activa, fuente.Estado);
        Assert.Equal(fuente.Expresion, nueva.Expresion);
        Assert.Equal(fuente.UnidadResultado, nueva.UnidadResultado);
        Assert.Equal(fuente.CasosPrueba.Single().ValoresJson, nueva.CasosPrueba.Single().ValoresJson);
        Assert.NotEqual(fuente.CasosPrueba.Single().Id, nueva.CasosPrueba.Single().Id);
        Assert.Equal(EstadoFormula.Activa, nueva.Estado);
        Assert.Equal("Método de la fuente", nueva.MetodoNorma);
    }

    [Fact]
    public void RevisionDocumental_NoPublicaOrigenSinValidar()
    {
        var f = new FormulaVersion(Guid.NewGuid(), 1, "x*2", "%", 2,
            [new("x", "Entrada", "%", TipoVariableFormula.Decimal)]);
        Assert.Throws<InvalidOperationException>(() => FormulaVersion.CrearRevisionDocumental(f, 2, "Prueba",
            "Método", Guid.NewGuid(), DateTime.UtcNow));
    }

    private static Cotizacion CotizacionPrueba() => new(Guid.NewGuid(), "2026-00001", 1,
        new("0999999999001", "Sintético", null, null, null, null),
        [new(Guid.NewGuid(), "PRUEBA", "Análisis sintético", "Método sintético", "%", 1, 9)]);
}
