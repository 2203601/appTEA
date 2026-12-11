using System;
using System.IO;
using UnityEngine;

// Entrega un documento PDF (reporte, reporte de egreso, copia del profesional). Nada se guarda en la base.
// - En la tablet (Android 10 o más): lo guarda en Descargas/Amancay y lo abre con el lector de PDF.
// - En el editor u otras plataformas: lo guarda en la carpeta de la app y lo abre.
public static class Exportar
{
    // Devuelve el mensaje para mostrar
    public static string Entregar(string nombreArchivo, byte[] pdf)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            GuardarEnDescargas(nombreArchivo, pdf);
            return "Listo: el PDF quedó en Descargas.";
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Exportar] No se pudo guardar en Descargas: " + e.Message);
        }
#endif
        try
        {
            string carpeta = Path.Combine(Application.persistentDataPath, "Exportados");
            Directory.CreateDirectory(carpeta);
            string ruta = Path.Combine(carpeta, nombreArchivo);
            File.WriteAllBytes(ruta, pdf);
            Debug.Log("[Exportar] Guardado en " + ruta);
            Application.OpenURL(new Uri(ruta).AbsoluteUri);
            return "Listo: se abrió el PDF.";
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Exportar] No se pudo guardar el PDF: " + e.Message);
            return "No se pudo guardar el PDF.";
        }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    // MediaStore: escribe en Descargas sin pedir permisos y deja abrir el archivo con otra app
    static void GuardarEnDescargas(string nombreArchivo, byte[] pdf)
    {
        using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
        using var actividad = unity.GetStatic<AndroidJavaObject>("currentActivity");
        using var resolver = actividad.Call<AndroidJavaObject>("getContentResolver");
        using var valores = new AndroidJavaObject("android.content.ContentValues");
        valores.Call("put", "_display_name", nombreArchivo);
        valores.Call("put", "mime_type", "application/pdf");
        valores.Call("put", "relative_path", "Download/Amancay");
        using var descargas = new AndroidJavaClass("android.provider.MediaStore$Downloads");
        using var coleccion = descargas.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI");
        using var uri = resolver.Call<AndroidJavaObject>("insert", coleccion, valores);
        if (uri == null) throw new Exception("MediaStore no creó el archivo");
        using (var salida = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
        {
            salida.Call("write", (sbyte[])(Array)pdf);   // Java recibe byte[] como sbyte[]
            salida.Call("close");
        }

        using var intencion = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW");
        intencion.Call<AndroidJavaObject>("setDataAndType", uri, "application/pdf");
        intencion.Call<AndroidJavaObject>("addFlags", 1 | 0x10000000);   // permiso de lectura + nueva tarea
        try { actividad.Call("startActivity", intencion); }
        catch (Exception e) { Debug.LogWarning("[Exportar] No hay app para abrir PDF: " + e.Message); }
    }
#endif
}
