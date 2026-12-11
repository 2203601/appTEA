using System;
using NUnit.Framework;

public class PerfilesTests
{
    static readonly DateTime Hoy = new DateTime(2026, 12, 4);

    [TestCase("Ana", "04/12/2020", "")]              // cumple 6 hoy
    [TestCase("Ana", "5/12/2015", "12.345.678")]     // tiene 10, cumple 11 mañana
    [TestCase(" Ana ", " 15-03-2018 ", "1234567")]
    [TestCase("Ana", "15.03.2018", "")]
    [TestCase("Ana", "15032018", "")]
    public void DatosValidos(string nombre, string nacimiento, string dni)
    {
        Assert.IsNull(ContratoPerfiles.Validar(nombre, "Pérez", nacimiento, dni, Hoy, true));
    }

    [TestCase("", "15/03/2018", "")]
    [TestCase("Ana", "05/12/2020", "")]     // cumple 6 mañana
    [TestCase("Ana", "04/12/2015", "")]     // cumplió 11 hoy
    [TestCase("Ana", "31/02/2018", "")]     // no existe
    [TestCase("Ana", "15/03/18", "")]       // año con dos cifras
    [TestCase("Ana", "ocho", "")]
    [TestCase("Ana", "", "")]
    [TestCase("Ana", "15/03/2018", "123456")]
    [TestCase("Ana", "15/03/2018", "123456789")]
    [TestCase("Ana", "15/03/2018", "1234567a")]
    public void DatosInvalidos(string nombre, string nacimiento, string dni)
    {
        Assert.IsNotNull(ContratoPerfiles.Validar(nombre, "Pérez", nacimiento, dni, Hoy, true));
    }

    [Test]
    public void AlEditarSePuedeTenerMasDeDiezAnios()
    {
        Assert.IsNull(ContratoPerfiles.Validar("Ana", "Pérez", "15/03/2014", "", Hoy, false));
        Assert.IsNotNull(ContratoPerfiles.Validar("Ana", "Pérez", "05/12/2026", "", Hoy, false));   // posterior a hoy
        Assert.IsNotNull(ContratoPerfiles.Validar("Ana", "Pérez", "15/03/1990", "", Hoy, false));
    }

    [Test]
    public void ElSelectorOfreceLosAniosPosibles()
    {
        // Al crear: de 6 a 10 años (quien tiene 10 hoy pudo nacer en 2015)
        CollectionAssert.AreEqual(new[] { 2020, 2019, 2018, 2017, 2016, 2015 }, ContratoPerfiles.AñosParaElegir(Hoy, true));
        int[] alEditar = ContratoPerfiles.AñosParaElegir(Hoy, false);
        Assert.AreEqual(2020, alEditar[0]);
        Assert.AreEqual(2007, alEditar[alEditar.Length - 1]);
        Assert.AreEqual("05/03/2018", ContratoPerfiles.TextoFecha(5, 3, 2018));
    }

    [Test]
    public void LaEdadSeCalculaPorElCumpleanios()
    {
        var nacimiento = new DateTime(2018, 3, 15);
        Assert.AreEqual(7, ContratoPerfiles.Edad(nacimiento, new DateTime(2026, 3, 14)));
        Assert.AreEqual(8, ContratoPerfiles.Edad(nacimiento, new DateTime(2026, 3, 15)));
        Assert.AreEqual(8, ContratoPerfiles.Edad(nacimiento, Hoy));
    }

    [Test]
    public void ElDe29DeFebreroCumpleElUnoDeMarzo()
    {
        var nacimiento = new DateTime(2016, 2, 29);
        Assert.AreEqual(9, ContratoPerfiles.Edad(nacimiento, new DateTime(2026, 2, 28)));
        Assert.AreEqual(10, ContratoPerfiles.Edad(nacimiento, new DateTime(2026, 3, 1)));
        Assert.AreEqual(8, ContratoPerfiles.Edad(nacimiento, new DateTime(2024, 2, 29)));
        Assert.IsNotNull(ContratoPerfiles.LeerFecha("29/02/2016"));
        Assert.IsNull(ContratoPerfiles.LeerFecha("29/02/2017"));
    }

    [Test]
    public void LaFechaDeLaBaseSeMuestraComoDiaMesAnio()
    {
        Assert.AreEqual("15/03/2018", ContratoPerfiles.FechaParaMostrar("2018-03-15"));
        Assert.AreEqual("", ContratoPerfiles.FechaParaMostrar(null));
        Assert.AreEqual(8, ContratoPerfiles.EdadDe("2018-03-15", Hoy));
        Assert.AreEqual(-1, ContratoPerfiles.EdadDe(null, Hoy));
    }

    [Test]
    public void SinDniSeGuardaNull()
    {
        Assert.AreEqual("{\"user_id\":\"u1\",\"name\":\"Ana\",\"last_name\":\"Pérez\",\"birth_date\":\"2018-03-15\",\"dni\":null}",
            ContratoPerfiles.CuerpoCrear("u1", " Ana ", " Pérez ", new DateTime(2018, 3, 15), " "));
    }

    [Test]
    public void LaListaPideSoloLosPerfilesDelAdulto()
    {
        StringAssert.Contains("user_id=eq.u1", ContratoPerfiles.RutaListar("u1"));
    }

    [Test]
    public void ElApellidoEsObligatorio()
    {
        Assert.IsNotNull(ContratoPerfiles.Validar("Ana", " ", "15/03/2018", "", Hoy, true));
        Assert.IsNotNull(ContratoPerfiles.Validar("Ana", new string('a', 41), "15/03/2018", "", Hoy, true));
    }

    [Test]
    public void ElNombreCompleto()
    {
        Assert.AreEqual("Ana Pérez", ContratoPerfiles.NombreCompleto(" Ana ", " Pérez "));
        Assert.AreEqual("Ana", ContratoPerfiles.NombreCompleto("Ana", null));
        StringAssert.Contains("id=eq.p1", ContratoPerfiles.RutaPerfil("p1"));
    }

    [Test]
    public void EditarNoCambiaElDuenoDelPerfil()
    {
        Assert.AreEqual("{\"name\":\"Ana\",\"last_name\":\"Pérez\",\"birth_date\":\"2017-01-05\",\"dni\":\"12345678\"}",
            ContratoPerfiles.CuerpoEditar(" Ana ", " Pérez ", new DateTime(2017, 1, 5), "12.345.678"));
    }

    [Test]
    public void EditarYEliminarApuntanASoloEsePerfil()
    {
        Assert.AreEqual("/rest/v1/profiles?id=eq.p1", ContratoPerfiles.RutaModificar("p1"));
        // Un id raro no puede agregar otros filtros a la ruta
        StringAssert.DoesNotContain("&", ContratoPerfiles.RutaModificar("p1&user_id=eq.u2"));
    }

    [Test]
    public void HayUnMaximoDePerfilesPorCuenta()
    {
        Assert.IsNull(ContratoPerfiles.ValidarCantidad(0));
        Assert.IsNull(ContratoPerfiles.ValidarCantidad(ContratoPerfiles.MaximoPerfiles - 1));
        StringAssert.Contains("máximo", ContratoPerfiles.ValidarCantidad(ContratoPerfiles.MaximoPerfiles));
    }
}
