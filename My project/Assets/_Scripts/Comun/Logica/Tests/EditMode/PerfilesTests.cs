using NUnit.Framework;

public class PerfilesTests
{
    [TestCase("Ana", "6", "")]
    [TestCase("Ana", "10", "12.345.678")]
    [TestCase(" Ana ", " 8 ", "1234567")]
    public void DatosValidos(string nombre, string edad, string dni)
    {
        Assert.IsNull(ContratoPerfiles.Validar(nombre, edad, dni));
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
        Assert.IsNotNull(ContratoPerfiles.Validar(nombre, edad, dni));
    }

    [Test]
    public void SinDniSeGuardaNull()
    {
        Assert.AreEqual("{\"user_id\":\"u1\",\"name\":\"Ana\",\"age\":8,\"dni\":null}",
            ContratoPerfiles.CuerpoCrear("u1", " Ana ", 8, " "));
    }

    [Test]
    public void LaListaPideSoloLosPerfilesDelAdulto()
    {
        StringAssert.Contains("user_id=eq.u1", ContratoPerfiles.RutaListar("u1"));
    }
}
