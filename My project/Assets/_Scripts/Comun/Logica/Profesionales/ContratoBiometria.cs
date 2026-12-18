using System;

// Verificación de identidad de profesionales con un proveedor externo (Didit). No usa Unity.
// La app nunca tiene la clave del proveedor: le pide a una Edge Function de Supabase que cree la sesión y
// abre la dirección que devuelve. El resultado lo guarda el webhook, y la cuenta la sigue resolviendo el administrador.
public static class ContratoBiometria
{
    public const string RutaCrearSesion = "/functions/v1/didit-crear-sesion";
    public const string CuerpoCrearSesion = "{\"consent\":true}";   // solo se manda después de aceptar el consentimiento

    public const string Titulo = "Verificar mi identidad";

    // El consentimiento, en partes: la ventana muestra cada punto en su propia cajita
    public const string ConsentimientoIntro =
        "Vas a sacarte una selfie y mostrar tu DNI en una página segura de Didit, un servicio externo.";

    public static readonly string[] ConsentimientoPuntos =
    {
        "Se usan datos biométricos: Didit compara tu selfie con la foto de tu documento.",
        "Amancay no guarda ninguna foto ni tus datos biométricos: solo el resultado y si el DNI coincide.",
        "Es necesario para confirmar tu cuenta. Después, quien administra la app revisa tu matrícula.",
    };

    public const string ConsentimientoFinal =
        "Didit trata tus datos según su política de privacidad. Al tocar «Acepto y continúo» das tu consentimiento.";

    public static string Consentimiento =>
        ConsentimientoIntro + "\n\n• " + string.Join("\n• ", ConsentimientoPuntos) + "\n\n" + ConsentimientoFinal;

    // La última verificación biométrica del propio profesional (la política de la base solo deja leer las propias)
    public static string RutaMiVerificacion(string profesionalId) =>
        "/rest/v1/identity_verifications?select=provider_status,identity_result,dni_coincide,es_prueba,created_at" +
        "&method=eq.biometrica&professional_id=eq." + Uri.EscapeDataString(profesionalId ?? "") +
        "&order=created_at.desc&limit=1";

    // Solo se abre una dirección segura de Didit: si la respuesta viniera alterada, no se abre cualquier página
    public static bool EsDireccionDeDidit(string direccion)
    {
        if (string.IsNullOrEmpty(direccion) || !Uri.TryCreate(direccion, UriKind.Absolute, out Uri uri)) return false;
        string host = uri.Host.ToLowerInvariant();
        return uri.Scheme == Uri.UriSchemeHttps && (host == "didit.me" || host.EndsWith(".didit.me"));
    }

    public static string MensajeDeError(int codigoHttp, string error)
    {
        if (codigoHttp == 0) return "No hay conexión. Revisá internet y probá de nuevo.";
        if (codigoHttp == 401) return "La sesión venció. Cerrá sesión y volvé a ingresar.";
        switch (error)
        {
            case "ya_resuelta": return "Tu cuenta ya fue resuelta. Tocá Actualizar.";
            case "demasiados_intentos": return "Ya iniciaste varias verificaciones hoy. Probá de nuevo mañana.";
            case "falta_configurar": return "La verificación todavía no está disponible. Probá más tarde.";
            case "didit": case "didit_sin_conexion": case "didit_respuesta": return "No pudimos abrir la verificación. Probá de nuevo en un rato.";
            default: return "No se pudo iniciar la verificación. Probá de nuevo más tarde.";
        }
    }

    // Lo que se muestra mientras se espera el resultado o después de recibirlo
    public static string TextoEstado(EstadoDeIdentidad e)
    {
        if (e == null) return "Identidad: sin verificar. Es el primer paso para que revisen tu cuenta.";
        string prueba = e.es_prueba ? " (prueba)" : "";
        if (e.dni_coincide == "no_coincide")
            return "Identidad: no es el mismo DNI que cargaste" + prueba + ". No se puede confirmar tu cuenta.";
        switch (e.identity_result)
        {
            case "aprobado": return "Identidad: verificada" + prueba + ". Falta que se confirme tu matrícula.";
            case "rechazado": return "Identidad: no se pudo verificar" + prueba + ". Podés intentarlo de nuevo.";
            case "dudoso": return "Identidad: en revisión" + prueba + ". Una persona la va a revisar.";
        }
        switch (e.provider_status)
        {
            case "In Progress": return "Identidad: verificación en curso.";
            case "Abandoned": case "Expired": return "Identidad: la verificación no se completó. Podés intentarlo de nuevo.";
            default: return "Identidad: sin verificar. Es el primer paso para que revisen tu cuenta.";
        }
    }

    // El botón de verificar solo aparece si no hay un resultado que esté esperando a una persona
    public static bool PuedeIniciar(EstadoDeIdentidad e) =>
        e == null || e.dni_coincide == "no_coincide" || (e.identity_result != "aprobado" && e.identity_result != "dudoso");

    public static string TextoBoton(EstadoDeIdentidad e) =>
        e == null || (string.IsNullOrEmpty(e.identity_result) && e.provider_status != "Abandoned" && e.provider_status != "Expired")
            ? Titulo : "Intentar de nuevo";

    // Para el administrador: el resultado de identidad y si el DNI coincide
    public static string TextoParaAdministrador(RevisionDeIdentidad r)
    {
        if (r == null || (r.method != "biometrica" && string.IsNullOrEmpty(r.identity_result) && string.IsNullOrEmpty(r.provider_status)))
            return "Identidad: sin verificación biométrica";
        string resultado;
        switch (r.identity_result)
        {
            case "aprobado": resultado = "aprobada"; break;
            case "rechazado": resultado = "rechazada"; break;
            case "dudoso": resultado = "dudosa"; break;
            default: resultado = string.IsNullOrEmpty(r.provider_status) ? "sin resultado" : "pendiente (" + r.provider_status + ")"; break;
        }
        string dni = r.dni_coincide == "coincide" ? " · el DNI coincide" : r.dni_coincide == "no_coincide" ? " · NO es el mismo DNI" : "";
        return "Identidad (Didit): " + resultado + dni + (r.es_prueba ? " · PRUEBA, no vale" : "");
    }
}

[Serializable]
public class EstadoDeIdentidad
{
    public string provider_status;
    public string identity_result;
    public string dni_coincide;
    public bool es_prueba;
}

[Serializable]
public class ListaDeEstadosDeIdentidad
{
    public EstadoDeIdentidad[] items;
}

[Serializable]
public class SesionDeVerificacion
{
    public string url;
    public string session_id;
    public string error;
}
