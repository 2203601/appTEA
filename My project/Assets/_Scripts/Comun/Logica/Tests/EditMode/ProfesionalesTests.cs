using NUnit.Framework;

public class ProfesionalesTests
{
    static string Validar(string nombre = "Ana Prueba", string dni = "30.123.456", string matricula = "MP 1234",
        string especialidad = "Psicología") =>
        ContratoProfesionales.ValidarRegistro("a@b.com", "123456", "123456", nombre, dni, matricula, especialidad);

    [Test]
    public void DatosCompletos()
    {
        Assert.IsNull(Validar());
    }

    [Test]
    public void FaltaAlgunDato()
    {
        Assert.IsNotNull(Validar(nombre: " "));
        Assert.IsNotNull(Validar(dni: ""));
        Assert.IsNotNull(Validar(dni: "123"));
        Assert.IsNotNull(Validar(matricula: ""));
        Assert.IsNotNull(Validar(matricula: new string('1', 21)));
        Assert.IsNotNull(Validar(especialidad: null));
        Assert.IsNotNull(Validar(especialidad: "Astrología"));
    }

    [Test]
    public void ElRegistroMarcaLaCuentaComoProfesional()
    {
        string cuerpo = ContratoProfesionales.CuerpoRegistro("a@b.com", "123456", " Ana ", "30.123.456", " MP1 ", "Psicología");

        StringAssert.Contains("\"account\":\"professional\"", cuerpo);
        StringAssert.Contains("\"dni\":\"30123456\"", cuerpo);
        StringAssert.Contains("\"license\":\"MP1\"", cuerpo);
    }

    [Test]
    public void UnaCuentaDeFamiliaNoSeCompletaComoProfesional()
    {
        Assert.IsFalse(ContratoProfesionales.EsRegistroDeProfesional(null));
        Assert.IsFalse(ContratoProfesionales.EsRegistroDeProfesional(new MetadatosUsuario { name = "Ana" }));
        Assert.IsTrue(ContratoProfesionales.EsRegistroDeProfesional(
            new MetadatosUsuario { account = "professional", dni = "30123456", license = "MP1" }));
    }

    [Test]
    public void ElAltaNoEnviaEstadoDeVerificacion()
    {
        string cuerpo = ContratoProfesionales.CuerpoCrear("u1", new MetadatosUsuario { dni = "30123456", license = "MP1" });

        StringAssert.DoesNotContain("verification_status", cuerpo);
    }

    [TestCase("pending", "Verificación pendiente")]
    [TestCase("verified", "Verificada")]
    [TestCase("rejected", "Rechazada")]
    [TestCase("suspended", "Suspendida")]
    public void NombreDeCadaEstado(string estado, string nombre)
    {
        Assert.AreEqual(nombre, ContratoProfesionales.Estado(estado));
    }
}
