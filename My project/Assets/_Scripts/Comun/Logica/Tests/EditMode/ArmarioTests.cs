using System.Linq;
using NUnit.Framework;

public class ArmarioTests
{
    [Test]
    public void ElSaldoDescuentaLoComprado()
    {
        Assert.AreEqual(10, Armario.Saldo(10, new string[0]));
        Assert.AreEqual(2, Armario.Saldo(10, new[] { "flor", "lentes" }));
        Assert.AreEqual(0, Armario.Saldo(1, new[] { "corona" }));   // nunca queda en negativo
    }

    [Test]
    public void DiceCuantasFaltan()
    {
        Assert.AreEqual(3, Armario.Faltan(Armario.Buscar("lentes"), 2));
        Assert.AreEqual(0, Armario.Faltan(Armario.Buscar("flor"), 3));
        Assert.AreEqual("1 estrella", Armario.Estrellas(1));
        Assert.AreEqual("4 estrellas", Armario.Estrellas(4));
    }

    [Test]
    public void LoCompradoPasaDeLaTiendaAlArmario()
    {
        var comprados = new[] { "corona", "flor", "buzo" };
        CollectionAssert.AreEqual(new[] { "flor", "corona" },
            Armario.Propios(comprados, Armario.Ranura.Cabeza).Select(a => a.Id));
        CollectionAssert.AreEqual(new[] { "buzo" }, Armario.Propios(comprados, Armario.Ranura.Cuerpo).Select(a => a.Id));
        Assert.IsFalse(Armario.EnVenta(comprados, Armario.Ranura.Cabeza).Any(a => a.Id == "flor"));
    }

    [Test]
    public void CadaParteEntraEnUnaPantalla()
    {
        // La grilla es de 3 x 3: no hay páginas
        foreach (Armario.Ranura ranura in System.Enum.GetValues(typeof(Armario.Ranura)))
            Assert.LessOrEqual(Armario.EnVenta(new string[0], ranura).Length, 9);
    }

    [Test]
    public void SeUsaUnoPorParteDelCuerpo()
    {
        var puestos = Armario.Cambiar(new string[0], "flor");
        puestos = Armario.Cambiar(puestos, "bufanda");
        puestos = Armario.Cambiar(puestos, "corona");   // reemplaza a la flor
        CollectionAssert.AreEqual(new[] { "bufanda", "corona" }, puestos);
        CollectionAssert.AreEqual(new[] { "corona" }, Armario.Cambiar(puestos, "bufanda"));   // tocarlo de nuevo lo saca
    }

    [Test]
    public void LeeLaListaGuardada()
    {
        CollectionAssert.AreEqual(new[] { "flor", "lentes" }, Armario.Leer("flor, lentes,flor,algo_viejo,"));
        Assert.AreEqual(0, Armario.Leer(null).Count);
        StringAssert.Contains("\"pet_items\":\"flor,lentes\"", Armario.CuerpoDino(new[] { "flor", "lentes" }, "flor"));
    }

    [Test]
    public void ElColorSeGuardaJuntoConLoPuesto()
    {
        int rosa = 2;
        string guardado = Armario.Apariencia(new[] { "flor" }, rosa);
        Assert.AreEqual("flor,color_rosa", guardado);
        Assert.AreEqual(rosa, Armario.IndiceColor(guardado));
        CollectionAssert.AreEqual(new[] { "flor" }, Armario.Leer(guardado));   // el color no es un accesorio
        Assert.AreEqual("flor", Armario.Apariencia(new[] { "flor" }, 0));
        Assert.AreEqual(0, Armario.IndiceColor(null));
        Assert.AreEqual(0, Armario.IndiceColor("color_que_no_existe"));
    }

    [Test]
    public void ElColorSeGuardaSinPerderLoPuesto()
    {
        // Al elegir color en Personalizar, lo que ya tenía puesto se conserva
        var puestos = Armario.Leer("lentes,color_verde");
        Assert.AreEqual("lentes,color_rosa", Armario.Apariencia(puestos, 2));
        Assert.AreEqual("{\"pet_appearance\":\"lentes,color_rosa\"}", Armario.CuerpoApariencia("lentes,color_rosa"));
        Assert.AreEqual("¡Este es mi color!", Armario.FraseColor(0));
        Assert.AreEqual("¡Mirá, soy rosa!", Armario.FraseColor(2));
    }

    [Test]
    public void ElNombreDelDino()
    {
        Assert.AreEqual("Nube Azul", Armario.LimpiarNombre("  Nube    Azul "));
        Assert.AreEqual("", Armario.LimpiarNombre(null));
        Assert.AreEqual(Armario.LargoDelNombre, Armario.LimpiarNombre(new string('a', 40)).Length);
        Assert.IsNull(Armario.ProblemaDelNombre("Dino-2"));
        Assert.IsNull(Armario.ProblemaDelNombre(""));
        Assert.IsNotNull(Armario.ProblemaDelNombre("Nube <3"));
        Assert.AreEqual("{\"pet_appearance\":\"color_rosa\",\"pet_name\":\"Nube\"}", Armario.CuerpoApariencia("color_rosa", "Nube"));
    }

    [Test]
    public void TodosTienenPrecioEIdDistinto()
    {
        Assert.IsTrue(Armario.Accesorios.All(a => a.Precio > 0));
        Assert.AreEqual(Armario.Accesorios.Length, Armario.Accesorios.Select(a => a.Id).Distinct().Count());
    }
}
