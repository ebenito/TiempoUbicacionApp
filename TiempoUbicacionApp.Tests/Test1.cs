using TiempoUbicacionApp.Core;

namespace TiempoUbicacionApp.Tests;

[TestClass]
public sealed class CoordinadasPruebas
{
    [TestMethod]
    [DataRow("41.092500 N", 41.0925)]
    [DataRow("41°05'35\" N", 41.09305555555556)]
    [DataRow("40.51.33 N", 40.85916666666667)]
    [DataRow("2.12.32 O", -2.208888888888889)]
    public void TryParseCoordinate_InterpretaFormatosEsperados(string entrada, double esperado)
    {
        var valido = Coordinates.TryParseCoordinate(entrada, out var valor);

        Assert.IsTrue(valido);
        Assert.AreEqual(esperado, valor, 0.000001);
    }

    [TestMethod]
    public void DecimalToDms_ConvierteLongitudNegativaAOeste()
    {
        var valor = Coordinates.DecimalToDms(-2.196667, isLatitude: false);

        Assert.AreEqual("2°11'48\" O", valor);
    }

    [TestMethod]
    public void GetGoogleMapsUrl_RechazaCoordenadasInvalidas()
    {
        var url = Coordinates.GetGoogleMapsUrl("no hay", "-2.196667");

        Assert.IsNull(url);
    }

    [TestMethod]
    public void GetGoogleMapsUrl_UsaPuntoDecimalInvariant()
    {
        var url = Coordinates.GetGoogleMapsUrl("40.859167", "-2.196667", 15, isEmbedded: true);

        Assert.IsNotNull(url);
        Assert.IsTrue(url!.Contains("q=40.859167,-2.196667"));
    }
}
