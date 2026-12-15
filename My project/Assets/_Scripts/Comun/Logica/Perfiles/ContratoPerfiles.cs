using System;
using System.Globalization;
using System.Linq;

// Pedidos sobre la tabla profiles y validación de los datos. No usa Unity.
public static class ContratoPerfiles
{
    public const int EdadMinima = 6;
    public const int EdadMaxima = 10;
    public const int EdadMaximaAlEditar = 18;   // el perfil sigue sirviendo después de los 10 años
    public const int LargoMaximoNombre = 40;
    public const int MaximoPerfiles = 5;   // por cuenta; es lo que entra en la lista sin achicar demasiado los botones

    // null si se puede crear otro perfil, o el mensaje para mostrar
    public static string ValidarCantidad(int perfilesActuales) =>
        perfilesActuales >= MaximoPerfiles ? "Llegaste al máximo de " + MaximoPerfiles + " perfiles." : null;

    public const string RutaCrear = "/rest/v1/profiles";

    // Se filtra por el adulto: un profesional vinculado también puede leer perfiles ajenos
    public static string RutaListar(string usuarioId) =>
        "/rest/v1/profiles?select=id,name,last_name,birth_date,dni,pet_name,pet_appearance,daily_time_limit,accessibility_config(color_palette,intensity,sound_enabled,volume)&user_id=eq." + Uri.EscapeDataString(usuarioId) +
        "&order=created_at.asc";

    // Devuelve null si los datos se pueden guardar, o el mensaje para mostrar.
    // El rango de 6 a 10 años se exige solo al crear el perfil (nuevo = true).
    public static string Validar(string nombre, string apellido, string nacimiento, string dni, DateTime hoy, bool nuevo)
    {
        if (string.IsNullOrWhiteSpace(nombre)) return "Escribí el nombre.";
        if (nombre.Trim().Length > LargoMaximoNombre) return "El nombre es muy largo.";
        if (string.IsNullOrWhiteSpace(apellido)) return "Escribí el apellido.";
        if (apellido.Trim().Length > LargoMaximoNombre) return "El apellido es muy largo.";
        DateTime? fecha = LeerFecha(nacimiento);
        if (fecha == null)
            return string.IsNullOrWhiteSpace(nacimiento) ? "Elegí la fecha de nacimiento." : "Esa fecha no existe. Revisá el día y el mes.";
        if (fecha.Value > hoy.Date) return "La fecha de nacimiento no puede ser posterior a hoy.";
        int años = Edad(fecha.Value, hoy);
        if (nuevo && (años < EdadMinima || años > EdadMaxima))
            return "Para crear el perfil, el niño o la niña tiene que tener entre " + EdadMinima + " y " + EdadMaxima + " años.";
        if (años > EdadMaximaAlEditar) return "Revisá la fecha de nacimiento.";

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

    public static string CuerpoCrear(string usuarioId, string nombre, string apellido, DateTime nacimiento, string dni) =>
        "{\"user_id\":" + ContratoSubida.Texto(usuarioId) + "," + Datos(nombre, apellido, nacimiento, dni) + "}";

    // Editar no manda user_id: el perfil sigue siendo del mismo adulto
    public static string CuerpoEditar(string nombre, string apellido, DateTime nacimiento, string dni) =>
        "{" + Datos(nombre, apellido, nacimiento, dni) + "}";

    static string Datos(string nombre, string apellido, DateTime nacimiento, string dni)
    {
        string numero = NormalizarDni(dni);
        return "\"name\":" + ContratoSubida.Texto(nombre.Trim()) +
               ",\"last_name\":" + ContratoSubida.Texto(apellido.Trim()) +
               ",\"birth_date\":" + ContratoSubida.Texto(nacimiento.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)) +
               ",\"dni\":" + (numero == null ? "null" : ContratoSubida.Texto(numero));
    }

    // Editar (PATCH) y eliminar (DELETE) un perfil. La base solo deja hacerlo al adulto dueño del perfil;
    // al eliminarlo se borran también sus partidas y las vinculaciones con profesionales.
    public static string RutaModificar(string perfilId) =>
        "/rest/v1/profiles?id=eq." + Uri.EscapeDataString(perfilId);

    // El fondo y la intensidad van en accessibility_config (una fila por perfil: si ya está, se actualiza)
    public const string RutaColores = "/rest/v1/accessibility_config?on_conflict=profile_id";

    public static string CuerpoColores(string perfilId, string fondo, string intensidad) =>
        "{\"profile_id\":" + ContratoSubida.Texto(perfilId) +
        ",\"color_palette\":" + ContratoSubida.Texto(fondo) +
        ",\"intensity\":" + ContratoSubida.Texto(intensidad) + "}";

    // Lo mismo, con el sonido elegido (nivel de NivelDeSonido)
    public static string CuerpoColores(string perfilId, string fondo, string intensidad, int sonido) =>
        CuerpoColores(perfilId, fondo, intensidad).TrimEnd('}') +
        ",\"sound_enabled\":" + (NivelDeSonido.Activo(sonido) ? "true" : "false") +
        ",\"volume\":" + NivelDeSonido.VolumenParaGuardar(sonido) + "}";

    // Nombre y apellido (los perfiles creados antes del apellido muestran solo el nombre)
    public static string NombreCompleto(string nombre, string apellido)
    {
        string n = (nombre ?? "").Trim();
        string a = (apellido ?? "").Trim();
        return a.Length == 0 ? n : (n.Length == 0 ? a : n + " " + a);
    }

    // Un perfil por id: sirve para la familia y para el profesional vinculado (la base decide si lo puede ver)
    public static string RutaPerfil(string perfilId) =>
        "/rest/v1/profiles?select=id,name,last_name,birth_date&id=eq." + Uri.EscapeDataString(perfilId);

    // Lo que escribe el adulto: 15/03/2018, 15-3-2018, 15.03.2018 o 15032018. null si no es una fecha que exista.
    public static DateTime? LeerFecha(string texto)
    {
        string t = (texto ?? "").Trim();
        string[] partes = t.Split('/', '-', '.');
        if (partes.Length == 1 && t.Length == 8) partes = new[] { t.Substring(0, 2), t.Substring(2, 2), t.Substring(4) };
        if (partes.Length != 3 || partes[2].Length != 4) return null;
        if (!Numero(partes[0], out int dia) || !Numero(partes[1], out int mes) || !Numero(partes[2], out int año)) return null;
        if (año < 1900 || mes < 1 || mes > 12 || dia < 1 || dia > DateTime.DaysInMonth(año, mes)) return null;
        return new DateTime(año, mes, dia);
    }

    public static string TextoFecha(int dia, int mes, int año) =>
        dia.ToString("00") + "/" + mes.ToString("00") + "/" + año;

    // Años que ofrece el selector, del más reciente al más viejo. Al crear, solo los posibles para 6 a 10 años
    // (quien tiene 10 puede haber nacido hace 11 años calendario); al editar, hasta la edad máxima.
    public static int[] AñosParaElegir(DateTime hoy, bool nuevo)
    {
        int desde = hoy.Year - EdadMinima;
        int hasta = hoy.Year - (nuevo ? EdadMaxima + 1 : EdadMaximaAlEditar + 1);
        return Enumerable.Range(hasta, desde - hasta + 1).Reverse().ToArray();
    }

    static bool Numero(string s, out int valor) =>
        int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out valor);

    // Años cumplidos a la fecha "hoy". Quien nació un 29 de febrero los cumple el 1 de marzo en los años no bisiestos.
    public static int Edad(DateTime nacimiento, DateTime hoy)
    {
        int años = hoy.Year - nacimiento.Year;
        if (hoy.Month < nacimiento.Month || (hoy.Month == nacimiento.Month && hoy.Day < nacimiento.Day)) años--;
        return años;
    }

    // La base guarda la fecha como 2018-03-15
    public static DateTime? LeerFechaDeLaBase(string iso) =>
        DateTime.TryParseExact(iso ?? "", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime f)
            ? f : (DateTime?)null;

    // 2018-03-15 → 15/03/2018, para mostrarla en el formulario
    public static string FechaParaMostrar(string iso)
    {
        DateTime? f = LeerFechaDeLaBase(iso);
        return f == null ? "" : f.Value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    }

    // Edad calculada a partir de la fecha guardada; -1 si el perfil no tiene fecha
    public static int EdadDe(string iso, DateTime hoy)
    {
        DateTime? f = LeerFechaDeLaBase(iso);
        return f == null ? -1 : Edad(f.Value, hoy);
    }

    public static string MensajeDeError(int codigoHttp)
    {
        if (codigoHttp == 0) return "No hay conexión. Revisá internet y probá de nuevo.";
        if (codigoHttp == 401) return "La sesión venció. Cerrá sesión y volvé a ingresar.";
        return "No se pudo completar. Probá de nuevo más tarde.";
    }
}
