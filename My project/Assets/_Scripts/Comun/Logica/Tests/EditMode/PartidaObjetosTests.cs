using NUnit.Framework;

public class PartidaObjetosTests
{
    static void PasarPausa(PartidaObjetos p) => p.Avanzar(PartidaObjetos.SegundosDePausaEntreTurnos);

    [Test]
    public void SeTurnanUnObjetoPorVezHastaEncontrarTodos()
    {
        var p = new PartidaObjetos(4);
        for (int i = 0; i < 4; i++)
        {
            Assert.AreEqual(i % 2, p.Turno);
            Assert.AreEqual(PartidaObjetos.Toque.Acierto, p.Tocar(true));
            PasarPausa(p);
        }
        Assert.IsTrue(p.Terminada);
        Assert.AreEqual(2, p.Jugadores[0].Aciertos);
        Assert.AreEqual(2, p.Jugadores[1].Aciertos);
    }

    [Test]
    public void LaPistaApareceAlSegundoErrorYSeCuentaUnaVez()
    {
        var p = new PartidaObjetos(6);
        Assert.AreEqual(PartidaObjetos.Toque.Error, p.Tocar(false));
        Assert.AreEqual(PartidaObjetos.Toque.Pista, p.Tocar(false));
        Assert.AreEqual(PartidaObjetos.Toque.Error, p.Tocar(false));
        Assert.AreEqual(3, p.Jugadores[0].Errores);
        Assert.AreEqual(1, p.Jugadores[0].Pistas);
    }

    [Test]
    public void DuranteLaPausaNoSeCuentaNada()
    {
        var p = new PartidaObjetos(6);
        p.Tocar(true);
        Assert.AreEqual(PartidaObjetos.Toque.Ignorado, p.Tocar(false));
        p.Avanzar(1, true);
        p.Avanzar(0.5f, false);
        Assert.AreEqual(0, p.Jugadores[0].Levantadas);
        Assert.AreEqual(0f, p.Jugadores[0].EsperaTolerada);
    }

    [Test]
    public void LaEsperaEsElTiempoConElDedoApoyado()
    {
        var p = new PartidaObjetos(6);
        p.Avanzar(3);                       // todavía no apoyó: no es ni espera ni levantada
        p.Avanzar(5, true);
        p.Avanzar(1, false);
        p.Avanzar(1, false);
        p.Avanzar(2, true);
        Assert.AreEqual(7f, p.Jugadores[1].EsperaTolerada, 0.001f);
        Assert.AreEqual(1, p.Jugadores[1].Levantadas);
        Assert.AreEqual(0f, p.Jugadores[0].EsperaTolerada);
    }

    [Test]
    public void LevantarElDedoDespuesDeQueEncuentranNoCuenta()
    {
        var p = new PartidaObjetos(6);
        p.Avanzar(4, true);
        p.Tocar(true);
        p.Avanzar(PartidaObjetos.SegundosDePausaEntreTurnos, false);
        p.Avanzar(1, false);
        Assert.AreEqual(0, p.Jugadores[1].Levantadas);
        Assert.AreEqual(0, p.Jugadores[0].Levantadas);
    }

    [Test]
    public void TrasVeinticincoSegundosSinTocarSeRecuerdaElObjeto()
    {
        var p = new PartidaObjetos(6);
        p.Avanzar(24);
        Assert.IsFalse(p.Recordar);
        p.Avanzar(1);
        Assert.IsTrue(p.Recordar);
        p.Tocar(false);
        Assert.IsFalse(p.Recordar);
    }

    [Test]
    public void ElOtroPerfilGuardaLaMismaPartidaConSusResultados()
    {
        var p = new PartidaObjetos(2);
        var ahora = new System.DateTime(2026, 12, 14, 10, 0, 0, System.DateTimeKind.Utc);
        var registro = new RegistroDeSesion(IdsDeJuegos.Objetos, "facil", 1, ahora);
        p.Avanzar(2, true);
        p.Avanzar(1, false);
        p.Anotar(registro, 0);
        SesionDeJuego primera = registro.Finalizar(ahora.AddSeconds(30), true);
        SesionDeJuego otra = p.SesionDelOtro(primera);

        Assert.AreEqual(primera.Id, otra.Id);
        Assert.AreNotEqual(primera.Metricas.Id, otra.Metricas.Id);
        Assert.AreEqual(1, otra.Detalles[1].Valor);
        var perfil = System.Guid.NewGuid();
        Assert.IsEmpty(ContratoSubida.Validar(perfil, otra));
        StringAssert.Contains("\"player_slot\":2", ContratoSubida.ConstruirPayload(perfil, otra));
        StringAssert.DoesNotContain("player_slot", ContratoSubida.ConstruirPayload(perfil, primera));
    }

    [Test]
    public void LaColaGuardaLasDosPartidasAunqueCompartanElId()
    {
        var p = new PartidaObjetos(2);
        var ahora = new System.DateTime(2026, 12, 14, 10, 0, 0, System.DateTimeKind.Utc);
        SesionDeJuego primera = new RegistroDeSesion(IdsDeJuegos.Objetos, "facil", 1, ahora).Finalizar(ahora.AddSeconds(30), true);
        SesionDeJuego otra = p.SesionDelOtro(primera);
        var cola = new ColaDeSesiones();

        Assert.IsTrue(cola.Encolar(System.Guid.NewGuid(), primera));
        Assert.IsTrue(cola.Encolar(System.Guid.NewGuid(), otra));
        Assert.IsFalse(cola.Encolar(System.Guid.NewGuid(), otra));   // la misma dos veces, no
        Assert.AreEqual(2, cola.Pendientes);
    }

    [Test]
    public void CadaDificultadEscondeUnaCantidadPar()
    {
        Assert.AreEqual(8, PartidaObjetos.ObjetosPara(0));
        Assert.AreEqual(10, PartidaObjetos.ObjetosPara(1));
        Assert.AreEqual(12, PartidaObjetos.ObjetosPara(2));
    }
}
