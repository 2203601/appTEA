using System;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Escena Perfiles. Según cómo se abra: elegir qué niño va a jugar (ícono de usuario), editar o agregar
// perfiles, o personalizar los colores del perfil elegido (estas dos, desde el menú del adulto).
public class PantallaPerfiles : MonoBehaviour
{
    [Header("Lista")]
    [SerializeField] private GameObject panelElegir;
    [SerializeField] private Transform lista;
    [SerializeField] private Button plantilla;          // oculto: se copia uno por perfil
    [SerializeField] private Sprite[] estilosDeBoton;   // un color de botón para cada perfil (se repiten)
    [SerializeField] private Button botonAgregar;
    [SerializeField] private Button botonVolver;

    [Header("Nuevo perfil o edición")]
    [SerializeField] private GameObject panelCrear;
    [SerializeField] private InputField nombre;
    [SerializeField] private InputField apellido;
    [FormerlySerializedAs("edad")]
    [SerializeField] private SelectorFecha nacimiento;  // día, mes y año en tres listas
    [SerializeField] private InputField dni;
    [SerializeField] private Button botonGuardar;
    [SerializeField] private Button botonEliminar;       // solo al editar; pide un segundo toque para confirmar
    [SerializeField] private Button botonEgreso;         // solo al editar: reporte de egreso, para antes de eliminar
    [SerializeField] private Button botonCancelar;

    [Header("Personalizar")]
    [SerializeField] private GameObject panelColores;
    [SerializeField] private Button[] flechasAtras;      // en orden: fondo, intensidad y (si está) tiempo por día
    [SerializeField] private Button[] flechasAdelante;
    [SerializeField] private Text[] opciones;
    [SerializeField] private Button botonGuardarColores;
    [SerializeField] private Button botonCancelarColores;

    [Header("Común")]
    [SerializeField] private Text titulo;
    [SerializeField] private Text mensaje;
    [SerializeField] private Button botonCerrarSesion;   // solo si todavía no hay perfil elegido
    [SerializeField] private DinoQueResponde dino;

    string usuarioId;
    Adulto.EntradaAPerfiles entrada;
    Perfil[] perfiles = new Perfil[0];
    bool hayPerfiles;
    Perfil enEdicion;       // null: el formulario crea un perfil nuevo
    Perfil personalizado;   // perfil al que se le están eligiendo los colores
    bool porEliminar;
    string textoEliminar;
    readonly int[] colores = new int[5];   // fondo, intensidad, límite de tiempo, sonido y tarjetas (índice) que se están eligiendo
    bool ConSonido => ConLimite && opciones.Length > 3 && flechasAtras.Length > 3 && flechasAdelante.Length > 3;
    bool ConTarjetas => ConSonido && opciones.Length > 4 && flechasAtras.Length > 4 && flechasAdelante.Length > 4;
    bool ConLimite => opciones != null && opciones.Length > 2 && flechasAtras.Length > 2 && flechasAdelante.Length > 2;

    bool Editando => entrada == Adulto.EntradaAPerfiles.Editar;
    bool SinElegido => PerfilElegido.Obtener(usuarioId) == Guid.Empty;

    void Start()
    {
        var auth = ServicioAutenticacion.Instancia;
        if (auth == null || !auth.HaySesion)
        {
            SceneManager.LoadScene(Flujo.EscenaIngreso);
            return;
        }
        usuarioId = auth.Sesion.UsuarioId;
        entrada = Adulto.Entrada;
        Adulto.Entrada = Adulto.EntradaAPerfiles.Elegir;

        botonAgregar.onClick.AddListener(() =>
        {
            string limite = ContratoPerfiles.ValidarCantidad(perfiles?.Length ?? 0);
            if (limite != null)
            {
                mensaje.text = limite;
                Decir("¡Ya somos un montón!");
                return;
            }
            MostrarFormulario(null);
        });
        botonVolver.onClick.AddListener(Volver);
        botonGuardar.onClick.AddListener(Guardar);
        botonCancelar.onClick.AddListener(() => MostrarLista());
        botonCerrarSesion.onClick.AddListener(CerrarSesion);
        if (botonEliminar != null)
        {
            botonEliminar.onClick.AddListener(Eliminar);
            if (botonEgreso != null) botonEgreso.onClick.AddListener(PedirEgreso);
            textoEliminar = botonEliminar.GetComponentInChildren<Text>().text;
        }
        if (panelColores != null)
        {
            botonGuardarColores.onClick.AddListener(GuardarColores);
            botonCancelarColores.onClick.AddListener(VolverAAjustes);
            for (int i = 0; i < colores.Length && i < flechasAtras.Length && i < flechasAdelante.Length; i++)
            {
                int cual = i;
                flechasAtras[i].onClick.AddListener(() => CambiarColor(cual, -1));
                flechasAdelante[i].onClick.AddListener(() => CambiarColor(cual, 1));
            }
        }
        plantilla.gameObject.SetActive(false);

        Cargar("");
    }

    // Vuelve a pedir los perfiles y muestra lo que corresponda
    void Cargar(string aviso)
    {
        perfiles = new Perfil[0];
        MostrarLista();
        botonAgregar.gameObject.SetActive(false);
        mensaje.text = "Cargando...";

        StartCoroutine(ServicioPerfiles.Listar((leidos, error) =>
        {
            if (error != null)
            {
                mensaje.text = error;
                return;
            }

            perfiles = leidos;
            foreach (Perfil perfil in perfiles)
            {
                AparienciaElegida.Recordar(perfil);
                VestidorDelDino.Guardar(perfil.id, perfil.pet_appearance);
                VestidorDelDino.GuardarNombre(perfil.id, perfil.pet_name);
                CumpleDelPerfil.Guardar(perfil);
                TiempoDeJuego.GuardarLimite(perfil.id, perfil.daily_time_limit);
            }
            AplicadorDeApariencia.Refrescar();
            hayPerfiles = perfiles.Length > 0;

            if (entrada == Adulto.EntradaAPerfiles.Personalizar)
            {
                MostrarColores();
                return;
            }
            if (!hayPerfiles) MostrarFormulario(null);
            else
            {
                MostrarLista();
                Decir(Editando ? "¿A quién cambiamos?" : "¡Hola! ¡Qué bueno verte!", true);
            }
            mensaje.text = aviso.Length > 0 || !Editando || !hayPerfiles ? aviso : "Tocá un perfil para editarlo.";
        }));
    }

    void AgregarBoton(Perfil perfil, int indice)
    {
        Button boton = Instantiate(plantilla, lista);
        // Cada niño tiene su color de botón, para reconocerlo de un vistazo
        if (estilosDeBoton != null && estilosDeBoton.Length > 0 && boton.TryGetComponent(out Image fondo))
        {
            fondo.sprite = estilosDeBoton[indice % estilosDeBoton.Length];
            fondo.type = Image.Type.Simple;
            fondo.color = Color.white;
        }
        bool elegido = PerfilElegido.Obtener(usuarioId).ToString() == perfil.id;
        // Al editar se ve el nombre completo
        boton.GetComponentInChildren<Text>().text = Editando
            ? ContratoPerfiles.NombreCompleto(perfil.name, perfil.last_name)
            : (elegido ? "> " : "") + perfil.name;
        boton.onClick.AddListener(() =>
        {
            if (Editando) MostrarFormulario(perfil);
            else Elegir(perfil);
        });
        boton.gameObject.SetActive(true);
    }

    void Elegir(Perfil perfil)
    {
        PerfilElegido.Guardar(usuarioId, perfil.id);
        SceneManager.LoadScene(Flujo.EscenaInicio);
    }

    void MostrarPanel(GameObject panel)
    {
        panelElegir.SetActive(panel == panelElegir);
        panelCrear.SetActive(panel == panelCrear);
        if (panelColores != null) panelColores.SetActive(panel == panelColores);
    }

    void MostrarLista()
    {
        titulo.text = Editando ? "Perfiles"
            : entrada == Adulto.EntradaAPerfiles.Personalizar ? "Personalizar" : "¿Quién va a jugar?";
        mensaje.text = "";
        MostrarPanel(panelElegir);

        botonAgregar.gameObject.SetActive(Editando);
        botonCerrarSesion.gameObject.SetActive(entrada == Adulto.EntradaAPerfiles.Elegir && SinElegido);
        // Desde el menú del adulto se vuelve a él; al elegir, solo se puede volver si ya había un perfil elegido
        botonVolver.gameObject.SetActive(entrada != Adulto.EntradaAPerfiles.Elegir || !SinElegido);

        // Los botones se rehacen porque muestran distinto texto en cada modo
        // Se sacan de la lista ya mismo: Destroy recién los borra al final del cuadro y si no se contarían al acomodar
        var viejos = new System.Collections.Generic.List<Transform>();
        foreach (Transform hijo in lista)
            if (hijo != plantilla.transform) viejos.Add(hijo);
        foreach (Transform viejo in viejos)
        {
            viejo.SetParent(null, false);
            Destroy(viejo.gameObject);
        }
        if (entrada != Adulto.EntradaAPerfiles.Personalizar)
            for (int i = 0; i < perfiles.Length; i++) AgregarBoton(perfiles[i], i);
        AjustarAlto();
    }

    // Con muchos perfiles, los botones se achican para entrar en la lista y no tapar Agregar ni Volver
    void AjustarAlto()
    {
        var disposicion = lista.GetComponent<VerticalLayoutGroup>();
        float alto = ((RectTransform)lista).rect.height;
        int cantidad = 0;
        foreach (Transform hijo in lista)
            if (hijo != plantilla.transform && hijo.gameObject.activeSelf) cantidad++;
        if (disposicion == null || cantidad == 0 || alto <= 0) return;

        var modelo = plantilla.GetComponent<LayoutElement>();
        float normal = modelo != null && modelo.preferredHeight > 0 ? modelo.preferredHeight : 32f;
        float espacio = cantidad > 4 ? 4f : 8f;
        float fila = Mathf.Min(normal, (alto - espacio * (cantidad - 1)) / cantidad);
        disposicion.spacing = espacio;
        foreach (Transform hijo in lista)
        {
            if (hijo == plantilla.transform) continue;
            var medida = hijo.GetComponent<LayoutElement>() ?? hijo.gameObject.AddComponent<LayoutElement>();
            medida.minHeight = Mathf.Min(medida.minHeight, fila);
            medida.preferredHeight = fila;
        }
    }

    void Volver()
    {
        if (entrada == Adulto.EntradaAPerfiles.Elegir) SceneManager.LoadScene(Flujo.EscenaInicio);
        else VolverAAjustes();
    }

    void VolverAAjustes() => SceneManager.LoadScene(Flujo.EscenaAjustes);

    void MostrarFormulario(Perfil perfil)
    {
        enEdicion = perfil;
        titulo.text = perfil == null ? "Nuevo perfil" : "Editar perfil";
        mensaje.text = "";
        nombre.text = perfil != null ? perfil.name : "";
        if (apellido != null) apellido.text = perfil != null ? perfil.last_name ?? "" : "";
        nacimiento.UsarAños(ContratoPerfiles.AñosParaElegir(DateTime.Today, perfil == null));
        nacimiento.Poner(perfil != null ? ContratoPerfiles.FechaParaMostrar(perfil.birth_date) : "");
        dni.text = perfil != null ? perfil.dni ?? "" : "";
        MostrarPanel(panelCrear);
        Decir(perfil == null ? "¡Quiero conocerte!" : "Cambiá lo que haga falta.");
        botonCerrarSesion.gameObject.SetActive(entrada == Adulto.EntradaAPerfiles.Elegir && SinElegido);
        botonCancelar.gameObject.SetActive(hayPerfiles);
        if (botonEgreso != null)
        {
            botonEgreso.gameObject.SetActive(perfil != null);
            botonEgreso.interactable = true;
        }
        botonGuardar.interactable = true;
        if (botonEliminar != null)
        {
            botonEliminar.gameObject.SetActive(perfil != null);
            botonEliminar.interactable = true;
            NoEliminar();
        }
    }

    void Guardar()
    {
        if (enEdicion == null && ContratoPerfiles.ValidarCantidad(perfiles?.Length ?? 0) is string limite)
        {
            mensaje.text = limite;
            return;
        }
        string problema = ContratoPerfiles.Validar(nombre.text, apellido != null ? apellido.text : "", nacimiento.Texto, dni.text,
            DateTime.Today, enEdicion == null);
        if (problema != null)
        {
            mensaje.text = problema;
            return;
        }

        NoEliminar();
        botonGuardar.interactable = false;
        mensaje.text = "Guardando...";
        DateTime fecha = ContratoPerfiles.LeerFecha(nacimiento.Texto).Value;

        if (enEdicion != null)
        {
            StartCoroutine(ServicioPerfiles.Editar(enEdicion.id, nombre.text, apellido.text, fecha, dni.text, (perfil, error) =>
            {
                if (error == null)
                {
                    Cargar("Cambios guardados.");
                    return;
                }
                mensaje.text = error;
                botonGuardar.interactable = true;
            }));
            return;
        }

        StartCoroutine(ServicioPerfiles.Crear(nombre.text, apellido.text, fecha, dni.text, (perfil, error) =>
        {
            if (error == null)
            {
                // Lo primero que se hace con un perfil nuevo: elegir los colores de la pantalla y del dino
                PerfilNuevo.Empezar(perfil.id, perfil.name);
                SceneManager.LoadScene(Flujo.EscenaColoresIniciales);
                return;
            }
            mensaje.text = error;
            botonGuardar.interactable = true;
        }));
    }

    // Mientras se elige, la pantalla ya se ve con esos colores
    void MostrarColores()
    {
        string elegido = PerfilElegido.Obtener(usuarioId).ToString();
        personalizado = Array.Find(perfiles, p => p.id == elegido);
        if (personalizado == null)
        {
            mensaje.text = "Primero elegí quién va a jugar.";
            return;
        }
        AparienciaElegida.Obtener(personalizado.id, out string fondo, out string intensidad);
        colores[0] = Apariencia.IndiceFondo(fondo);
        colores[1] = Apariencia.IndiceIntensidad(intensidad);
        colores[2] = LimiteDeTiempo.Indice(TiempoDeJuego.LimiteDe(personalizado.id));
        colores[3] = ServicioDeSonido.NivelDe(personalizado.id);
        colores[4] = ComoSeJuega.Activadas(personalizado.id) ? 0 : 1;   // 0: sí, 1: no
        titulo.text = (ConLimite ? "Ajustes de " : "Colores de ") + personalizado.name;
        mensaje.text = "";
        botonGuardarColores.interactable = true;
        MostrarPanel(panelColores);
        botonCerrarSesion.gameObject.SetActive(false);
        MostrarOpciones();
        Decir("Elegí cómo querés que se vea.", true);
    }

    void CambiarColor(int cual, int paso)
    {
        int cantidad = cual == 0 ? Apariencia.Fondos.Length : cual == 1 ? Apariencia.Intensidades.Length : cual == 2 ? LimiteDeTiempo.Opciones.Length : cual == 3 ? NivelDeSonido.Cantidad : 2;
        colores[cual] = Apariencia.Mover(colores[cual], paso, cantidad);
        mensaje.text = "";
        MostrarOpciones();
        if (cual == 3)
        {
            ServicioDeSonido.Reproducir("acierto", colores[3]);   // se escucha cómo suena con ese volumen
            Decir(colores[3] == 0 ? "Sin sonido: jugamos en silencio." : "Así suena. ¿Está bien?");
            return;
        }
        if (cual == 4)
        {
            Decir(colores[4] == 0 ? "Te muestro cómo se juega." : "Sin tarjetas: jugamos directo.");
            return;
        }
        if (cual == 2)
        {
            int minutos = LimiteDeTiempo.Opciones[colores[2]];
            Decir(minutos == 0 ? "Sin límite: jugamos lo que quieras." : "Hoy jugamos hasta " + LimiteDeTiempo.Nombre(minutos) + ".");
            return;
        }
        Decir(cual == 0 ? Apariencia.FraseFondo(colores[0]) : Apariencia.FraseIntensidad(colores[1]), true);
    }

    void Decir(string frase, bool festejar = false)
    {
        if (dino != null) dino.Decir(frase, festejar);
    }

    void MostrarOpciones()
    {
        opciones[0].text = "Fondo: " + Apariencia.Fondos[colores[0]].Nombre;
        opciones[1].text = "Intensidad: " + Apariencia.Intensidades[colores[1]].Nombre;
        if (ConLimite) opciones[2].text = "Por día: " + LimiteDeTiempo.Nombre(LimiteDeTiempo.Opciones[colores[2]]);
        if (ConSonido) opciones[3].text = "Sonido: " + NivelDeSonido.Nombres[colores[3]];
        if (ConTarjetas) opciones[4].text = "Tarjetas: " + (colores[4] == 0 ? "Sí" : "No");
        AplicadorDeApariencia.Previsualizar(colores[0], colores[1]);
    }

    void GuardarColores()
    {
        Perfil perfil = personalizado;
        string fondo = Apariencia.Fondos[colores[0]].Id;
        string intensidad = Apariencia.Intensidades[colores[1]].Id;
        botonGuardarColores.interactable = botonCancelarColores.interactable = false;
        mensaje.text = "Guardando...";

        int sonido = ConSonido ? colores[3] : ServicioDeSonido.NivelDe(perfil.id);
        StartCoroutine(ServicioPerfiles.GuardarColores(perfil.id, fondo, intensidad, error =>
        {
            botonGuardarColores.interactable = botonCancelarColores.interactable = true;
            if (error != null)
            {
                mensaje.text = error;
                return;
            }
            AparienciaElegida.Guardar(perfil.id, fondo, intensidad);
            ServicioDeSonido.GuardarNivel(perfil.id, sonido);
            if (ConTarjetas) ComoSeJuega.Activar(perfil.id, colores[4] == 0);
            if (!ConLimite)
            {
                Adulto.Aviso = "Colores guardados.";
                VolverAAjustes();
                return;
            }
            int minutos = LimiteDeTiempo.Opciones[colores[2]];
            botonGuardarColores.interactable = botonCancelarColores.interactable = false;
            StartCoroutine(ServicioPerfiles.GuardarLimite(perfil.id, minutos, errorLimite =>
            {
                botonGuardarColores.interactable = botonCancelarColores.interactable = true;
                if (errorLimite != null)
                {
                    mensaje.text = errorLimite;
                    return;
                }
                TiempoDeJuego.GuardarLimite(perfil.id, minutos);
                perfil.daily_time_limit = minutos;
                Adulto.Aviso = "Ajustes guardados.";
                VolverAAjustes();
            }));
        }, sonido));
    }

    // Primer toque: avisa qué se borra. Segundo toque: elimina.
    void Eliminar()
    {
        if (enEdicion == null) return;
        if (!porEliminar)
        {
            porEliminar = true;
            botonEliminar.GetComponentInChildren<Text>().text = "Confirmar";
            mensaje.text = "Se borran el perfil, sus partidas y el acceso de sus profesionales. Antes podés pedir el reporte de egreso. Tocá Confirmar para eliminarlo.";
            return;
        }

        string id = enEdicion.id;
        botonEliminar.interactable = botonGuardar.interactable = false;
        mensaje.text = "Eliminando...";

        StartCoroutine(ServicioPerfiles.Eliminar(id, error =>
        {
            if (error != null)
            {
                mensaje.text = error;
                botonEliminar.interactable = botonGuardar.interactable = true;
                NoEliminar();
                return;
            }
            if (PerfilElegido.Obtener(usuarioId).ToString() == id) PerfilElegido.Olvidar(usuarioId);
            Cargar("Perfil eliminado.");
        }));
    }

    // Reporte de egreso: resumen de todas las partidas del niño, para llevarlo a un profesional. No se guarda en la base.
    void PedirEgreso()
    {
        if (enEdicion == null) return;
        Perfil perfil = enEdicion;
        botonEgreso.interactable = false;
        mensaje.text = "Armando el reporte de egreso...";
        StartCoroutine(ServicioPanel.Listar(Egreso.RutaPartidas(perfil.id), (partidas, error) =>
        {
            botonEgreso.interactable = true;
            if (error != null)
            {
                mensaje.text = error;
                return;
            }
            string nombre = ContratoPerfiles.NombreCompleto(perfil.name, perfil.last_name);
            byte[] pdf = Egreso.PdfEgreso(nombre, partidas, DateTime.Today, TimeZoneInfo.Local);
            mensaje.text = Exportar.Entregar(Egreso.NombreArchivo("egreso", nombre, DateTime.Today), pdf);
            Decir("¡Listo! Ya está el resumen.");
        }));
    }

    void NoEliminar()
    {
        porEliminar = false;
        if (botonEliminar != null && textoEliminar != null)
            botonEliminar.GetComponentInChildren<Text>().text = textoEliminar;
    }

    void CerrarSesion()
    {
        ServicioAutenticacion.Instancia.CerrarSesion();
        SceneManager.LoadScene(Flujo.EscenaIngreso);
    }
}
