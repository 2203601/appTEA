using System;
using System.Collections;
using UnityEngine;

// Averigua si la cuenta es de un profesional y, la primera vez, completa su registro en la base.
public static class ServicioProfesional
{
    // alTerminar recibe (profesional, null), (null, null) si es una cuenta de familia, o (null, mensaje de error)
    public static IEnumerator Resolver(Action<Profesional, string> alTerminar)
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion)
        {
            alTerminar(null, ContratoPerfiles.MensajeDeError(401));
            yield break;
        }
        string usuario = auth.Sesion.UsuarioId;

        int codigo = 0;
        string texto = "";
        void Guardar(int c, string t) { codigo = c; texto = t; }

        yield return PedidoSupabase.Enviar(ContratoProfesionales.RutaPropio(usuario), null, Guardar);
        if (!PedidoSupabase.Exito(codigo)) { alTerminar(null, ContratoPerfiles.MensajeDeError(codigo)); yield break; }
        var propios = PedidoSupabase.LeerLista<ListaDeProfesionales>(texto).items;
        Profesional profesional = propios.Length > 0 ? propios[0] : null;

        yield return PedidoSupabase.Enviar(ContratoProfesionales.RutaUsuario, null, Guardar);
        if (!PedidoSupabase.Exito(codigo)) { alTerminar(profesional, profesional == null ? ContratoPerfiles.MensajeDeError(codigo) : null); yield break; }
        MetadatosUsuario datos = JsonUtility.FromJson<UsuarioConDatos>(texto).user_metadata;

        if (profesional == null)
        {
            if (!ContratoProfesionales.EsRegistroDeProfesional(datos)) { alTerminar(null, null); yield break; }

            yield return PedidoSupabase.Enviar(ContratoProfesionales.RutaCrear,
                ContratoProfesionales.CuerpoCrear(usuario, datos), Guardar);
            if (!PedidoSupabase.Exito(codigo)) { alTerminar(null, ContratoPerfiles.MensajeDeError(codigo)); yield break; }
            profesional = PedidoSupabase.LeerLista<ListaDeProfesionales>(texto).items[0];
        }

        // La especialidad se guarda aparte; si ya estaba, la base rechaza el duplicado y no pasa nada
        if (datos != null && !string.IsNullOrEmpty(datos.specialty))
        {
            yield return PedidoSupabase.Enviar(ContratoProfesionales.RutaEspecialidad(datos.specialty), null, Guardar);
            if (PedidoSupabase.Exito(codigo))
            {
                var filas = PedidoSupabase.LeerLista<ListaConId>(texto).items;
                if (filas.Length > 0)
                    yield return PedidoSupabase.Enviar(ContratoProfesionales.RutaAsignarEspecialidad + "?on_conflict=professional_id,specialty_id",
                        ContratoProfesionales.CuerpoEspecialidad(profesional.id, filas[0].id), Guardar);
            }
        }

        alTerminar(profesional, null);
    }
}
