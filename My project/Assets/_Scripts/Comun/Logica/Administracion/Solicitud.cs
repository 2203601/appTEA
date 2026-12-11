using System;

// Una solicitud de verificación: un profesional con sus datos de contacto y su especialidad.
// Los nombres coinciden con la base (PostgREST), así los lee JsonUtility.
[Serializable]
public class UsuarioBasico
{
    public string name;
    public string gmail;
}

[Serializable]
public class NombreEspecialidad
{
    public string name;
}

[Serializable]
public class EspecialidadDeSolicitud
{
    public NombreEspecialidad specialties;
}

[Serializable]
public class Solicitud
{
    public string id;
    public string dni;
    public string license_number;
    public string verification_status;
    public UsuarioBasico users;
    public EspecialidadDeSolicitud[] professional_specialties;
}

[Serializable]
public class ListaDeSolicitudes
{
    public Solicitud[] items;
}

[Serializable]
public class FilaRol
{
    public string role;
}

[Serializable]
public class ListaDeRoles
{
    public FilaRol[] items;
}

// Números para la pantalla de inicio del administrador (los calcula la función admin_stats)
[Serializable]
public class Estadisticas
{
    public int users;
    public int families;
    public int professionals;
    public int pending;
    public int verified;
    public int rejected;
    public int suspended;
    public int profiles;
    public int deleted_profiles;   // solo se registra la fecha del borrado, sin datos del niño
}
