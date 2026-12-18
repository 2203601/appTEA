// Webhook de Didit (publico, sin JWT: se despliega con --no-verify-jwt). La unica autenticacion es la firma HMAC.
// Guarda en identity_verifications solo el resultado (aprobado / rechazado / dudoso), el estado del proveedor
// y si el DNI leido coincide con el cargado. La cuenta NO se verifica sola: el administrador resuelve.
//
// Secretos (supabase secrets set ...): DIDIT_WEBHOOK_SECRET. SUPABASE_URL y SUPABASE_SERVICE_ROLE_KEY ya existen en las funciones.
import { createClient } from "npm:@supabase/supabase-js@2";
import { firmaValida } from "../_compartido/firma.ts";
import { armarActualizacion } from "../_compartido/resultado.ts";

const respuesta = (estado: number, cuerpo: unknown = {}) =>
  new Response(JSON.stringify(cuerpo), { status: estado, headers: { "Content-Type": "application/json" } });

Deno.serve(async (pedido) => {
  if (pedido.method !== "POST") return respuesta(405);

  const crudo = await pedido.text();   // el cuerpo tal como llego, antes de interpretarlo
  const secreto = Deno.env.get("DIDIT_WEBHOOK_SECRET") ?? "";
  if (!(await firmaValida(crudo, pedido.headers, secreto))) return respuesta(401, { error: "firma_invalida" });

  let evento: any;
  try {
    evento = JSON.parse(crudo);
  } catch {
    return respuesta(400, { error: "cuerpo_invalido" });
  }
  // Solo nos interesan los cambios de estado de una sesion
  if (evento.webhook_type !== "status.updated" || typeof evento.session_id !== "string") return respuesta(200, { ignorado: true });

  const base = createClient(Deno.env.get("SUPABASE_URL")!, Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!, { auth: { persistSession: false } });

  const { data: fila, error } = await base
    .from("identity_verifications")
    .select("id, professional_id, last_event_id, provider_updated_at, professionals(dni)")
    .eq("provider", "didit")
    .eq("provider_reference_id", evento.session_id)
    .maybeSingle();
  if (error) return respuesta(500, { error: "lectura" });          // Didit reintenta
  if (!fila) return respuesta(200, { ignorado: "sesion_desconocida" });
  if (evento.vendor_data && evento.vendor_data !== fila.professional_id) return respuesta(200, { ignorado: "profesional_distinto" });

  const dni = (fila as any).professionals?.dni ?? null;
  const cambios = armarActualizacion(evento, fila, dni);
  if (cambios === null) return respuesta(200, { ignorado: "repetido_o_viejo" });

  const { error: errorEscritura } = await base.from("identity_verifications").update(cambios).eq("id", fila.id);
  if (errorEscritura) return respuesta(500, { error: "escritura" });
  return respuesta(200, { ok: true });
});
