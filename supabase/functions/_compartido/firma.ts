// Firma de los webhooks de Didit (Verification API v3).
// X-Signature-V2: HMAC-SHA256 en hexadecimal sobre el JSON canonico (claves ordenadas, sin espacios).
// X-Signature: HMAC-SHA256 sobre el cuerpo tal como llego. Se acepta cualquiera de las dos.
// X-Timestamp: segundos Unix; se rechaza si se aleja mas de 300 s. No usa nada propio de Deno: sirve tambien en Node.

export const TOLERANCIA_SEGUNDOS = 300;

function ordenar(valor: unknown): unknown {
  if (Array.isArray(valor)) return valor.map(ordenar);
  if (valor !== null && typeof valor === "object") {
    const salida: Record<string, unknown> = {};
    for (const clave of Object.keys(valor as object).sort()) salida[clave] = ordenar((valor as Record<string, unknown>)[clave]);
    return salida;
  }
  return valor;
}

export function jsonCanonico(valor: unknown): string {
  return JSON.stringify(ordenar(valor));
}

async function hmacHex(secreto: string, texto: string): Promise<string> {
  const codificador = new TextEncoder();
  const clave = await crypto.subtle.importKey("raw", codificador.encode(secreto), { name: "HMAC", hash: "SHA-256" }, false, ["sign"]);
  const firma = new Uint8Array(await crypto.subtle.sign("HMAC", clave, codificador.encode(texto)));
  return Array.from(firma).map((b) => b.toString(16).padStart(2, "0")).join("");
}

// Comparacion en tiempo constante
export function iguales(a: string, b: string): boolean {
  if (a.length !== b.length) return false;
  let diferencia = 0;
  for (let i = 0; i < a.length; i++) diferencia |= a.charCodeAt(i) ^ b.charCodeAt(i);
  return diferencia === 0;
}

export type Cabeceras = { get(nombre: string): string | null };

export async function firmaValida(
  cuerpoCrudo: string,
  cabeceras: Cabeceras,
  secreto: string,
  ahoraSegundos: number = Math.floor(Date.now() / 1000),
): Promise<boolean> {
  if (!secreto) return false;
  const marca = Number(cabeceras.get("x-timestamp"));
  if (!Number.isFinite(marca) || Math.abs(ahoraSegundos - marca) > TOLERANCIA_SEGUNDOS) return false;

  let json: unknown;
  try {
    json = JSON.parse(cuerpoCrudo);
  } catch {
    return false;
  }
  const v2 = [cabeceras.get("x-signature-v2"), cabeceras.get("x-signature-v2-previous")].filter((x): x is string => !!x);
  const cruda = [cabeceras.get("x-signature"), cabeceras.get("x-signature-previous")].filter((x): x is string => !!x);

  if (v2.length > 0) {
    const esperada = await hmacHex(secreto, jsonCanonico(json));
    if (v2.some((f) => iguales(f.trim().toLowerCase(), esperada))) return true;
  }
  if (cruda.length > 0) {
    const esperada = await hmacHex(secreto, cuerpoCrudo);
    if (cruda.some((f) => iguales(f.trim().toLowerCase(), esperada))) return true;
  }
  return false;
}

export { hmacHex };
