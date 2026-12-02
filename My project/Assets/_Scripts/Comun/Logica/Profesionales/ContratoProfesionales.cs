using System;
using System.Linq;

// Registro de profesionales: validación y pedidos a Supabase. No usa Unity.
public static class ContratoProfesionales
{
    public const string CuentaProfesional = "professional";
    public const int LargoMaximoMatricula = 20;

    // Tienen que coincidir con supabase/seed.sql
    public static readonly string[] Especialidades =
        { "Psicología", "Psicopedagogía", "Fonoaudiología", "Terapia ocupacional" };

    public const string RutaUsuario = "/auth/v1/user";
    public const string RutaCrear = "/rest/v1/professionals";
    public const string RutaAsignarEspecialidad = "/rest/v1/professional_specialties";

    public static string RutaPropio(string usuarioId) =>
        "/rest/v1/professionals?select=id,license_number,verification_status&user_id=eq." + Uri.EscapeDataString(usuarioId);

    public static string RutaEspecialidad(string nombre) =>
        "/rest/v1/specialties?select=id&name=eq." + Uri.EscapeDataString(nombre);

    // Devuelve null si los datos se pueden enviar, o el mensaje para mostrar
    public static string ValidarRegistro(string email, string contrasena, string repetida,
        string nombre, string dni, string matricula, string especialidad)
    {
        string problema = ContratoAuth.ValidarRegistro(email, contrasena, repetida);
        if (problema != null) return problema;

        if (string.IsNullOrWhiteSpace(nombre)) return "Escribí tu nombre y apellido.";
        if (ContratoPerfiles.NormalizarDni(dni) == null) return "Escribí tu DNI.";
        string numero = ContratoPerfiles.NormalizarDni(dni);
        if (numero.Length < 7 || numero.Length > 8 || !numero.All(c => c >= '0' && c <= '9'))
            return "El DNI tiene que tener 7 u 8 números.";

        string licencia = (matricula ?? "").Trim();
        if (licencia.Length == 0) return "Escribí tu matrícula.";
        if (licencia.Length > LargoMaximoMatricula) return "La matrícula es muy larga.";
        if (!Especialidades.Contains(especialidad)) return "Elegí una especialidad.";
        return null;
    }

    public static string CuerpoRegistro(string email, string contrasena, string nombre, string dni,
        string matricula, string especialidad) =>
        "{\"email\":" + Texto(email.Trim()) + ",\"password\":" + Texto(contrasena) +
        ",\"data\":{\"name\":" + Texto(nombre.Trim()) +
        ",\"account\":" + Texto(CuentaProfesional) +
        ",\"dni\":" + Texto(ContratoPerfiles.NormalizarDni(dni)) +
        ",\"license\":" + Texto(matricula.Trim()) +
        ",\"specialty\":" + Texto(especialidad) + "}}";

    // ¿La cuenta se creó como profesional y trae lo necesario para completar el registro?
    public static bool EsRegistroDeProfesional(MetadatosUsuario m) =>
        m != null && m.account == CuentaProfesional &&
        !string.IsNullOrEmpty(m.dni) && !string.IsNullOrEmpty(m.license);

    // La cuenta nace pendiente: la base no permite crearla con otro estado
    public static string CuerpoCrear(string usuarioId, MetadatosUsuario m) =>
        "{\"user_id\":" + Texto(usuarioId) + ",\"dni\":" + Texto(m.dni) + ",\"license_number\":" + Texto(m.license) + "}";

    public static string CuerpoEspecialidad(string profesionalId, string especialidadId) =>
        "{\"professional_id\":" + Texto(profesionalId) + ",\"specialty_id\":" + Texto(especialidadId) + "}";

    public static string Estado(string estado)
    {
        switch (estado)
        {
            case "verified": return "Verificada";
            case "rejected": return "Rechazada";
            case "suspended": return "Suspendida";
            default: return "Verificación pendiente";
        }
    }

    public static string Explicacion(string estado)
    {
        switch (estado)
        {
            case "verified": return "Ya podés vincularte con las familias que te compartan un código.";
            case "rejected": return "No pudimos verificar tus datos. Escribinos para revisarlos.";
            case "suspended": return "Tu cuenta está suspendida y no puede ver información de pacientes.";
            default: return "Estamos revisando tu identidad y tu matrícula. Todavía no podés ver pacientes.";
        }
    }

    static string Texto(string texto) => ContratoSubida.Texto(texto);
}
