using NUnit.Framework;

public class CieloTests
{
    static string De(string imagen, string objeto, int lugar = 0) => Cielo.Para(imagen, objeto, lugar)?.Nombre;

    [Test]
    public void CadaBotonVerdeTomaElColorDeLoQueHace()
    {
        Assert.AreEqual("principal", De("botones2_verde", "BotonIngresar"));
        Assert.AreEqual("secundario", De("botones2_verde", "BotonVolver"));
        Assert.AreEqual("secundario", De("botones2_verde", "AnteriorFondo"));
        Assert.AreEqual("campo", De("botones2_verde", "Email"));
        Assert.AreEqual("campo", De("botones2_verde", "' Contrasena'"));
        Assert.AreEqual("campo", De("botones2_verde", "MotivoInput"));
    }

    [Test]
    public void LasFilasAlternanCelesteAmarilloYVerde()
    {
        Assert.AreEqual("fila 1", De("botones2_verde", "Fila1", 0));
        Assert.AreEqual("fila 2", De("botones2_verde", "Fila2", 1));
        Assert.AreEqual("fila 3", De("botones2_verde", "Fila3", 2));
        Assert.IsNull(De("botones2_verde", "Plantilla(Clone)", 3));   // el color de cada niño no cambia
    }

    [Test]
    public void CadaColorElegidoTieneSuPropiaCombinacion()
    {
        foreach (var fondo in Apariencia.Fondos)
        {
            Cielo.Color boton = Cielo.Para("botones2_verde", "BotonIngresar", 0, fondo.Id);
            Assert.AreEqual(fondo.Id, boton.Gama);
            var filas = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < 3; i++)
            {
                Cielo.Color fila = Cielo.Para("botones2_verde", "Fila", i, fondo.Id);
                filas.Add(fila.R * 65536 + fila.G * 256 + fila.B);
            }
            Assert.AreEqual(3, filas.Count, "tres tonos distintos en " + fondo.Id);
        }
        Assert.AreEqual(Apariencia.Original, Cielo.Para("panel_ventana", "Panel", 0, "no existe").Gama);
    }

    [Test]
    public void ElPaisajeGrisDelMenuTomaColorSoloConOriginal()
    {
        Assert.Greater(Cielo.Para("fondomemocard", "Fondo", 0).Paisaje, 0);
        Assert.IsNull(Cielo.Para("fondomemocard", "Fondo", 0, "rosa"));
        Assert.AreEqual("rosa", Cielo.Para("fondomemomenu", "Fondo", 0, "rosa").Gama);
    }

    [Test]
    public void LosFondosYPanelesTienenSuColorYLoDemasNoSeToca()
    {
        Assert.AreEqual("fondo", De("fondoiniciarsesion", "Fondo"));
        Assert.AreEqual("tarjeta", De("panel_profesional", "Panel"));
        Assert.AreEqual("cinta", De("cinta_profesional", "Cinta"));
        Assert.AreEqual("renglon 2", De("fila_agua", "Paciente1"));
        Assert.IsNull(De("botones2_azul", "BotonCrear"));
        Assert.IsNull(De("fondoinicio", "Fondo"));
        Assert.IsNull(De("", "Texto"));
    }
}
