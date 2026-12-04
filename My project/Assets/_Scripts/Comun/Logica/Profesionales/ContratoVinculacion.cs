using System;
using System.Linq;

// Panel del profesional verificado: pacientes vinculados y canje del código que genera la familia. No usa Unity.
[Serializable]
public class PerfilBasico
{
    public string id;
    public string name;
    public string last_name;
    public string birth_date;
}

[Serializable]
public class Asignacion
{
    public string id;
    public PerfilBasico profiles;
}

[Serializable]
public class ListaDeAsignaciones
{
    public Asignacion[] items;
}

[Serializable]
public class FilaNombre
{
    public string name;
}

[Serializable]
public class ListaDeNombres
{
    public FilaNombre[] items;
}

[Serializable]
public class ListaDeEspecialidades
{
    public EspecialidadDeSolicitud[] items;
}

// Lo que devuelve redeem_link_code: {ok, error, assignment_id}
[Serializable]
public class RespuestaCodigo
{
    public bool ok;
    public string error;
    public string assignment_id;
}

// Lado de la familia: un profesional vinculado a uno de sus perfiles (lo devuelve my_linked_professionals,
// que expone solo nombre y matrícula, nunca el DNI ni el correo)
[Serializable]
public class VinculoFamilia
{
    public string assignment_id;
    public string profile_id;
    public string professional_name;
    public string license_number;
    public string verification_status;
    public string assigned_at;
}

[Serializable]
public class ListaDeVinculos
{
    public VinculoFamilia[] items;
}

// Lo que devuelve create_link_code: el código para pasarle al profesional y hasta cuándo sirve
[Serializable]
public class CodigoGenerado
{
    public string code;
    public string valid_until;
}

[Serializable]
public class ListaDeCodigos
{
    public CodigoGenerado[] items;
}

public static class ContratoVinculacion
{
    public const string RutaVinculos = "/rest/v1/rpc/my_linked_professionals";
    public const string RutaGenerar = "/rest/v1/rpc/create_link_code";
    public const string RutaRevocar = "/rest/v1/rpc/revoke_assignment";
    public const string CuerpoVacio = "{}";
    public const int VinculosVisibles = 4;

    public static string CuerpoGenerar(string perfilId) => "{\"p_profile\":" + ContratoSubida.Texto(perfilId) + "}";

    public static string CuerpoRevocar(string asignacionId) => "{\"p_assignment\":" + ContratoSubida.Texto(asignacionId) + "}";

    public static VinculoFamilia[] DelPerfil(VinculoFamilia[] vinculos, string perfilId) =>
        (vinculos ?? new VinculoFamilia[0]).Where(v => v != null && v.profile_id == perfilId).ToArray();

    public static string TextoVinculo(VinculoFamilia v) =>
        (string.IsNullOrWhiteSpace(v.professional_name) ? "Profesional" : v.professional_name.Trim()) +
        " · Matrícula " + (string.IsNullOrEmpty(v.license_number) ? "-" : v.license_number);

    // La base guarda la hora en UTC; se muestra en la hora del dispositivo
    public static string Vencimiento(string iso, TimeZoneInfo zona)
    {
        string fecha = FormatoPanel.Fecha(iso, zona);
        return fecha == "-" ? "Vence en 24 horas." : "Vence el " + fecha + ".";
    }

    public const string RutaCanjear = "/rest/v1/rpc/redeem_link_code";
    public const int LargoCodigo = 10;

    public static string RutaNombre(string usuarioId) =>
        "/rest/v1/users?select=name&id=eq." + Uri.EscapeDataString(usuarioId);

    public static string RutaEspecialidades(string profesionalId) =>
        "/rest/v1/professional_specialties?select=specialties(name)&professional_id=eq." + Uri.EscapeDataString(profesionalId);

    public static string RutaPacientes(string profesionalId) =>
        "/rest/v1/professional_assignments?select=id,profiles(id,name,last_name,birth_date)&status=eq.active&professional_id=eq." +
        Uri.EscapeDataString(profesionalId);

    // El código se muestra como A1B2C-3D4E5: se ignoran los guiones y los espacios
    public static string NormalizarCodigo(string codigo) =>
        new string((codigo ?? "").Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    public static string ValidarCodigo(string codigo) =>
        NormalizarCodigo(codigo).Length == LargoCodigo
            ? null
            : "El código tiene 10 letras y números (por ejemplo A1B2C-3D4E5).";

    public static string CuerpoCanjear(string codigo) =>
        "{\"p_code\":" + ContratoSubida.Texto(NormalizarCodigo(codigo)) + "}";

    public static string MensajeCanje(RespuestaCodigo r)
    {
        if (r == null) return "No pudimos vincular. Probá de nuevo.";
        if (r.ok) return "¡Listo! El paciente quedó vinculado.";
        switch (r.error)
        {
            case "invalid_or_expired_code": return "El código no es válido o ya venció. Pedile a la familia uno nuevo.";
            case "too_many_attempts": return "Demasiados intentos. Probá de nuevo en 15 minutos.";
            case "not_verified_professional": return "Tu cuenta todavía no está verificada.";
            default: return "No pudimos vincular. Probá de nuevo.";
        }
    }

    public static string Saludo(string nombre) =>
        string.IsNullOrWhiteSpace(nombre) ? "¡Hola!" : "¡Hola, " + nombre.Trim() + "!";

    public static string Datos(string especialidad, string matricula) =>
        (string.IsNullOrEmpty(especialidad) ? "" : especialidad + " · ") + "Matrícula " + matricula;

    public static string TextoPaciente(PerfilBasico p) => TextoPaciente(p, DateTime.Today);

    public static string TextoPaciente(PerfilBasico p, DateTime hoy)
    {
        if (p == null) return "-";
        int años = ContratoPerfiles.EdadDe(p.birth_date, hoy);
        return NombreDe(p) + (años >= 0 ? " · " + años + (años == 1 ? " año" : " años") : "");
    }

    static string NombreDe(PerfilBasico p)
    {
        string completo = ContratoPerfiles.NombreCompleto(p.name, p.last_name);
        return completo.Length == 0 ? "-" : completo;
    }

    public const int PacientesPorPagina = 5;

    public static int PaginasDePacientes(int total) => total <= 0 ? 1 : (total + PacientesPorPagina - 1) / PacientesPorPagina;

    public static Asignacion[] Ordenar(Asignacion[] asignaciones) =>
        (asignaciones ?? new Asignacion[0])
            .Where(a => a != null && a.profiles != null)
            .OrderBy(a => ContratoPerfiles.NombreCompleto(a.profiles.name, a.profiles.last_name), StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
