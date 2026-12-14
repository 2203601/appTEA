using System;

// Reglas de Identificar objetos: dos jugadores se turnan para encontrar un objeto por vez.
// El jugador 0 es el chico del perfil; el 1 es otro chico u "otra persona". No usa Unity ni el reloj:
// quien lo usa pasa los segundos transcurridos.
public class PartidaObjetos
{
    public const float SegundosDePausaEntreTurnos = 2f;
    public const float SegundosParaRecordar = 25f;      // sin tocar nada: el objeto parpadea en la lista
    public const int ErroresParaPista = 2;

    public class Jugador
    {
        public int Aciertos, Errores, Pistas, Levantadas;   // veces que levantó el dedo antes de su turno
        public float EsperaTolerada;                    // segundos esperando con el dedo en su huella
    }

    public enum Toque { Ignorado, Acierto, Error, Pista }

    public readonly Jugador[] Jugadores = { new Jugador(), new Jugador() };
    public int Total { get; }
    public int Encontrados { get; private set; }
    public int Turno { get; private set; }
    public bool Terminada => Encontrados >= Total;
    public bool EnPausa => pausa > 0;
    public bool Recordar => !Terminada && !EnPausa && sinTocar >= SegundosParaRecordar;

    float pausa, sinTocar;
    int erroresDelTurno;
    bool estabaApoyada;                                 // el dedo de quien espera, en su huella

    public PartidaObjetos(int total)
    {
        if (total < 2) throw new ArgumentOutOfRangeException(nameof(total));
        Total = total;
    }

    // Cuántos objetos se esconden en cada dificultad (0 fácil, 1 medio, 2 difícil): pares, mitad para cada uno
    public static int ObjetosPara(int dificultad) => dificultad <= 0 ? 8 : dificultad == 1 ? 10 : 12;

    // "apoyada": si quien espera tiene ahora el dedo en su huella
    public void Avanzar(float segundos, bool apoyada = false)
    {
        if (Terminada || segundos < 0) return;
        if (pausa > 0)
        {
            pausa -= segundos;
            return;
        }
        sinTocar += segundos;
        Jugador espera = Jugadores[1 - Turno];
        if (apoyada) espera.EsperaTolerada += segundos;
        else if (estabaApoyada) espera.Levantadas++;
        estabaApoyada = apoyada;
    }

    // Toque de quien tiene el turno: sobre el objeto buscado o en cualquier otro lado
    public Toque Tocar(bool esElObjeto)
    {
        if (Terminada || EnPausa) return Toque.Ignorado;
        sinTocar = 0;
        Jugador activo = Jugadores[Turno];
        if (esElObjeto)
        {
            activo.Aciertos++;
            Encontrados++;
            PasarTurno();
            return Toque.Acierto;
        }
        activo.Errores++;
        // La primera vez no pasa nada; a la segunda aparece la pista de zona
        if (++erroresDelTurno != ErroresParaPista) return Toque.Error;
        activo.Pistas++;
        return Toque.Pista;
    }

    // Anota en una partida las métricas propias de un jugador
    public void Anotar(RegistroDeSesion registro, int jugador)
    {
        registro.FijarDetalle("espera_tolerada_seg", Math.Round(Jugadores[jugador].EsperaTolerada, 1));
        registro.FijarDetalle("levantadas_antes", Jugadores[jugador].Levantadas);
    }

    // Cuando el otro jugador también tiene perfil: la misma partida (mismo id), con sus propios resultados
    public SesionDeJuego SesionDelOtro(SesionDeJuego primera)
    {
        Jugador otro = Jugadores[1];
        var s = new SesionDeJuego
        {
            Id = primera.Id, JuegoId = primera.JuegoId, Inicio = primera.Inicio, Fin = primera.Fin,
            DuracionActivaSeg = primera.DuracionActivaSeg, PausadoSeg = primera.PausadoSeg,
            Completada = primera.Completada, Dificultad = primera.Dificultad, Nivel = primera.Nivel, Jugador = 2,
            Metricas = new MetricasSesion
            {
                Id = Guid.NewGuid(), Aciertos = otro.Aciertos, Errores = otro.Errores,
                PistasUsadas = otro.Pistas, RegistradaEn = primera.Fin
            }
        };
        s.Detalles.Add(new DetalleMetrica { Id = Guid.NewGuid(), Clave = "espera_tolerada_seg", Valor = Math.Round(otro.EsperaTolerada, 1) });
        s.Detalles.Add(new DetalleMetrica { Id = Guid.NewGuid(), Clave = "levantadas_antes", Valor = otro.Levantadas });
        return s;
    }

    void PasarTurno()
    {
        erroresDelTurno = 0;
        sinTocar = 0;
        estabaApoyada = false;
        if (Terminada) return;
        Turno = 1 - Turno;
        pausa = SegundosDePausaEntreTurnos;
    }
}
