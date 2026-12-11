using NUnit.Framework;

public class FrasesDeAmancayTests
{
    [Test]
    public void CadaPanelTieneSuExplicacion()
    {
        foreach (string panel in new[] { "PanelEstado", "PanelInicio", "PanelPacientes", "PanelVincular", "PanelHistorial", "PanelDetalle", "PanelEvolucion", "PanelReportes" })
        {
            string frase = FrasesDeAmancay.Panel(panel);
            Assert.AreNotEqual("¡Hola! Soy Amancay.", frase, panel);
            Assert.LessOrEqual(frase.Length, 80, panel);   // tiene que entrar en el globo
        }
        Assert.AreEqual("¡Hola! Soy Amancay.", FrasesDeAmancay.Panel("otro"));
        Assert.AreEqual("¡Hola! Soy Amancay.", FrasesDeAmancay.Panel(null));
    }

    [Test]
    public void SiempreHayUnConsejo()
    {
        for (int i = -3; i < 20; i++)
        {
            Assert.IsNotEmpty(FrasesDeAmancay.Consejo(i));
            Assert.LessOrEqual(FrasesDeAmancay.Consejo(i).Length, 80);
        }
    }
}
