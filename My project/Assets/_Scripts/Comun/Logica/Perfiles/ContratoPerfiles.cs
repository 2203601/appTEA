using System;
using System.Linq;

// Pedidos sobre la tabla profiles y validación de los datos. No usa Unity.
public static class ContratoPerfiles
{
    public const int EdadMinima = 6;
    public const int EdadMaxima = 10;
    public const int LargoMaximoNombre = 40;

    public const string RutaCrear = "/rest/v1/profiles";

    // Se filtra por el adulto: un profesional vinculado también puede leer perfiles ajenos
    public static string RutaListar(string usuarioId) =>
        "/rest/v1/profiles?select=id,name,last_name,age,dni&user_id=eq." + Uri.EscapeDataString(usuarioId) +
        "&order=created_at.asc";

    // Devuelve null si los datos se pueden guardar, o el mensaje para mostrar
    public static string Validar(string nombre, string apellido, string edad, string dni)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return "Escribí el nombre.";
        if (nombre.Trim().Length > LargoMaximoNombre) return "El nombre es muy largo.";
        if (string.IsNullOrWhiteSpace(apellido)) return "Escribí el apellido.";
        if (apellido.Trim().Length > LargoMaximoNombre) return "El apellido es muy largo.";
        if (!int.TryParse((edad ?? "").Trim(), out int años) || años < EdadMinima || años > EdadMaxima)
            return "La edad tiene que estar entre " + EdadMinima + " y " + EdadMaxima + ".";

        string numero = NormalizarDni(dni);
        if (numero != null && (numero.Length < 7 || numero.Length > 8 || !numero.All(c => c >= '0' && c <= '9')))
            return "El DNI tiene que tener 7 u 8 números.";
        return null;
    }

    // Sin puntos ni espacios; null si quedó vacío (el DNI es opcional)
    public static string NormalizarDni(string dni)
    {
        string limpio = (dni ?? "").Replace(".", "").Replace(" ", "");
        return limpio.Length == 0 ? null : limpio;
    }

    public static string CuerpoCrear(string usuarioId, string nombre, string apellido, int edad, string dni) =>
        "{\"user_id\":" + ContratoSubida.Texto(usuarioId) + "," + Datos(nombre, apellido, edad, dni) + "}";

    // Editar no manda user_id: el perfil sigue siendo del mismo adulto
    public static string CuerpoEditar(string nombre, string apellido, int edad, string dni) =>
        "{" + Datos(nombre, apellido, edad, dni) + "}";

    static string Datos(string nombre, string apellido, int edad, string dni)
    {
        string numero = NormalizarDni(dni);
        return "\"name\":" + ContratoSubida.Texto(nombre.Trim()) +
               ",\"last_name\":" + ContratoSubida.Texto(apellido.Trim()) +
               ",\"age\":" + edad +
               ",\"dni\":" + (numero == null ? "null" : ContratoSubida.Texto(numero));
    }

    // Editar (PATCH) y eliminar (DELETE) un perfil. La base solo deja hacerlo al adulto dueño del perfil;
    // al eliminarlo se borran también sus partidas y las vinculaciones con profesionales.
    public static string RutaModificar(string perfilId) =>
        "/rest/v1/profiles?id=eq." + Uri.EscapeDataString(perfilId);

    // Nombre y apellido (los perfiles creados antes del apellido muestran solo el nombre)
    public static string NombreCompleto(string nombre, string apellido)
    {
        string n = (nombre ?? "").Trim();
        string a = (apellido ?? "").Trim();
        return a.Length == 0 ? n : (n.Length == 0 ? a : n + " " + a);
    }

    // Un perfil por id: sirve para la familia y para el profesional vinculado (la base decide si lo puede ver)
    public static string RutaPerfil(string perfilId) =>
        "/rest/v1/profiles?select=id,name,last_name,age&id=eq." + Uri.EscapeDataString(perfilId);

    public static string MensajeDeError(int codigoHttp)
    {
        if (codigoHttp == 0) return "No hay conexión. Revisá internet y probá de nuevo.";
        if (codigoHttp == 401) return "La sesión venció. Cerrá sesión y volvé a ingresar.";
        return "No se pudo completar. Probá de nuevo más tarde.";
    }
}
