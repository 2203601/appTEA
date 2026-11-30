using System;

// Forma de las respuestas de Supabase Auth. Los nombres coinciden con el JSON (así los lee JsonUtility).
[Serializable]
public class RespuestaSesion
{
    public string access_token;
    public string refresh_token;
    public int expires_in;
    public UsuarioAuth user;
}

[Serializable]
public class UsuarioAuth
{
    public string id;
    public string email;
}

[Serializable]
public class RespuestaError
{
    public string error_code;
    public string msg;
}
