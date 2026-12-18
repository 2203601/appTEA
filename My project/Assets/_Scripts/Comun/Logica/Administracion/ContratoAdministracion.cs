using System;
using System.Linq;

// Panel del administrador: pedidos a Supabase y textos. No usa Unity.
// La verificación sigue siendo manual: quien administra revisa la matrícula en REFEPS y aprueba o rechaza.
public static class ContratoAdministracion
{
    public const string RolAdministrador = "admin";
    public const string UrlRefeps = "https://sisa.msal.gov.ar/sisa/";
    public const string RutaRevisar = "/rest/v1/rpc/review_professional";

    // Todos los profesionales, con su usuario y su especialidad (la tabla del panel)
    public const string RutaProfesionales =
        "/rest/v1/professionals?select=id,dni,license_number,verification_status,users(name,gmail)," +
        "professional_specialties(specialties(name)),identity_verifications(status,review_note,method,provider_status,identity_result,dni_coincide,es_prueba,created_at)" +
        "&identity_verifications.order=created_at.desc&identity_verifications.limit=1&order=id";

    public const string RutaEstadisticas = "/rest/v1/rpc/admin_stats";
    public const string CuerpoEstadisticas = "{}";
    public const int FilasPorPagina = 5;

    public static string RutaRol(string usuarioId) =>
        "/rest/v1/users?select=role&id=eq." + Uri.EscapeDataString(usuarioId);

    public static bool EsAdministrador(ListaDeRoles roles) =>
        roles != null && roles.items != null && roles.items.Length > 0 && roles.items[0].role == RolAdministrador;

    // Aprobar exige identidad aprobada y matrícula habilitada (lo controla la base)
    public static string CuerpoAprobar(string profesionalId) =>
        "{\"p_professional\":" + ContratoSubida.Texto(profesionalId) +
        ",\"p_status\":\"verified\",\"p_identity_result\":\"aprobado\",\"p_registry_result\":\"habilitado\"}";

    public static string CuerpoRechazar(string profesionalId, string motivo) =>
        "{\"p_professional\":" + ContratoSubida.Texto(profesionalId) +
        ",\"p_status\":\"rejected\",\"p_identity_result\":null,\"p_registry_result\":null" +
        ",\"p_reason\":" + ContratoSubida.Texto(motivo.Trim()) + "}";

    // Resultado dudoso: la cuenta sigue pendiente y queda anotado qué falta revisar
    public static string CuerpoEnRevision(string profesionalId, string nota) =>
        "{\"p_professional\":" + ContratoSubida.Texto(profesionalId) +
        ",\"p_status\":\"pending\",\"p_identity_result\":null,\"p_registry_result\":null" +
        ",\"p_reason\":" + ContratoSubida.Texto(nota.Trim()) + "}";

    public static string ValidarMotivo(string motivo, bool enRevision = false) =>
        !string.IsNullOrWhiteSpace(motivo) ? null
        : enRevision ? "Escribí qué falta revisar." : "Escribí el motivo del rechazo.";

    // La nota de la revisión, si la solicitud quedó en revisión (sigue pendiente)
    public static string NotaDeRevision(Solicitud s)
    {
        if (s == null || s.verification_status != Pendientes || s.identity_verifications == null ||
            s.identity_verifications.Length == 0) return null;
        RevisionDeIdentidad r = s.identity_verifications[0];
        return r != null && r.status == "dudoso" ? (string.IsNullOrWhiteSpace(r.review_note) ? "" : r.review_note.Trim()) : null;
    }

    public static string EstadoDe(Solicitud s) =>
        NotaDeRevision(s) != null ? "En revisión" : EstadoCorto(s?.verification_status);

    public static string TextoEstado(Solicitud s)
    {
        string nota = NotaDeRevision(s);
        return "Estado: " + EstadoDe(s) + (string.IsNullOrEmpty(nota) ? "" : " (" + nota + ")") +
               (s != null && s.verification_status == Pendientes ? "\n" + TextoDeIdentidad(s) : "");
    }

    static RevisionDeIdentidad UltimaRevision(Solicitud s) =>
        s != null && s.identity_verifications != null && s.identity_verifications.Length > 0 ? s.identity_verifications[0] : null;

    public static string TextoDeIdentidad(Solicitud s)
    {
        string texto = ContratoBiometria.TextoParaAdministrador(UltimaRevision(s));
        if (!IdentidadConfirmada(s)) return texto + ". Todavía no podés aprobar ni rechazar: primero tiene que verificarla.";
        return DniDistinto(s) ? texto + ". No es el mismo DNI: no se puede aprobar." : texto;
    }

    // La verificación de identidad es obligatoria: sin el resultado de Didit no se puede resolver la cuenta
    public static bool IdentidadConfirmada(Solicitud s)
    {
        RevisionDeIdentidad r = UltimaRevision(s);
        return r != null && r.method == "biometrica" &&
               (r.identity_result == "aprobado" || r.identity_result == "dudoso" || r.identity_result == "rechazado");
    }

    static bool DniDistinto(Solicitud s) => UltimaRevision(s)?.dni_coincide == "no_coincide";

    // Con un resultado "rechazado" o con otro DNI solo se puede rechazar (o dejar en revisión)
    public static bool PuedeAprobar(Solicitud s) =>
        IdentidadConfirmada(s) && UltimaRevision(s).identity_result != "rechazado" && !DniDistinto(s);

    public static string Especialidad(Solicitud s)
    {
        if (s == null || s.professional_specialties == null || s.professional_specialties.Length == 0) return "-";
        var primera = s.professional_specialties[0];
        return primera.specialties == null || string.IsNullOrEmpty(primera.specialties.name) ? "-" : primera.specialties.name;
    }

    public static string Detalle(Solicitud s)
    {
        string nombre = s.users != null && !string.IsNullOrEmpty(s.users.name) ? s.users.name : "-";
        string mail = s.users != null && !string.IsNullOrEmpty(s.users.gmail) ? s.users.gmail : "-";
        return "Nombre: " + nombre + "\nEmail: " + mail + "\nDNI: " + (string.IsNullOrEmpty(s.dni) ? "-" : s.dni) +
               "\nMatrícula: " + (string.IsNullOrEmpty(s.license_number) ? "-" : s.license_number) +
               "\nEspecialidad: " + Especialidad(s) +
               "\n" + ContratoBiometria.TextoParaAdministrador(s.identity_verifications != null && s.identity_verifications.Length > 0 ? s.identity_verifications[0] : null);
    }

    public static string Contador(int indice, int total) =>
        total == 0 ? "Sin solicitudes pendientes" : "Solicitud " + (indice + 1) + " de " + total;

    // Las pendientes primero (son las que hay que atender), después por nombre
    public static Solicitud[] Ordenar(Solicitud[] solicitudes)
    {
        if (solicitudes == null) return new Solicitud[0];
        return solicitudes
            .OrderBy(s => s.verification_status == "pending" ? 0 : 1)
            .ThenBy(s => (s.users != null ? s.users.name : "") ?? "", StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static int Paginas(int total) => total <= 0 ? 1 : (total + FilasPorPagina - 1) / FilasPorPagina;

    public static string EstadoCorto(string estado)
    {
        switch (estado)
        {
            case "verified": return "Verificada";
            case "rejected": return "Rechazada";
            case "suspended": return "Suspendida";
            default: return "Pendiente";
        }
    }

    public static string TextoEstadisticas(Estadisticas e)
    {
        if (e == null) return "";
        return "Usuarios: " + e.users + "\nFamilias: " + e.families + "\nPerfiles de niños: " + e.profiles +
               (e.deleted_profiles > 0 ? " (eliminados " + e.deleted_profiles + ")" : "") +
               "\nProfesionales: " + e.professionals + "  (verificados " + e.verified + " · pendientes " + e.pending +
               " · rechazados " + e.rejected + ")";
    }

    public static string TextoPagina(int pagina, int total) => "Página " + (pagina + 1) + " de " + Paginas(total);

    public const string Pendientes = "pending";
    public const string Verificadas = "verified";

    public static Solicitud[] Filtrar(Solicitud[] solicitudes, string estado) =>
        (solicitudes ?? new Solicitud[0]).Where(s => s.verification_status == estado).ToArray();

    public static string TituloDeLista(string estado) =>
        estado == Verificadas ? "Profesionales verificados" : "Aprobar profesionales";

    public static string ListaVacia(string estado) =>
        estado == Verificadas ? "Todavía no hay profesionales verificados." : "No hay profesionales pendientes.";

    // Los datos del detalle, uno por renglón, cada uno con su botón de copiar
    public static readonly string[] Etiquetas = { "Nombre", "Email", "DNI", "Matrícula", "Especialidad" };

    public static string[] Valores(Solicitud s)
    {
        string Dato(string v) => string.IsNullOrEmpty(v) ? "-" : v;
        return new[]
        {
            Dato(s.users != null ? s.users.name : null),
            Dato(s.users != null ? s.users.gmail : null),
            Dato(s.dni),
            Dato(s.license_number),
            Especialidad(s),
        };
    }
}
