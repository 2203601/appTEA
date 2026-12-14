using System;
using System.Collections.Generic;

// Avisos que la base crea cuando un profesional se vincula con un niño (tabla notifications)
[Serializable] public class AvisoPerfil { public string name; }
[Serializable] public class AvisoVinculo { public AvisoPerfil profiles; }
[Serializable] public class Aviso { public string id; public string message; public AvisoVinculo professional_assignments; }
[Serializable] public class ListaDeAvisos { public Aviso[] items; }

public static class AvisosDeVinculacion
{
    public const string RutaSinLeer =
        "/rest/v1/notifications?select=id,message,professional_assignments(profiles(name))" +
        "&is_read=is.false&type=eq.professional_linked&order=created_at.asc";

    public const string CuerpoLeido = "{\"is_read\":true}";

    public static string RutaMarcarLeidos(IEnumerable<Aviso> avisos)
    {
        var ids = new List<string>();
        foreach (Aviso a in avisos) ids.Add(Uri.EscapeDataString(a.id));
        return "/rest/v1/notifications?id=in.(" + string.Join(",", ids) + ")";
    }

    // "Ana Pérez quedó vinculado al perfil de Sofi."
    public static string Texto(Aviso aviso)
    {
        string mensaje = (aviso.message ?? "").Replace("quedo ", "quedó ");
        string nino = aviso.professional_assignments?.profiles?.name;
        return string.IsNullOrEmpty(nino) ? mensaje : mensaje.Replace(" al perfil.", " al perfil de " + nino + ".");
    }
}
