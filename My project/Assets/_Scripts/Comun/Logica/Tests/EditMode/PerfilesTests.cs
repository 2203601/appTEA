using NUnit.Framework;

public class PerfilesTests
{
    [TestCase("Ana", "6", "")]
    [TestCase("Ana", "10", "12.345.678")]
    [TestCase(" Ana ", " 8 ", "1234567")]
    public void DatosValidos(string nombre, string edad, string dni)
    {
        Assert.IsNull(ContratoPerfiles.Validar(nombre, "Pérez", edad, dni));
    }

    [TestCase("", "8", "")]
    [TestCase("Ana", "5", "")]
    [TestCase("Ana", "11", "")]
    [TestCase("Ana", "ocho", "")]
    [TestCase("Ana", "8", "123456")]
    [TestCase("Ana", "8", "123456789")]
    [TestCase("Ana", "8", "1234567a")]
    public void DatosInvalidos(string nombre, string edad, string dni)
    {
        Assert.IsNotNull(ContratoPerfiles.Validar(nombre, "Pérez", edad, dni));
    }

    [Test]
    public void SinDniSeGuardaNull()
    {
        Assert.AreEqual("{\"user_id\":\"u1\",\"name\":\"Ana\",\"last_name\":\"Pérez\",\"age\":8,\"dni\":null}",
            ContratoPerfiles.CuerpoCrear("u1", " Ana ", " Pérez ", 8, " "));
    }

    [Test]
    public void LaListaPideSoloLosPerfilesDelAdulto()
    {
        StringAssert.Contains("user_id=eq.u1", ContratoPerfiles.RutaListar("u1"));
    }

    [Test]
    public void ElApellidoEsObligatorio()
    {
        Assert.IsNotNull(ContratoPerfiles.Validar("Ana", " ", "8", ""));
        Assert.IsNotNull(ContratoPerfiles.Validar("Ana", new string('a', 41), "8", ""));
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
        Assert.AreEqual("{\"name\":\"Ana\",\"last_name\":\"Pérez\",\"age\":9,\"dni\":\"12345678\"}",
            ContratoPerfiles.CuerpoEditar(" Ana ", " Pérez ", 9, "12.345.678"));
    }

    [Test]
    public void EditarYEliminarApuntanASoloEsePerfil()
    {
        Assert.AreEqual("/rest/v1/profiles?id=eq.p1", ContratoPerfiles.RutaModificar("p1"));
        // Un id raro no puede agregar otros filtros a la ruta
        StringAssert.DoesNotContain("&", ContratoPerfiles.RutaModificar("p1&user_id=eq.u2"));
    }
}
