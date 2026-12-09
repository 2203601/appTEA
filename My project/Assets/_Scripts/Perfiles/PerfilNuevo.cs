// El perfil que se acaba de crear y todavía tiene que elegir sus colores (escena ColoresIniciales).
public static class PerfilNuevo
{
    public static string Id { get; private set; } = "";
    public static string Nombre { get; private set; } = "";
    public static bool Hay => Id.Length > 0;

    public static void Empezar(string id, string nombre)
    {
        Id = id;
        Nombre = nombre;
    }

    public static void Terminar() => Id = "";
}
