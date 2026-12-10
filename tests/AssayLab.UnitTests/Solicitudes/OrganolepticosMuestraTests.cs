using AssayLab.Domain.Solicitudes;

namespace AssayLab.UnitTests.Solicitudes;

public sealed class OrganolepticosMuestraTests
{
    [Fact]
    public void Otros_SeNormalizanSeConservanAlOmitirYSePuedenQuitarExplicitamente()
    {
        var muestra = new Muestra(Guid.NewGuid(), new("Producto sintético",
            Organolepticos: new(Color: "Ámbar", Otros: [new(" Consistencia ", " Espesa ")])));
        Assert.Equal(new("Consistencia", "Espesa"), Assert.Single(muestra.OtrosOrganolepticos));
        muestra.Actualizar(new("Producto sintético", Organolepticos: new(Olor: "Característico")));
        Assert.Single(muestra.OtrosOrganolepticos);
        muestra.ActualizarTrazabilidad(new(muestra.Id, Organolepticos: new(Textura: "Blanda")));
        Assert.Single(muestra.OtrosOrganolepticos);
        muestra.ActualizarTrazabilidad(new(muestra.Id, Organolepticos: new(Otros: [])));
        Assert.Empty(muestra.OtrosOrganolepticos);
        Assert.Equal("Ámbar", muestra.Color);
        Assert.Equal("Característico", muestra.Olor);
        Assert.Equal("Blanda", muestra.Textura);
    }

    [Theory]
    [InlineData("", "Espesa")]
    [InlineData(" ", "Espesa")]
    public void Otros_RechazaParametrosVacios(string parametro, string resultado)
    {
        Assert.Throws<ArgumentException>(() => new Muestra(Guid.NewGuid(), new("Producto sintético",
            Organolepticos: new(Otros: [new(parametro, resultado)]))));
    }

    [Fact]
    public void Otros_AdmiteParametrosConocidosSinResultadoPeroNoLosDuplicaConUnValor()
    {
        var muestra = new Muestra(Guid.NewGuid(), new("Producto sintético",
            Organolepticos: new(Otros: [new("Color", ""), new("Consistencia", " ")])));
        Assert.Equal(2, muestra.OtrosOrganolepticos.Count);
        Assert.Null(muestra.Color);
        Assert.Throws<ArgumentException>(() => new Muestra(Guid.NewGuid(), new("Producto sintético",
            Organolepticos: new(Color: "Ámbar", Otros: [new("color", "")]))));
    }

    [Fact]
    public void Otros_RechazaDuplicadosLongitudesExcesivasYMasDeTreintaFilasTotales()
    {
        void Rechazar(IReadOnlyList<OrganolepticoAdicional> otros, string? color = null) =>
            Assert.Throws<ArgumentException>(() => new Muestra(Guid.NewGuid(), new("Producto sintético",
                Organolepticos: new(Color: color, Otros: otros))));
        Rechazar([new("Consistencia", "Espesa"), new(" consistencia ", "Fluida")]);
        Rechazar([new(new string('a', 101), "Espesa")]);
        Rechazar([new("Consistencia", new string('a', 201))]);
        Rechazar([null!]);
        var treinta = Enumerable.Range(1, 30).Select(i => new OrganolepticoAdicional($"Rasgo {i}", "Observado")).ToArray();
        Assert.Equal(30, new Muestra(Guid.NewGuid(), new("Producto sintético",
            Organolepticos: new(Otros: treinta))).OtrosOrganolepticos.Count);
        Rechazar(treinta, "Ámbar");
        Rechazar([.. treinta, new("Rasgo 31", "Observado")]);
    }
}
