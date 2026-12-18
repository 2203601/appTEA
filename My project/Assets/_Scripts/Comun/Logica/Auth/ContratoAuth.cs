using System;
using System.Text.RegularExpressions;

// Pedidos a Supabase Auth y cómo interpretar sus respuestas. No usa Unity, así se puede probar sin escenas.
public static class ContratoAuth
{
    public const string RutaRegistro = "/auth/v1/signup";
    public const string RutaIngreso = "/auth/v1/token?grant_type=password";
    public const string RutaRenovacion = "/auth/v1/token?grant_type=refresh_token";
    public const string RutaSalida = "/auth/v1/logout";
    public const string RutaRecuperar = "/auth/v1/recover";
    public const string RutaVerificar = "/auth/v1/verify";
    public const string RutaUsuario = "/auth/v1/user";

    public const int LargoMinimoContrasena = 6;   // el mínimo por defecto de Supabase

    // Devuelve null si los datos se pueden enviar, o el mensaje para mostrar
    public static string ValidarDatos(string email, string contrasena)
    {
        string problema = ValidarEmail(email);
        if (problema != null) return problema;
        if (string.IsNullOrEmpty(contrasena)) return "Escribí tu contraseña.";
        if (contrasena.Length < LargoMinimoContrasena)
            return "La contraseña necesita al menos " + LargoMinimoContrasena + " caracteres.";
        return null;
    }

    // Para crear la cuenta la contraseña se escribe dos veces
    public static string ValidarRegistro(string email, string contrasena, string repetida)
    {
        string problema = ValidarDatos(email, contrasena);
        if (problema != null) return problema;
        return contrasena == repetida ? null : "Las contraseñas no coinciden. Escribilas de nuevo.";
    }

    public static string ValidarEmail(string email) =>
        string.IsNullOrWhiteSpace(email) || !Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$")
            ? "Escribí un correo válido." : null;

    // Recuperar la contraseña: el correo trae un código de números (6 por defecto en Supabase, hasta 10)
    public static string NormalizarCodigo(string codigo) =>
        Regex.Replace(codigo ?? "", @"\s", "");

    public static string ValidarRecuperacion(string codigo, string contrasena, string repetida)
    {
        if (!Regex.IsMatch(NormalizarCodigo(codigo), @"^\d{6,10}$")) return "Escribí el código que te llegó por correo.";
        if (string.IsNullOrEmpty(contrasena)) return "Escribí la contraseña nueva.";
        if (contrasena.Length < LargoMinimoContrasena)
            return "La contraseña necesita al menos " + LargoMinimoContrasena + " caracteres.";
        return contrasena == repetida ? null : "Las contraseñas no coinciden. Escribilas de nuevo.";
    }

    public static string CuerpoRecuperar(string email) =>
        "{\"email\":" + Texto(email.Trim()) + "}";

    public static string CuerpoVerificarRecuperacion(string email, string codigo) =>
        "{\"type\":\"recovery\",\"email\":" + Texto(email.Trim()) + ",\"token\":" + Texto(NormalizarCodigo(codigo)) + "}";

    public static string CuerpoNuevaContrasena(string contrasena) =>
        "{\"password\":" + Texto(contrasena) + "}";

    public static string CuerpoRegistro(string email, string contrasena, string nombre) =>
        "{\"email\":" + Texto(email.Trim()) + ",\"password\":" + Texto(contrasena) +
        ",\"data\":{\"name\":" + Texto((nombre ?? "").Trim()) + "}}";

    public static string CuerpoIngreso(string email, string contrasena) =>
        "{\"email\":" + Texto(email.Trim()) + ",\"password\":" + Texto(contrasena) + "}";

    public static string CuerpoRenovacion(string tokenRenovacion) =>
        "{\"refresh_token\":" + Texto(tokenRenovacion) + "}";

    // null si la respuesta no trae una sesión (por ejemplo, un registro que espera la confirmación del correo)
    public static SesionUsuario CrearSesion(RespuestaSesion r, DateTime ahora)
    {
        if (r == null || string.IsNullOrEmpty(r.access_token) || string.IsNullOrEmpty(r.refresh_token)) return null;

        return new SesionUsuario
        {
            TokenAcceso = r.access_token,
            TokenRenovacion = r.refresh_token,
            VenceEn = ahora.AddSeconds(r.expires_in),
            UsuarioId = r.user != null ? r.user.id : null,
            Email = r.user != null ? r.user.email : null
        };
    }

    // La sesión guardada dejó de servir: hay que volver a ingresar.
    // Sin red o con el servidor caído (otros códigos) se conserva para reintentar.
    public static bool SesionPerdida(int codigoHttp) =>
        codigoHttp == 400 || codigoHttp == 401 || codigoHttp == 403;

    // Con la confirmación de correo activada, registrar un correo que ya tiene cuenta "sale bien" pero
    // el usuario vuelve sin identidades. Se avisa igual, porque no va a llegar ningún correo.
    public static bool CorreoYaRegistrado(string respuesta)
    {
        if (string.IsNullOrEmpty(respuesta)) return false;
        return Regex.IsMatch(respuesta, "\"identities\"\\s*:\\s*\\[\\s*\\]");
    }

    public const string MensajeCorreoYaRegistrado = "Ese correo ya tiene una cuenta. Probá iniciar sesión.";

    // Mensaje en español para el adulto. codigoHttp 0 = no hubo respuesta del servidor.
    public static string MensajeDeError(int codigoHttp, RespuestaError error)
    {
        if (codigoHttp == 0) return "No hay conexión. Revisá internet y probá de nuevo.";

        switch (error != null ? error.error_code : null)
        {
            case "invalid_credentials": return "El correo o la contraseña no son correctos. Revisalos y probá de nuevo.";
            case "email_not_confirmed": return "Falta confirmar el correo. Revisá tu bandeja de entrada.";
            case "user_already_exists":
            case "email_exists": return "Ese correo ya tiene una cuenta. Probá iniciar sesión.";
            case "weak_password": return "La contraseña es muy débil. Probá con una más larga.";
            case "email_address_invalid":
            case "validation_failed": return "Revisá el correo y la contraseña, por favor.";
            case "signup_disabled": return "Por el momento no se pueden crear cuentas.";
            case "otp_expired": return "El código venció o no es correcto. Pedí uno nuevo.";
            case "same_password": return "La contraseña nueva tiene que ser distinta de la anterior.";
            case "over_email_send_rate_limit":
            case "over_request_rate_limit": return "Hubo demasiados intentos. Esperá unos minutos.";
        }

        if (codigoHttp == 429) return "Hubo demasiados intentos. Esperá unos minutos.";
        return "No se pudo completar. Probá de nuevo más tarde.";
    }

    static string Texto(string texto) => ContratoSubida.Texto(texto);
}
