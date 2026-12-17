using NUnit.Framework;

public class LimiteDeTiempoTests
{
    [Test]
    public void SinLimiteNoSeAgotaNunca()
    {
        Assert.IsNull(LimiteDeTiempo.Restante(0, 99999));
        Assert.IsFalse(LimiteDeTiempo.Agotado(0, 99999));
        Assert.AreEqual(1f, LimiteDeTiempo.Fraccion(0, 500));
        Assert.AreEqual("", LimiteDeTiempo.TextoRestante(0, 10));
    }

    [Test]
    public void ElTiempoQueQuedaSeCuentaEnSegundos()
    {
        Assert.AreEqual(30 * 60, LimiteDeTiempo.Restante(30, 0));
        Assert.AreEqual(600, LimiteDeTiempo.Restante(30, 1200));
        Assert.AreEqual(0, LimiteDeTiempo.Restante(30, 1800));
        Assert.AreEqual(0, LimiteDeTiempo.Restante(30, 5000));
        Assert.IsFalse(LimiteDeTiempo.Agotado(30, 1799));
        Assert.IsTrue(LimiteDeTiempo.Agotado(30, 1800));
        Assert.AreEqual(0.5f, LimiteDeTiempo.Fraccion(30, 900), 0.001f);
    }

    [Test]
    public void ElTextoRedondeaLosMinutosParaArriba()
    {
        Assert.AreEqual("Hoy quedan 30 min", LimiteDeTiempo.TextoRestante(30, 0));
        Assert.AreEqual("Hoy quedan 2 min", LimiteDeTiempo.TextoRestante(30, 1800 - 61));
        Assert.AreEqual("Hoy queda 1 min", LimiteDeTiempo.TextoRestante(30, 1800 - 59));
        Assert.AreEqual("Por hoy, ¡a descansar!", LimiteDeTiempo.TextoRestante(30, 1800));
    }

    [Test]
    public void LasOpcionesTienenNombre()
    {
        Assert.AreEqual("Sin límite", LimiteDeTiempo.Nombre(0));
        Assert.AreEqual("45 min", LimiteDeTiempo.Nombre(45));
        Assert.AreEqual("1 h", LimiteDeTiempo.Nombre(60));
        Assert.AreEqual("1 h 30 min", LimiteDeTiempo.Nombre(90));
        Assert.AreEqual(0, LimiteDeTiempo.Indice(37));
        Assert.AreEqual(2, LimiteDeTiempo.Indice(30));
    }

    [Test]
    public void SinLimiteSeGuardaComoNulo()
    {
        Assert.AreEqual("{\"daily_time_limit\":null}", LimiteDeTiempo.CuerpoLimite(0));
        Assert.AreEqual("{\"daily_time_limit\":45}", LimiteDeTiempo.CuerpoLimite(45));
        StringAssert.StartsWith("Zzz", LimiteDeTiempo.FraseDormido(7));
    }

    [Test]
    public void ElDinoSeDespideDeNocheYLaFraseDeDescansoVaria()
    {
        StringAssert.Contains("noche", LimiteDeTiempo.FraseDormido(0, 21) + LimiteDeTiempo.FraseDormido(1, 21));
        StringAssert.DoesNotContain("Buenas noches", LimiteDeTiempo.FraseDormido(0, 15));
        Assert.AreEqual("Por hoy, ¡a descansar!", LimiteDeTiempo.TextoRestante(30, 1800));
        Assert.AreNotEqual(LimiteDeTiempo.TextoRestante(30, 1800, 0), LimiteDeTiempo.TextoRestante(30, 1800, 1));
    }
}
