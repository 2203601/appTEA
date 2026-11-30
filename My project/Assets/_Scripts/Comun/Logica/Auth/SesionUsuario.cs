using System;

// La sesión iniciada de un adulto.
public class SesionUsuario
{
    // Se renueva un poco antes de vencer, para no mandar un token vencido
    static readonly TimeSpan Margen = TimeSpan.FromSeconds(60);

    public string TokenAcceso { get; set; }
    public string TokenRenovacion { get; set; }
    public DateTime VenceEn { get; set; }          // UTC
    public string UsuarioId { get; set; }
    public string Email { get; set; }

    public bool NecesitaRenovar(DateTime ahora) =>
        string.IsNullOrEmpty(TokenAcceso) || ahora >= VenceEn - Margen;
}
