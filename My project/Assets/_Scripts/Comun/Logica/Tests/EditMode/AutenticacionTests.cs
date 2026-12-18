using System;
using NUnit.Framework;

public class AutenticacionTests
{
    static readonly DateTime T0 = new DateTime(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc);

    static RespuestaSesion Respuesta() => new RespuestaSesion
    {
        access_token = "acceso", refresh_token = "renovacion", expires_in = 3600,
        user = new UsuarioAuth { id = "u1", email = "padre@prueba.invalid" }
    };

    [TestCase("", "123456")]
    [TestCase("sin-arroba", "123456")]
    [TestCase("a@b", "123456")]
    [TestCase("a@b.com", "")]
    [TestCase("a@b.com", "12345")]
    public void DatosIncompletosNoSeEnvian(string email, string contrasena)
    {
        Assert.IsNotNull(ContratoAuth.ValidarDatos(email, contrasena));
    }

    [Test]
    public void DatosValidosConElLargoMinimo()
    {
        Assert.IsNull(ContratoAuth.ValidarDatos(" a@b.com ", "123456"));
    }

    [Test]
    public void ParaRegistrarseLasContrasenasTienenQueCoincidir()
    {
        Assert.IsNull(ContratoAuth.ValidarRegistro("a@b.com", "123456", "123456"));
        StringAssert.Contains("no coinciden", ContratoAuth.ValidarRegistro("a@b.com", "123456", "123457"));
    }

    [Test]
    public void ElCuerpoDeRegistroEscapaComillasYRecortaEspacios()
    {
        string cuerpo = ContratoAuth.CuerpoRegistro(" a@b.com ", "cla\"ve\\1", " Ana ");

        Assert.AreEqual("{\"email\":\"a@b.com\",\"password\":\"cla\\\"ve\\\\1\",\"data\":{\"name\":\"Ana\"}}", cuerpo);
    }

    [Test]
    public void CreaLaSesionConSuVencimiento()
    {
        SesionUsuario s = ContratoAuth.CrearSesion(Respuesta(), T0);

        Assert.AreEqual("acceso", s.TokenAcceso);
        Assert.AreEqual("u1", s.UsuarioId);
        Assert.AreEqual(T0.AddHours(1), s.VenceEn);
    }

    [Test]
    public void UnRegistroSinConfirmarNoCreaSesion()
    {
        Assert.IsNull(ContratoAuth.CrearSesion(new RespuestaSesion(), T0));
        Assert.IsNull(ContratoAuth.CrearSesion(null, T0));
    }

    [Test]
    public void SeRenuevaUnMinutoAntesDeVencer()
    {
        SesionUsuario s = ContratoAuth.CrearSesion(Respuesta(), T0);

        Assert.IsFalse(s.NecesitaRenovar(T0.AddSeconds(3539)));
        Assert.IsTrue(s.NecesitaRenovar(T0.AddSeconds(3540)));
    }

    [Test]
    public void SinRedLaSesionSeConserva()
    {
        Assert.IsFalse(ContratoAuth.SesionPerdida(0));
        Assert.IsFalse(ContratoAuth.SesionPerdida(500));
        Assert.IsFalse(ContratoAuth.SesionPerdida(429));
        Assert.IsTrue(ContratoAuth.SesionPerdida(400));
        Assert.IsTrue(ContratoAuth.SesionPerdida(401));
    }

    [Test]
    public void LosErroresSeMuestranEnEspanol()
    {
        var credenciales = new RespuestaError { error_code = "invalid_credentials" };

        StringAssert.Contains("no son correctos", ContratoAuth.MensajeDeError(400, credenciales));
        StringAssert.Contains("conexión", ContratoAuth.MensajeDeError(0, null));
        StringAssert.Contains("Esperá", ContratoAuth.MensajeDeError(429, null));
        StringAssert.Contains("No se pudo", ContratoAuth.MensajeDeError(500, new RespuestaError()));
    }

    [TestCase("", "123456", "123456")]
    [TestCase("12345", "123456", "123456")]
    [TestCase("12ab56", "123456", "123456")]
    [TestCase("123456", "12345", "12345")]
    [TestCase("123456", "123456", "654321")]
    public void RecuperacionIncompletaNoSeEnvia(string codigo, string nueva, string repetida)
    {
        Assert.IsNotNull(ContratoAuth.ValidarRecuperacion(codigo, nueva, repetida));
    }

    [Test]
    public void ElCodigoDelCorreoAceptaEspacios()
    {
        Assert.IsNull(ContratoAuth.ValidarRecuperacion(" 123 456 ", "nueva1", "nueva1"));
        StringAssert.Contains("\"token\":\"123456\"", ContratoAuth.CuerpoVerificarRecuperacion("a@b.com", " 123 456 "));
        StringAssert.Contains("\"type\":\"recovery\"", ContratoAuth.CuerpoVerificarRecuperacion("a@b.com", "123456"));
    }

    [Test]
    public void ElCodigoVencidoSeExplica()
    {
        StringAssert.Contains("venció", ContratoAuth.MensajeDeError(403, new RespuestaError { error_code = "otp_expired" }));
        StringAssert.Contains("distinta", ContratoAuth.MensajeDeError(422, new RespuestaError { error_code = "same_password" }));
    }

    [Test]
    public void UnCorreoQueYaTeniaCuentaSeDetectaPorqueVuelveSinIdentidades()
    {
        Assert.IsTrue(ContratoAuth.CorreoYaRegistrado("{\"id\":\"u1\",\"email\":\"a@b.com\",\"identities\":[]}"));
        Assert.IsFalse(ContratoAuth.CorreoYaRegistrado("{\"id\":\"u1\",\"email\":\"a@b.com\",\"identities\":[{\"id\":\"x\"}]}"));
        Assert.IsFalse(ContratoAuth.CorreoYaRegistrado("{\"access_token\":\"t\",\"user\":{\"id\":\"u1\"}}"));
        Assert.IsFalse(ContratoAuth.CorreoYaRegistrado(""));
    }
}
