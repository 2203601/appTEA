using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

// Fecha de nacimiento con tres listas (día, mes y año), para elegirla sin escribir.
// Mientras no se eligió, cada lista muestra su título ("Día", "Mes", "Año"), que no es una opción.
// Los días se ajustan al mes y al año elegidos.
public class SelectorFecha : MonoBehaviour
{
    [SerializeField] private Dropdown dia;
    [SerializeField] private Dropdown mes;
    [SerializeField] private Dropdown anio;

    static readonly string[] Meses =
    {
        "Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio",
        "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre",
    };

    int[] años = new int[0];
    bool listo;
    bool diaElegido, mesElegido, anioElegido;

    void Preparar()
    {
        if (listo) return;
        listo = true;
        Opciones(mes, Meses);
        dia.onValueChanged.AddListener(_ => Elegido(dia));
        mes.onValueChanged.AddListener(_ => Elegido(mes));
        anio.onValueChanged.AddListener(_ => Elegido(anio));
    }

    // Lo llama OpcionDeFecha al tocar una opción, y también cada lista cuando cambia su valor
    public void Elegido(Dropdown lista)
    {
        if (lista == dia) diaElegido = true;
        else if (lista == mes) mesElegido = true;
        else if (lista == anio) anioElegido = true;
        lista.RefreshShownValue();
        if (lista != dia) AjustarDias();
        Titulos();
    }

    // Años que se ofrecen, del más reciente al más viejo
    public void UsarAños(int[] lista)
    {
        Preparar();
        int elegido = Año;
        años = lista;
        Opciones(anio, años.Select(a => a.ToString()));
        int lugar = Array.IndexOf(años, elegido);
        if (lugar < 0) anioElegido = false;
        anio.SetValueWithoutNotify(Math.Max(lugar, 0));
        AjustarDias();
        Titulos();
    }

    // DD/MM/AAAA, o "" si falta elegir algo
    public string Texto => diaElegido && mesElegido && anioElegido
        ? ContratoPerfiles.TextoFecha(dia.value + 1, mes.value + 1, Año)
        : "";

    // Recibe DD/MM/AAAA; con "" queda sin elegir
    public void Poner(string texto)
    {
        Preparar();
        DateTime? fecha = ContratoPerfiles.LeerFecha(texto);
        diaElegido = mesElegido = anioElegido = fecha != null;
        if (fecha == null)
        {
            mes.SetValueWithoutNotify(0);
            anio.SetValueWithoutNotify(0);
            AjustarDias();
            dia.SetValueWithoutNotify(0);
            Titulos();
            return;
        }
        // Un año fuera de la lista (por ejemplo, una fecha vieja) se agrega para poder mostrarlo
        if (!años.Contains(fecha.Value.Year))
            UsarAños(años.Append(fecha.Value.Year).OrderByDescending(a => a).ToArray());
        mes.SetValueWithoutNotify(fecha.Value.Month - 1);
        anio.SetValueWithoutNotify(Array.IndexOf(años, fecha.Value.Year));
        anioElegido = true;
        AjustarDias();
        dia.SetValueWithoutNotify(fecha.Value.Day - 1);
        Titulos();
    }

    int Año => anio.value >= 0 && anio.value < años.Length ? años[anio.value] : 0;

    // Por si algún toque no avisó: los días siempre coinciden con el mes y el año que se ven
    void Update()
    {
        if (listo && dia.options.Count != CantidadDeDias) AjustarDias();
    }

    int CantidadDeDias => mesElegido ? DateTime.DaysInMonth(anioElegido ? Año : 2000, mes.value + 1) : 31;

    // 31 días hasta que se elija el mes; si el día elegido ya no existe, queda el último del mes
    void AjustarDias()
    {
        int cantidad = CantidadDeDias;
        if (dia.options.Count == cantidad) return;
        dia.Hide();   // si estaba abierta, tiene las opciones viejas (cerrada, no hace nada)
        int elegido = Math.Min(dia.value, cantidad - 1);
        Opciones(dia, Enumerable.Range(1, cantidad).Select(d => d.ToString()));
        dia.SetValueWithoutNotify(elegido);
        Titulos();
    }

    // Al aparecer por primera vez, cada lista escribe su valor en su Start, después de que el selector puso
    // los títulos: se vuelven a poner un cuadro más tarde
    void OnEnable()
    {
        if (listo) StartCoroutine(TitulosDespues());
    }

    System.Collections.IEnumerator TitulosDespues()
    {
        yield return null;
        Titulos();
    }

    // Unity escribe el valor en cada lista: donde todavía no se eligió, se pone el título
    void Titulos()
    {
        dia.RefreshShownValue();
        mes.RefreshShownValue();
        anio.RefreshShownValue();
        if (!diaElegido) dia.captionText.text = "Día";
        if (!mesElegido) mes.captionText.text = "Mes";
        if (!anioElegido) anio.captionText.text = "Año";
    }

    static void Opciones(Dropdown lista, IEnumerable<string> valores)
    {
        lista.ClearOptions();
        lista.AddOptions(valores.ToList());
    }
}
