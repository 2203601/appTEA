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
        Asignacion A(string nombre, string nacimiento) =>
            new Asignacion { id = nombre, profiles = new PerfilBasico { name = nombre, birth_date = nacimiento } };

        var orden = ContratoVinculacion.Ordenar(new[] { A("luz", "2019-01-10"), A("Ana", null), new Asignacion { id = "x" } });
        Assert.AreEqual(2, orden.Length);
        Assert.AreEqual("Ana", orden[0].profiles.name);
        Assert.AreEqual("Ana", ContratoVinculacion.TextoPaciente(orden[0].profiles));
        Assert.AreEqual("luz · 7 años", ContratoVinculacion.TextoPaciente(orden[1].profiles, new System.DateTime(2026, 12, 4)));
        Assert.AreEqual(0, ContratoVinculacion.Ordenar(null).Length);
    }

    [Test]
    public void LosPedidosDeLaFamilia()
    {
        Assert.AreEqual("{\"p_profile\":\"p1\"}", ContratoVinculacion.CuerpoGenerar("p1"));
        Assert.AreEqual("{\"p_assignment\":\"a1\"}", ContratoVinculacion.CuerpoRevocar("a1"));
    }

    [Test]
    public void SoloLosVinculosDelPerfilElegido()
    {
        var vinculos = new[]
        {
            new VinculoFamilia { assignment_id = "a1", profile_id = "p1", professional_name = " Ana ", license_number = "MP1" },
            new VinculoFamilia { assignment_id = "a2", profile_id = "p2", professional_name = "Beto", license_number = "MP2" },
        };
        var delPerfil = ContratoVinculacion.DelPerfil(vinculos, "p1");
        Assert.AreEqual(1, delPerfil.Length);
        Assert.AreEqual("Ana · Matrícula MP1", ContratoVinculacion.TextoVinculo(delPerfil[0]));
        Assert.AreEqual(0, ContratoVinculacion.DelPerfil(null, "p1").Length);
        Assert.AreEqual("Profesional · Matrícula -", ContratoVinculacion.TextoVinculo(new VinculoFamilia()));
    }

    [Test]
    public void ElVencimientoSeMuestraEnLaHoraLocal()
    {
        Assert.AreEqual("Vence el 04/12/2026 09:30.",
            ContratoVinculacion.Vencimiento("2026-12-04T12:30:00+00:00", System.TimeZoneInfo.CreateCustomTimeZone("AR", System.TimeSpan.FromHours(-3), "AR", "AR")));
        Assert.AreEqual("Vence en 24 horas.", ContratoVinculacion.Vencimiento("", System.TimeZoneInfo.Utc));
    }

    [Test]
    public void ElPacienteSeMuestraConApellidoYSePagina()
    {
        Assert.AreEqual("Juan Pérez · 7 años",
            ContratoVinculacion.TextoPaciente(new PerfilBasico { name = "Juan", last_name = "Pérez", birth_date = "2019-01-10" },
                new System.DateTime(2026, 12, 4)));
        Assert.AreEqual(1, ContratoVinculacion.PaginasDePacientes(0));
        Assert.AreEqual(1, ContratoVinculacion.PaginasDePacientes(5));
        Assert.AreEqual(2, ContratoVinculacion.PaginasDePacientes(6));
    }
}
