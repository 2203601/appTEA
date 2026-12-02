using System;

// Datos de un profesional. Los nombres coinciden con la base y con Supabase Auth, así los lee JsonUtility.
[Serializable]
public class Profesional
{
    public string id;
    public string license_number;
    public string verification_status;
}

[Serializable]
public class ListaDeProfesionales
{
    public Profesional[] items;
}

// Lo que se escribió al crear la cuenta queda en los datos del usuario hasta poder guardarlo en la base
[Serializable]
public class MetadatosUsuario
{
    public string name;
    public string account;
    public string dni;
    public string license;
    public string specialty;
}

[Serializable]
public class UsuarioConDatos
{
    public MetadatosUsuario user_metadata;
}

[Serializable]
public class FilaConId
{
    public string id;
}

[Serializable]
public class ListaConId
{
    public FilaConId[] items;
}
