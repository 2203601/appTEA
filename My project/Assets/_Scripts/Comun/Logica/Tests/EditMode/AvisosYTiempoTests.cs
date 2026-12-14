using System;
using NUnit.Framework;

public class AvisosYTiempoTests
{
    [Test]
    public void ElAvisoNombraAlNino()
    {
        var aviso = new Aviso
        {
            message = "Ana quedo vinculado al perfil.",
            professional_assignments = new AvisoVinculo { profiles = new AvisoPerfil { name = "Sofi" } },
        };
        Assert.AreEqual("Ana quedó vinculado al perfil de Sofi.", AvisosDeVinculacion.Texto(aviso));
        aviso.professional_assignments = null;
        Assert.AreEqual("Ana quedó vinculado al perfil.", AvisosDeVinculacion.Texto(aviso));
    }

    [Test]
    public void SeMarcanComoLeidosSoloLosMostrados()
    {
        string ruta = AvisosDeVinculacion.RutaMarcarLeidos(new[] { new Aviso { id = "a" }, new Aviso { id = "b" } });
        Assert.AreEqual("/rest/v1/notifications?id=in.(a,b)", ruta);
    }

    [Test]
    public void SeSumaLoJugadoEnTodasLasTablets()
    {
        var partidas = new[]
        {
            new Participacion { game_sessions = new DatosSesion { duration_sec = 120 } },
            new Participacion { game_sessions = new DatosSesion { duration_sec = 45 } },
        };
        Assert.AreEqual(165, LimiteDeTiempo.SumarDuraciones(partidas));
        Assert.AreEqual(0, LimiteDeTiempo.SumarDuraciones(null));
    }

    [Test]
    public void LaEvolucionPuedeCortarEnUnaFecha()
    {
        var desde = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        string ruta = ContratoPanel.RutaEvolucion("p", IdsDeJuegos.Memoria, null, desde, 60, desde.AddDays(2));
        StringAssert.Contains("started_at=gte.2026-12-01T00:00:00Z", ruta);
        StringAssert.Contains("started_at=lt.2026-12-03T00:00:00Z", ruta);
    }
}
