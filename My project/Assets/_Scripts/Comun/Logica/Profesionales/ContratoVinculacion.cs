using System;
using System.Linq;

// Panel del profesional verificado: pacientes vinculados y canje del código que genera la familia. No usa Unity.
[Serializable]
public class PerfilBasico
{
    public string id;
    public string name;
    public int age;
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

public static class ContratoVinculacion
{
    public const string RutaCanjear = "/rest/v1/rpc/redeem_link_code";
    public const int LargoCodigo = 10;

    public static string RutaNombre(string usuarioId) =>
        "/rest/v1/users?select=name&id=eq." + Uri.EscapeDataString(usuarioId);

    public static string RutaEspecialidades(string profesionalId) =>
        "/rest/v1/professional_specialties?select=specialties(name)&professional_id=eq." + Uri.EscapeDataString(profesionalId);

    public static string RutaPacientes(string profesionalId) =>
        "/rest/v1/professional_assignments?select=id,profiles(id,name,age)&status=eq.active&professional_id=eq." +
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

    public static string TextoPaciente(PerfilBasico p) =>
        p == null ? "-" : (string.IsNullOrEmpty(p.name) ? "-" : p.name) + (p.age > 0 ? " · " + p.age + " años" : "");

    public static Asignacion[] Ordenar(Asignacion[] asignaciones) =>
        (asignaciones ?? new Asignacion[0])
            .Where(a => a != null && a.profiles != null)
            .OrderBy(a => a.profiles.name ?? "", StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
