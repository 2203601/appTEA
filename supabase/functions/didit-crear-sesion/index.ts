// Crea una sesion de verificacion de identidad en Didit para el profesional que la pide y devuelve la direccion
// a la que hay que mandarlo. La clave de Didit vive solo aca, como secreto de Supabase: nunca en la app.
//
// Secretos: DIDIT_API_KEY, DIDIT_WORKFLOW_ID. Opcional: DIDIT_CALLBACK_URL (a donde vuelve la persona al terminar).
// SUPABASE_URL, SUPABASE_ANON_KEY y SUPABASE_SERVICE_ROLE_KEY ya existen en las funciones.
import { createClient } from "npm:@supabase/supabase-js@2";

const MAXIMO_POR_DIA = 3;

const respuesta = (estado: number, cuerpo: unknown) =>
  new Response(JSON.stringify(cuerpo), { status: estado, headers: { "Content-Type": "application/json" } });

Deno.serve(async (pedido) => {
  if (pedido.method !== "POST") return respuesta(405, { error: "metodo" });

  const token = (pedido.headers.get("Authorization") ?? "").replace(/^Bearer\s+/i, "");
  if (!token) return respuesta(401, { error: "sin_sesion" });

  let cuerpo: any = {};
  try { cuerpo = await pedido.json(); } catch { /* sin cuerpo */ }
  // La verificacion solo empieza si la persona aceptó el consentimiento biométrico
  if (cuerpo?.consent !== true) return respuesta(400, { error: "falta_consentimiento" });

  const url = Deno.env.get("SUPABASE_URL")!;
  const comoUsuario = createClient(url, Deno.env.get("SUPABASE_ANON_KEY")!, {
    global: { headers: { Authorization: "Bearer " + token } }, auth: { persistSession: false },
  });
  const { data: dato, error: errorUsuario } = await comoUsuario.auth.getUser(token);
  if (errorUsuario || !dato?.user) return respuesta(401, { error: "sesion_invalida" });

  const base = createClient(url, Deno.env.get("SUPABASE_SERVICE_ROLE_KEY")!, { auth: { persistSession: false } });

  const { data: profesional } = await base.from("professionals").select("id, verification_status").eq("user_id", dato.user.id).maybeSingle();
  if (!profesional) return respuesta(403, { error: "no_es_profesional" });
  if (profesional.verification_status !== "pending") return respuesta(409, { error: "ya_resuelta" });

  // Para no gastar creditos: pocas sesiones por dia
  const desde = new Date(Date.now() - 24 * 3600 * 1000).toISOString();
  const { count } = await base.from("identity_verifications").select("id", { count: "exact", head: true })
    .eq("professional_id", profesional.id).eq("provider", "didit").gte("created_at", desde);
  if ((count ?? 0) >= MAXIMO_POR_DIA) return respuesta(429, { error: "demasiados_intentos" });

  const clave = Deno.env.get("DIDIT_API_KEY");
  const flujo = Deno.env.get("DIDIT_WORKFLOW_ID");
  if (!clave || !flujo) return respuesta(500, { error: "falta_configurar" });

  const cuerpoDidit: Record<string, unknown> = { workflow_id: flujo, vendor_data: profesional.id, language: "es" };
  const vuelta = Deno.env.get("DIDIT_CALLBACK_URL");
  if (vuelta) cuerpoDidit.callback = vuelta;

  let sesion: any;
  try {
    const respuestaDidit = await fetch("https://verification.didit.me/v3/session/", {
      method: "POST",
      headers: { "x-api-key": clave, "Content-Type": "application/json" },
      body: JSON.stringify(cuerpoDidit),
    });
    if (!respuestaDidit.ok) return respuesta(502, { error: "didit", estado: respuestaDidit.status });
    sesion = await respuestaDidit.json();
  } catch {
    return respuesta(502, { error: "didit_sin_conexion" });
  }
  if (typeof sesion?.session_id !== "string" || typeof sesion?.url !== "string") return respuesta(502, { error: "didit_respuesta" });

  // Didit devuelve la misma sesion si todavia no terminó: se actualiza la fila en vez de duplicarla
  const { error: errorFila } = await base.from("identity_verifications").upsert({
    professional_id: profesional.id, method: "biometrica", provider: "didit", provider_reference_id: sesion.session_id,
    consent_at: new Date().toISOString(), status: "pending", provider_status: sesion.status ?? "Not Started",
  }, { onConflict: "provider,provider_reference_id" });
  if (errorFila) return respuesta(500, { error: "guardado" });

  return respuesta(200, { url: sesion.url, session_id: sesion.session_id });
});
