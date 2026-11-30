// Dónde queda guardada la sesión, para no pedir el ingreso cada vez que se abre la app.
public interface IAlmacenDeSesion
{
    SesionUsuario Cargar();          // null si no hay ninguna
    void Guardar(SesionUsuario sesion);
    void Borrar();
}
