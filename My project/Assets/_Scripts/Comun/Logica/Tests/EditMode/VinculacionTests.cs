using NUnit.Framework;

public class VinculacionTests
{
    [Test]
    public void ElCodigoSeNormalizaYSeValida()
    {
        Assert.AreEqual("A1B2C3D4E5", ContratoVinculacion.NormalizarCodigo(" a1b2c-3d4e5 "));
        Assert.IsNull(ContratoVinculacion.ValidarCodigo("a1b2c-3d4e5"));
        Assert.IsNotNull(ContratoVinculacion.ValidarCodigo("A1B2C"));
        Assert.IsNotNull(ContratoVinculacion.ValidarCodigo(""));
        Assert.IsNotNull(ContratoVinculacion.ValidarCodigo(null));
        Assert.AreEqual("{\"p_code\":\"A1B2C3D4E5\"}", ContratoVinculacion.CuerpoCanjear("a1b2c-3d4e5"));
    }

    [Test]
    public void LosMensajesDelCanje()
    {
        StringAssert.Contains("quedó vinculado", ContratoVinculacion.MensajeCanje(new RespuestaCodigo { ok = true }));
        StringAssert.Contains("no es válido", ContratoVinculacion.MensajeCanje(
            new RespuestaCodigo { ok = false, error = "invalid_or_expired_code" }));
        StringAssert.Contains("Demasiados", ContratoVinculacion.MensajeCanje(
            new RespuestaCodigo { ok = false, error = "too_many_attempts" }));
        StringAssert.Contains("verificada", ContratoVinculacion.MensajeCanje(
            new RespuestaCodigo { ok = false, error = "not_verified_professional" }));
        Assert.IsNotNull(ContratoVinculacion.MensajeCanje(null));
    }

    [Test]
    public void ElSaludoYLosDatos()
    {
        Assert.AreEqual("¡Hola, Ana!", ContratoVinculacion.Saludo(" Ana "));
        Assert.AreEqual("¡Hola!", ContratoVinculacion.Saludo(""));
        Assert.AreEqual("Psicología · Matrícula MP1", ContratoVinculacion.Datos("Psicología", "MP1"));
        Assert.AreEqual("Matrícula MP1", ContratoVinculacion.Datos(null, "MP1"));
    }

    [Test]
    public void LosPacientesSeOrdenanPorNombre()
    {
        Asignacion A(string nombre, int edad) =>
            new Asignacion { id = nombre, profiles = new PerfilBasico { name = nombre, age = edad } };

        var orden = ContratoVinculacion.Ordenar(new[] { A("luz", 7), A("Ana", 0), new Asignacion { id = "x" } });
        Assert.AreEqual(2, orden.Length);
        Assert.AreEqual("Ana", orden[0].profiles.name);
        Assert.AreEqual("Ana", ContratoVinculacion.TextoPaciente(orden[0].profiles));
        Assert.AreEqual("luz · 7 años", ContratoVinculacion.TextoPaciente(orden[1].profiles));
        Assert.AreEqual(0, ContratoVinculacion.Ordenar(null).Length);
    }
}
