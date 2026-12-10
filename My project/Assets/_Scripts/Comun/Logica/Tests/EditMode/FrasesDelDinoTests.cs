using NUnit.Framework;

public class FrasesDelDinoTests
{
    [Test]
    public void SiempreHayUnaFrase()
    {
        for (int i = -3; i < 40; i++)
        {
            Assert.IsNotEmpty(FrasesDelDino.Tocar("", i));
            Assert.IsNotEmpty(FrasesDelDino.Tocar("Nube", i));
            Assert.IsNotEmpty(FrasesDelDino.Inicio("Nube", i));
            Assert.IsNotEmpty(FrasesDelDino.Inicio("", i));
            Assert.IsNotEmpty(FrasesDelDino.Menu(i));
            Assert.IsNotEmpty(FrasesDelDino.Sesion(i));
            Assert.IsNotEmpty(FrasesDelDino.Terminar(i));
        }
    }

    [Test]
    public void CadaJuegoTieneSuExplicacion()
    {
        foreach (string id in new[] { "Memoria", "linea", "Piezas", "Emociones", "completar" })
        {
            string frase = FrasesDelDino.DeJuego(id);
            Assert.AreNotEqual("¡Vamos a jugar!", frase, id);
            Assert.LessOrEqual(frase.Length, 70, id);   // tiene que entrar en el globo
        }
        Assert.AreEqual("¡Vamos a jugar!", FrasesDelDino.DeJuego("otro"));
        Assert.AreEqual("¡Vamos a jugar!", FrasesDelDino.DeJuego(null));
    }

    [Test]
    public void ElNombreApareceSoloSiLoTiene()
    {
        bool dice = false;
        for (int i = 0; i < 40; i++)
        {
            Assert.IsFalse(FrasesDelDino.Tocar("", i).Contains("Me llamo"));
            Assert.IsFalse(FrasesDelDino.Inicio("", i).Contains("Soy"));
            dice |= FrasesDelDino.Tocar("Nube", i) == "¡Me llamo Nube!";
        }
        Assert.IsTrue(dice);
    }
}
