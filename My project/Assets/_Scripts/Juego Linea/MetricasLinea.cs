using System;

// Métricas de Escribir siguiendo la línea, resumidas para toda la partida.
// No usa Unity: recibe el tiempo y las posiciones, siempre en las mismas unidades.
public class MetricasLinea
{
    // Dedo apoyado y quieto al menos este tiempo = un freno
    public const double SegundosFreno = 0.5;

    readonly RegistroDeSesion registro;
    readonly float margenQuieto;   // moverse menos que esto sigue siendo estar quieto

    int figuras;
    int puntos;
    int puntosDentro;
    int salidas;
    double salidaMaxima;
    int frenos;
    double frenadoCerrado;         // suma de los frenos ya terminados

    bool apoyado;
    bool seMovio;                  // el rato quieto antes de arrancar no es un freno
    bool fuera;
    bool frenando;
    float anclaX, anclaY;
    double anclaTiempo;

    public MetricasLinea(RegistroDeSesion registro, float margenQuieto)
    {
        this.registro = registro;
        this.margenQuieto = margenQuieto;
        foreach (string clave in new[] { "figuras_completadas", "salidas", "salida_max_pct",
                                         "frenos", "frenado_total_seg" })
            registro.FijarDetalle(clave, 0);
    }

    // El dedo empezó un trazo
    public void Apoyar(float x, float y, double ahora)
    {
        apoyado = true;
        seMovio = false;
        fuera = false;
        frenando = false;
        Anclar(x, y, ahora);
        ContarPunto(true);
    }

    // exceso: cuánto se pasó del margen (0 si está dentro); lado: tamaño de la figura
    public void Mover(float x, float y, double ahora, bool fueraDelCamino, float exceso, float lado)
    {
        if (!apoyado) return;

        float dx = x - anclaX, dy = y - anclaY;
        if (Math.Sqrt(dx * dx + dy * dy) >= margenQuieto)
        {
            Avanzar(ahora);
            if (frenando) frenadoCerrado += ahora - anclaTiempo;
            frenando = false;
            seMovio = true;
            Anclar(x, y, ahora);
        }

        ContarPunto(!fueraDelCamino);

        if (fueraDelCamino)
        {
            if (!fuera) registro.FijarDetalle("salidas", ++salidas);
            if (lado > 0f)
            {
                salidaMaxima = Math.Max(salidaMaxima, 100.0 * Math.Max(0f, exceso) / lado);
                registro.FijarDetalle("salida_max_pct", Math.Round(salidaMaxima, 1));
            }
        }
        fuera = fueraDelCamino;
    }

    // Se llama en cada cuadro: un dedo quieto no genera eventos de movimiento
    public void Avanzar(double ahora)
    {
        if (!apoyado || !seMovio) return;

        double quieto = ahora - anclaTiempo;
        if (quieto < SegundosFreno) return;

        if (!frenando)
        {
            frenando = true;
            registro.FijarDetalle("frenos", ++frenos);
        }
        registro.FijarDetalle("frenado_total_seg", Math.Round(frenadoCerrado + quieto, 2));
    }

    // Soltó el dedo o completó el trazo
    public void Levantar(double ahora)
    {
        if (!apoyado) return;

        Avanzar(ahora);
        if (frenando) frenadoCerrado += ahora - anclaTiempo;
        frenando = false;
        apoyado = false;
    }

    public void CompletarFigura()
    {
        registro.FijarDetalle("figuras_completadas", ++figuras);
    }

    void Anclar(float x, float y, double ahora)
    {
        anclaX = x;
        anclaY = y;
        anclaTiempo = ahora;
    }

    void ContarPunto(bool dentro)
    {
        puntos++;
        if (dentro) puntosDentro++;
        registro.FijarDetalle("precision_pct", Math.Round(100.0 * puntosDentro / puntos, 1));
    }
}
