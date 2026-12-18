using NUnit.Framework;

public class BiometriaTests
{
    [Test]
    public void SoloSeAbreUnaDireccionSeguraDeDidit()
    {
        Assert.IsTrue(ContratoBiometria.EsDireccionDeDidit("https://verify.didit.me/session/abc"));
        Assert.IsTrue(ContratoBiometria.EsDireccionDeDidit("https://didit.me/x"));
        Assert.IsFalse(ContratoBiometria.EsDireccionDeDidit("http://verify.didit.me/session/abc"));
        Assert.IsFalse(ContratoBiometria.EsDireccionDeDidit("https://didit.me.malo.com/x"));
        Assert.IsFalse(ContratoBiometria.EsDireccionDeDidit("https://notdidit.me/x"));
        Assert.IsFalse(ContratoBiometria.EsDireccionDeDidit("javascript:alert(1)"));
        Assert.IsFalse(ContratoBiometria.EsDireccionDeDidit(""));
        Assert.IsFalse(ContratoBiometria.EsDireccionDeDidit(null));
    }

    [Test]
    public void ElPedidoLlevaElConsentimientoYLaRutaNoTieneClaves()
    {
        StringAssert.Contains("\"consent\":true", ContratoBiometria.CuerpoCrearSesion);
        StringAssert.StartsWith("/functions/v1/", ContratoBiometria.RutaCrearSesion);
        StringAssert.DoesNotContain("key", ContratoBiometria.RutaCrearSesion.ToLowerInvariant());
        StringAssert.Contains("professional_id=eq.p1", ContratoBiometria.RutaMiVerificacion("p1"));
        StringAssert.Contains("biometrica", ContratoBiometria.RutaMiVerificacion("p1"));
    }

    [Test]
    public void ElConsentimientoDiceQueNoSeGuardanFotosYQueEsNecesario()
    {
        StringAssert.Contains("no guarda ninguna foto", ContratoBiometria.Consentimiento);
        StringAssert.Contains("necesario", ContratoBiometria.Consentimiento);
    }

    [Test]
    public void ElProfesionalVeSuEstadoSinConfundirloConLaCuentaVerificada()
    {
        StringAssert.Contains("sin verificar", ContratoBiometria.TextoEstado(null));
        StringAssert.Contains("Falta que se confirme tu matrícula",
            ContratoBiometria.TextoEstado(new EstadoDeIdentidad { identity_result = "aprobado" }));
        StringAssert.Contains("de nuevo", ContratoBiometria.TextoEstado(new EstadoDeIdentidad { identity_result = "rechazado" }));
        StringAssert.Contains("en revisión", ContratoBiometria.TextoEstado(new EstadoDeIdentidad { identity_result = "dudoso" }));
        StringAssert.Contains("en curso", ContratoBiometria.TextoEstado(new EstadoDeIdentidad { provider_status = "In Progress" }));
        StringAssert.Contains("(prueba)", ContratoBiometria.TextoEstado(new EstadoDeIdentidad { identity_result = "aprobado", es_prueba = true }));
    }

    [Test]
    public void ElBotonSoloApareceSiNoHayUnResultadoEsperandoRevision()
    {
        Assert.IsTrue(ContratoBiometria.PuedeIniciar(null));
        Assert.IsTrue(ContratoBiometria.PuedeIniciar(new EstadoDeIdentidad { provider_status = "In Progress" }));
        Assert.IsTrue(ContratoBiometria.PuedeIniciar(new EstadoDeIdentidad { identity_result = "rechazado" }));
        Assert.IsFalse(ContratoBiometria.PuedeIniciar(new EstadoDeIdentidad { identity_result = "aprobado" }));
        Assert.IsFalse(ContratoBiometria.PuedeIniciar(new EstadoDeIdentidad { identity_result = "dudoso" }));
        Assert.AreEqual("Verificar mi identidad", ContratoBiometria.TextoBoton(null));
        Assert.AreEqual("Intentar de nuevo", ContratoBiometria.TextoBoton(new EstadoDeIdentidad { identity_result = "rechazado" }));
        Assert.AreEqual("Intentar de nuevo", ContratoBiometria.TextoBoton(new EstadoDeIdentidad { provider_status = "Abandoned" }));
    }

    [Test]
    public void ElAdministradorVeElResultadoYSiElDniCoincide()
    {
        var r = new RevisionDeIdentidad { method = "biometrica", identity_result = "aprobado", dni_coincide = "coincide" };
        StringAssert.Contains("aprobada", ContratoBiometria.TextoParaAdministrador(r));
        StringAssert.Contains("el DNI coincide", ContratoBiometria.TextoParaAdministrador(r));
        r.dni_coincide = "no_coincide";
        StringAssert.Contains("NO es el mismo DNI", ContratoBiometria.TextoParaAdministrador(r));
        r.es_prueba = true;
        StringAssert.Contains("PRUEBA", ContratoBiometria.TextoParaAdministrador(r));
        StringAssert.Contains("sin verificación biométrica", ContratoBiometria.TextoParaAdministrador(null));
        StringAssert.Contains("sin verificación biométrica", ContratoBiometria.TextoParaAdministrador(new RevisionDeIdentidad { method = "manual" }));
    }

    [Test]
    public void LosErroresSonSuavesYSeEntienden()
    {
        StringAssert.Contains("conexión", ContratoBiometria.MensajeDeError(0, null));
        StringAssert.Contains("mañana", ContratoBiometria.MensajeDeError(429, "demasiados_intentos"));
        StringAssert.Contains("Actualizar", ContratoBiometria.MensajeDeError(409, "ya_resuelta"));
        StringAssert.Contains("más tarde", ContratoBiometria.MensajeDeError(500, "guardado"));
    }

    [Test]
    public void SinResultadoDeDiditElAdministradorNoPuedeResolver()
    {
        Solicitud sin = new Solicitud { verification_status = "pending" };
        Assert.IsFalse(ContratoAdministracion.IdentidadConfirmada(sin));
        Assert.IsFalse(ContratoAdministracion.PuedeAprobar(sin));

        Solicitud enCurso = new Solicitud { verification_status = "pending", identity_verifications = new[] { new RevisionDeIdentidad { method = "biometrica", provider_status = "In Progress" } } };
        Assert.IsFalse(ContratoAdministracion.IdentidadConfirmada(enCurso));
        StringAssert.Contains("primero tiene que verificarla", ContratoAdministracion.TextoEstado(enCurso));

        Solicitud manual = new Solicitud { verification_status = "pending", identity_verifications = new[] { new RevisionDeIdentidad { method = "manual", identity_result = "aprobado" } } };
        Assert.IsFalse(ContratoAdministracion.IdentidadConfirmada(manual));
    }

    [Test]
    public void ConResultadoDeDiditSePuedeResolverYUnRechazoSoloSePuedeRechazar()
    {
        Solicitud ok = new Solicitud { verification_status = "pending", identity_verifications = new[] { new RevisionDeIdentidad { method = "biometrica", identity_result = "aprobado" } } };
        Assert.IsTrue(ContratoAdministracion.IdentidadConfirmada(ok));
        Assert.IsTrue(ContratoAdministracion.PuedeAprobar(ok));

        Solicitud dudosa = new Solicitud { verification_status = "pending", identity_verifications = new[] { new RevisionDeIdentidad { method = "biometrica", identity_result = "dudoso" } } };
        Assert.IsTrue(ContratoAdministracion.PuedeAprobar(dudosa));

        Solicitud no = new Solicitud { verification_status = "pending", identity_verifications = new[] { new RevisionDeIdentidad { method = "biometrica", identity_result = "rechazado" } } };
        Assert.IsTrue(ContratoAdministracion.IdentidadConfirmada(no));
        Assert.IsFalse(ContratoAdministracion.PuedeAprobar(no));
    }

    [Test]
    public void SiNoEsElMismoDniNoSePuedeAprobarYSeAvisa()
    {
        Solicitud otro = new Solicitud { verification_status = "pending", identity_verifications = new[] { new RevisionDeIdentidad { method = "biometrica", identity_result = "aprobado", dni_coincide = "no_coincide" } } };
        Assert.IsTrue(ContratoAdministracion.IdentidadConfirmada(otro));
        Assert.IsFalse(ContratoAdministracion.PuedeAprobar(otro));
        StringAssert.Contains("No es el mismo DNI", ContratoAdministracion.TextoEstado(otro));

        var estado = new EstadoDeIdentidad { identity_result = "aprobado", dni_coincide = "no_coincide" };
        StringAssert.Contains("no es el mismo DNI", ContratoBiometria.TextoEstado(estado));
        Assert.IsTrue(ContratoBiometria.PuedeIniciar(estado));
    }
}
