using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

// Documentos que se descargan como PDF (no se guardan en la base):
// - Reporte de seguimiento: el que genera el profesional, con los juegos elegidos.
// - Reporte de egreso: lo pide la familia antes de eliminar un perfil, para presentarlo ante un profesional.
// - Copia del profesional: los reportes y observaciones que generó para un paciente; la puede exportar en cualquier
//   momento, porque el borrado de un perfil es inmediato.
// Solo describen lo que pasó: no interpretan si es mejor o peor.
public static class Egreso
{
    public const int MaximoPartidas = 1000;
    public const string Aclaracion = "La app describe lo que pasó en los juegos; no interpreta si es mejor o peor.";

    // Todas las partidas del niño, para el reporte de egreso
    public static string RutaPartidas(string perfilId) => ContratoPanel.Base(perfilId) + "&limit=" + MaximoPartidas;

    // Los reportes que generó este profesional para el paciente, del más viejo al más nuevo
    public static string RutaReportesDelProfesional(string perfilId, string profesionalId) =>
        "/rest/v1/reports?select=id,date_from,date_to,total_sessions,observations,generated_by,shared,generated_at" +
        "&profile_id=eq." + Uri.EscapeDataString(perfilId) +
        "&generated_by=eq." + Uri.EscapeDataString(profesionalId) +
        "&order=generated_at.asc&limit=" + MaximoPartidas;

    static string Dia(DateTime f) => f.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    static string DiaDe(string iso, TimeZoneInfo zona) => FormatoPanel.Fecha(iso, zona).Substring(0, 10);

    // Partidas, tiempo y aciertos, en recuadros
    static List<(string, string)> Cifras(ResumenReporte r) => new List<(string, string)>
    {
        (r.Partidas.ToString(CultureInfo.InvariantCulture),
         (r.Partidas == 1 ? "partida" : "partidas") + " (" + r.Completadas + (r.Completadas == 1 ? " completada)" : " completadas)")),
        (FormatoPanel.Duracion(r.TiempoSeg), "de juego"),
        (r.PorcentajeAciertos == null ? "—" : FormatoPanel.Numero(r.PorcentajeAciertos.Value) + " %",
         r.PorcentajeAciertos == null ? "sin aciertos para contar" : "de aciertos"),
    };

    // Una sección por juego: cuánto jugó, promedios y un gráfico por métrica con su comparación
    static void Juegos(DocumentoPdf d, IList<Participacion> partidas, TimeZoneInfo zona)
    {
        foreach (Guid juego in Reportes.Juegos(partidas))
        {
            List<Participacion> delJuego = Reportes.DelJuego(partidas, juego);
            d.Seccion(FormatoPanel.NombreJuego(juego.ToString()));
            foreach (string linea in Reportes.TextoJuego(delJuego, juego).Split('\n'))
            {
                int dos = linea.IndexOf(": ", StringComparison.Ordinal);
                if (dos > 0 && dos < 30) d.Dato(linea.Substring(0, dos), linea.Substring(dos + 2));
                else d.Parrafo(linea);
            }
            d.Espacio(6);
            var completas = delJuego.Where(p => p.game_sessions.completed).ToList();
            foreach (Metrica m in Evolucion.Metricas(juego).Take(Reportes.MetricasPorJuego))
            {
                List<Punto> serie = Evolucion.Serie(completas, m.Clave);
                d.Grafico(m.Nombre, serie.Select(p => (DiaDe(p.Fecha, zona), p.Valor)).ToList(), m.Unidad,
                    serie.Count == 0 ? "" : Evolucion.Comparar(serie, m.Unidad));
            }
        }
    }

    public static byte[] PdfReporte(string paciente, DateTime desde, DateTime hasta, IList<Participacion> partidas,
        string observacion, TimeZoneInfo zona)
    {
        var d = new DocumentoPdf("Reporte de seguimiento",
            (string.IsNullOrWhiteSpace(paciente) ? "" : paciente + "  ·  ") + Reportes.TextoPeriodo(desde, hasta));
        d.Cifras(Cifras(Reportes.Resumir(partidas)));
        if (!string.IsNullOrWhiteSpace(observacion)) d.Nota("Observación del profesional", observacion.Trim());
        Juegos(d, partidas, zona);
        d.Espacio(8);
        d.Parrafo(Aclaracion, 9.5f, true, true);
        return d.Crear();
    }

    public static byte[] PdfEgreso(string nombreCompleto, IList<Participacion> partidas, DateTime hoy, TimeZoneInfo zona)
    {
        var d = new DocumentoPdf("Reporte de egreso", nombreCompleto + "  ·  " + Dia(hoy));
        if (partidas == null || partidas.Count == 0)
        {
            d.Parrafo("No hay partidas registradas.");
            return d.Crear();
        }
        var fechas = partidas.Select(p => p.game_sessions.started_at).Where(f => !string.IsNullOrEmpty(f))
            .OrderBy(f => f, StringComparer.Ordinal).ToList();
        if (fechas.Count > 0)
            d.Dato("Período", "del " + DiaDe(fechas[0], zona) + " al " + DiaDe(fechas[fechas.Count - 1], zona));
        d.Espacio(6);
        d.Cifras(Cifras(Reportes.Resumir(partidas)));
        Juegos(d, partidas, zona);
        d.Espacio(8);
        d.Parrafo("Resumen de todo lo que el niño o la niña jugó en Amancay, para presentar ante un profesional. " + Aclaracion, 9.5f, true, true);
        return d.Crear();
    }

    public static byte[] PdfCopia(string paciente, IList<DatosReporte> reportes, DateTime hoy)
    {
        var d = new DocumentoPdf("Copia de reportes y observaciones",
            (string.IsNullOrWhiteSpace(paciente) ? "" : paciente + "  ·  ") + Dia(hoy));
        if (reportes == null || reportes.Count == 0)
        {
            d.Parrafo("Todavía no generaste reportes para este paciente.");
            return d.Crear();
        }
        for (int i = 0; i < reportes.Count; i++)
        {
            DatosReporte r = reportes[i];
            DateTime? desde = ContratoPerfiles.LeerFechaDeLaBase(r.date_from);
            DateTime? hasta = ContratoPerfiles.LeerFechaDeLaBase(r.date_to);
            d.Seccion("Reporte " + (i + 1) + ": " +
                      (desde != null && hasta != null ? Reportes.TextoPeriodo(desde.Value, hasta.Value) : "período sin fecha"));
            d.Dato("Partidas", r.total_sessions.ToString(CultureInfo.InvariantCulture));
            d.Dato("Compartido con la familia", r.shared ? "sí" : "no");
            d.Espacio(4);
            d.Nota("Observación", string.IsNullOrWhiteSpace(r.observations) ? "(sin observación)" : r.observations.Trim());
        }
        d.Parrafo("Copia para el archivo del profesional. Los datos del paciente se borran de Amancay si la familia elimina su perfil.", 9.5f, true, true);
        return d.Crear();
    }

    // Nombre de archivo sin caracteres raros: egreso_melani_tula_2026-12-11.pdf
    public static string NombreArchivo(string prefijo, string nombre, DateTime hoy, string extension = ".pdf")
    {
        var limpio = new StringBuilder();
        foreach (char c in (nombre ?? "").Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c) && c < 128) limpio.Append(c);
            else if ((c == ' ' || c == '-' || c == '_') && limpio.Length > 0 && limpio[limpio.Length - 1] != '_') limpio.Append('_');
        }
        string cuerpo = limpio.ToString().Trim('_');
        return prefijo + "_" + (cuerpo.Length == 0 ? "perfil" : cuerpo) + "_" + hoy.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + extension;
    }
}
