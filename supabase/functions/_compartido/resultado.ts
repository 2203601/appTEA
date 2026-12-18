// Que hacemos con lo que avisa Didit. Solo se guarda el resultado, nunca nombres ni imagenes.

export type ResultadoDeIdentidad = "aprobado" | "rechazado" | "dudoso";

// Estados finales de la verificacion de identidad; los demas ("In Progress", "Abandoned"...) no cambian el resultado
export function resultadoDeEstado(estado: string | undefined | null): ResultadoDeIdentidad | null {
  switch (estado) {
    case "Approved": return "aprobado";
    case "Declined": return "rechazado";
    case "In Review": return "dudoso";
    default: return null;
  }
}

export function soloDigitos(texto: string | undefined | null): string {
  return (texto ?? "").replace(/\D/g, "");
}

// El numero del documento que leyo Didit (en un DNI argentino, document_number es el numero de DNI;
// personal_number es el de tramite). null si no vino ninguno.
export function numeroDeDocumento(evento: any): string | null {
  const verificaciones = evento?.decision?.id_verifications;
  if (!Array.isArray(verificaciones)) return null;
  for (const v of verificaciones) {
    const numero = soloDigitos(v?.document_number);
    if (numero.length > 0) return numero;
  }
  return null;
}

// null: no se pudo comparar (sin numero leido o sin DNI cargado)
export function dniCoincide(evento: any, dniCargado: string | null | undefined): "coincide" | "no_coincide" | null {
  const leido = numeroDeDocumento(evento);
  const cargado = soloDigitos(dniCargado);
  if (leido === null || cargado.length === 0) return null;
  return leido === cargado ? "coincide" : "no_coincide";
}

export type Actualizacion = {
  provider_status: string;
  provider_updated_at: string;
  last_event_id: string | null;
  es_prueba: boolean;
  identity_result?: ResultadoDeIdentidad;
  dni_coincide?: "coincide" | "no_coincide" | null;
};

// "actual" es la fila que ya esta guardada. Devuelve null si el aviso hay que ignorarlo
// (repetido, o mas viejo que lo que ya se guardo).
export function armarActualizacion(
  evento: any,
  actual: { last_event_id?: string | null; provider_updated_at?: string | null },
  dniCargado: string | null | undefined,
): Actualizacion | null {
  if (typeof evento?.status !== "string") return null;
  if (evento.event_id && actual.last_event_id === evento.event_id) return null;

  const instante = typeof evento.timestamp === "number" ? new Date(evento.timestamp * 1000) : new Date();
  if (actual.provider_updated_at && new Date(actual.provider_updated_at) > instante) return null;

  const salida: Actualizacion = {
    provider_status: evento.status,
    provider_updated_at: instante.toISOString(),
    last_event_id: evento.event_id ?? null,
    es_prueba: evento.environment === "sandbox",
  };
  const resultado = resultadoDeEstado(evento.status);
  if (resultado !== null) {
    salida.identity_result = resultado;
    salida.dni_coincide = dniCoincide(evento, dniCargado);
  }
  return salida;
}
