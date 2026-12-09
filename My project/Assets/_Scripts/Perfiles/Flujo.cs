// Qué pantalla corresponde después de ingresar.
public static class Flujo
{
    public const string EscenaIngreso = "IniciarSesion";
    public const string EscenaPerfiles = "Perfiles";
    public const string EscenaInicio = "PantallaInicio";
    public const string EscenaSeguimiento = "Seguimiento";
    public const string EscenaProfesional = "Profesional";
    public const string EscenaAdministrador = "Administrador";
    public const string EscenaVinculacion = "Vinculacion";
    public const string EscenaAjustes = "Ajustes";
    public const string EscenaArmario = "Armario";
    public const string EscenaTienda = "Tienda";
    public const string EscenaColoresIniciales = "ColoresIniciales";

    // Con un perfil ya elegido va directo al inicio; si no, primero hay que elegirlo o crearlo
    public static string EscenaTrasIngreso()
    {
        var servicio = ServicioAutenticacion.Instancia;
        if (servicio == null || !servicio.HaySesion) return EscenaIngreso;

        if (TipoDeCuenta.EsAdministrador(servicio.Sesion.UsuarioId)) return EscenaAdministrador;
        if (TipoDeCuenta.EsProfesional(servicio.Sesion.UsuarioId)) return EscenaProfesional;

        bool hayPerfil = PerfilElegido.Obtener(servicio.Sesion.UsuarioId) != System.Guid.Empty;
        return hayPerfil ? EscenaInicio : EscenaPerfiles;
    }
}
