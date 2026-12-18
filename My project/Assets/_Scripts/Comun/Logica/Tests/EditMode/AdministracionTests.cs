using NUnit.Framework;

public class AdministracionTests
{
    static ListaDeRoles Roles(params string[] roles)
    {
        var lista = new ListaDeRoles { items = new FilaRol[roles.Length] };
        for (int i = 0; i < roles.Length; i++) lista.items[i] = new FilaRol { role = roles[i] };
        return lista;
    }

    [Test]
    public void SoloElRolAdminEsAdministrador()
    {
        Assert.IsTrue(ContratoAdministracion.EsAdministrador(Roles("admin")));
        Assert.IsFalse(ContratoAdministracion.EsAdministrador(Roles("professional")));
        Assert.IsFalse(ContratoAdministracion.EsAdministrador(Roles("parent")));
        Assert.IsFalse(ContratoAdministracion.EsAdministrador(Roles()));
        Assert.IsFalse(ContratoAdministracion.EsAdministrador(null));
    }

    [Test]
    public void ElDetalleMuestraLosDatosDeLaSolicitud()
    {
        var s = new Solicitud
        {
            id = "p1", dni = "30123456", license_number = "MP 1234",
            users = new UsuarioBasico { name = "Ana Prueba", gmail = "ana@x.com" },
            professional_specialties = new[]
            {
                new EspecialidadDeSolicitud { specialties = new NombreEspecialidad { name = "Psicología" } },
            },
        };

        string detalle = ContratoAdministracion.Detalle(s);
        StringAssert.Contains("Ana Prueba", detalle);
        StringAssert.Contains("ana@x.com", detalle);
        StringAssert.Contains("30123456", detalle);
        StringAssert.Contains("MP 1234", detalle);
        StringAssert.Contains("Psicología", detalle);
    }

    [Test]
    public void SinEspecialidadNiUsuarioMuestraGuion()
    {
        var s = new Solicitud { id = "p1" };
        Assert.AreEqual("-", ContratoAdministracion.Especialidad(s));
        StringAssert.Contains("Nombre: -", ContratoAdministracion.Detalle(s));
    }

    [Test]
    public void ElCuerpoDeAprobarYRechazar()
    {
        string aprobar = ContratoAdministracion.CuerpoAprobar("p1");
        StringAssert.Contains("\"p_status\":\"verified\"", aprobar);
        StringAssert.Contains("\"p_identity_result\":\"aprobado\"", aprobar);
        StringAssert.Contains("\"p_registry_result\":\"habilitado\"", aprobar);

        string rechazar = ContratoAdministracion.CuerpoRechazar("p1", " No figura en REFEPS \"x\" ");
        StringAssert.Contains("\"p_status\":\"rejected\"", rechazar);
        StringAssert.Contains("\"p_reason\":\"No figura en REFEPS \\\"x\\\"\"", rechazar);
    }

    [Test]
    public void RechazarPideMotivo()
    {
        Assert.IsNotNull(ContratoAdministracion.ValidarMotivo("  "));
        Assert.IsNull(ContratoAdministracion.ValidarMotivo("Matrícula no encontrada"));
    }

    [Test]
    public void ElContador()
    {
        Assert.AreEqual("Solicitud 2 de 3", ContratoAdministracion.Contador(1, 3));
        Assert.AreEqual("Sin solicitudes pendientes", ContratoAdministracion.Contador(0, 0));
    }

    [Test]
    public void LasPendientesVanPrimeroYLuegoPorNombre()
    {
        Solicitud Fila(string nombre, string estado) =>
            new Solicitud { id = nombre, verification_status = estado, users = new UsuarioBasico { name = nombre } };

        var orden = ContratoAdministracion.Ordenar(new[]
        {
            Fila("Zoe", "verified"), Fila("beto", "pending"), Fila("Ana", "rejected"), Fila("Carla", "pending"),
        });
        CollectionAssert.AreEqual(new[] { "beto", "Carla", "Ana", "Zoe" }, System.Array.ConvertAll(orden, s => s.id));
        Assert.AreEqual(0, ContratoAdministracion.Ordenar(null).Length);
    }

    [Test]
    public void LasPaginasDeLaTabla()
    {
        Assert.AreEqual(1, ContratoAdministracion.Paginas(0));
        Assert.AreEqual(1, ContratoAdministracion.Paginas(5));
        Assert.AreEqual(2, ContratoAdministracion.Paginas(6));
        Assert.AreEqual("Página 2 de 3", ContratoAdministracion.TextoPagina(1, 11));
    }

    [Test]
    public void ElEstadoCortoYLasEstadisticas()
    {
        Assert.AreEqual("Pendiente", ContratoAdministracion.EstadoCorto("pending"));
        Assert.AreEqual("Verificada", ContratoAdministracion.EstadoCorto("verified"));
        Assert.AreEqual("Rechazada", ContratoAdministracion.EstadoCorto("rejected"));

        string texto = ContratoAdministracion.TextoEstadisticas(new Estadisticas
            { users = 10, families = 6, profiles = 8, professionals = 3, verified = 1, pending = 1, rejected = 1 });
        StringAssert.Contains("Usuarios: 10", texto);
        StringAssert.Contains("Familias: 6", texto);
        StringAssert.Contains("pendientes 1", texto);
        StringAssert.DoesNotContain("eliminados", texto);
        StringAssert.Contains("Perfiles de niños: 8 (eliminados 2)", ContratoAdministracion.TextoEstadisticas(new Estadisticas
            { profiles = 8, deleted_profiles = 2 }));
    }

    [Test]
    public void FiltraPorEstadoYArmaLosValoresParaCopiar()
    {
        var lista = new[]
        {
            new Solicitud { id = "a", verification_status = "pending" },
            new Solicitud { id = "b", verification_status = "verified", dni = "30123456", license_number = "MP1" },
            new Solicitud { id = "c", verification_status = "rejected" },
        };
        Assert.AreEqual(1, ContratoAdministracion.Filtrar(lista, ContratoAdministracion.Pendientes).Length);
        Assert.AreEqual("b", ContratoAdministracion.Filtrar(lista, ContratoAdministracion.Verificadas)[0].id);
        Assert.AreEqual(0, ContratoAdministracion.Filtrar(null, "pending").Length);

        string[] valores = ContratoAdministracion.Valores(lista[1]);
        Assert.AreEqual(ContratoAdministracion.Etiquetas.Length, valores.Length);
        Assert.AreEqual("30123456", valores[2]);
        Assert.AreEqual("MP1", valores[3]);
        Assert.AreEqual("-", valores[0]);
    }

    static Solicitud EnRevision(string estado, string revision, string nota) => new Solicitud
    {
        id = "p1", verification_status = estado,
        identity_verifications = revision == null ? null : new[] { new RevisionDeIdentidad { status = revision, review_note = nota } }
    };

    [Test]
    public void EnRevisionMandaPendienteConLaNota()
    {
        string cuerpo = ContratoAdministracion.CuerpoEnRevision("p1", "  Revisar nombre en REFEPS ");
        StringAssert.Contains("\"p_status\":\"pending\"", cuerpo);
        StringAssert.Contains("\"p_reason\":\"Revisar nombre en REFEPS\"", cuerpo);
        Assert.AreEqual("Escribí qué falta revisar.", ContratoAdministracion.ValidarMotivo(" ", true));
        Assert.AreEqual("Escribí el motivo del rechazo.", ContratoAdministracion.ValidarMotivo(""));
        Assert.IsNull(ContratoAdministracion.ValidarMotivo("algo", true));
    }

    [Test]
    public void UnaSolicitudDudosaSeMuestraEnRevisionConSuNota()
    {
        Solicitud dudosa = EnRevision("pending", "dudoso", "Matrícula de otra provincia");
        Assert.AreEqual("En revisión", ContratoAdministracion.EstadoDe(dudosa));
        StringAssert.StartsWith("Estado: En revisión (Matrícula de otra provincia)", ContratoAdministracion.TextoEstado(dudosa));

        Assert.AreEqual("Pendiente", ContratoAdministracion.EstadoDe(EnRevision("pending", null, null)));
        Assert.AreEqual("Pendiente", ContratoAdministracion.EstadoDe(EnRevision("pending", "pending", null)));
        // ya resuelta: la nota vieja no cuenta
        Assert.AreEqual("Verificada", ContratoAdministracion.EstadoDe(EnRevision("verified", "dudoso", "x")));
        StringAssert.Contains("identity_verifications.limit=1", ContratoAdministracion.RutaProfesionales);
    }
}
