// Pruebas de la firma y del resultado. Se corren con Node 22+:  node --test functions/_compartido/pruebas.test.ts
import { test } from "node:test";
import assert from "node:assert/strict";
import { firmaValida, hmacHex, jsonCanonico } from "./firma.ts";
import { armarActualizacion, dniCoincide, resultadoDeEstado, soloDigitos } from "./resultado.ts";

const secreto = "secreto_de_prueba";
const ahora = 1774970000;
const evento = {
  event_id: "9c0c8b8a-1111-4222-9333-444444444444", webhook_type: "status.updated", timestamp: ahora, environment: "live",
  session_id: "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee", status: "Approved", vendor_data: "prof-1",
  decision: { id_verifications: [{ status: "Approved", document_number: "30.123.456", first_name: "X" }], z: 1.0, a: { b: 2, a: 1 } },
};
const cabeceras = (m: Record<string, string>) => ({ get: (n: string) => m[n.toLowerCase()] ?? null });

test("el JSON canonico ordena las claves en todos los niveles y no deja espacios", () => {
  assert.equal(jsonCanonico({ b: 1, a: { d: 2, c: [{ y: 1, x: 2 }] } }), '{"a":{"c":[{"x":2,"y":1}],"d":2},"b":1}');
  assert.equal(jsonCanonico({ n: 1.0 }), '{"n":1}');
  assert.equal(jsonCanonico({ t: "ñandú ✓" }), '{"t":"ñandú ✓"}');
});

test("la firma V2 valida y se rechaza con otro secreto, otro cuerpo o fuera de hora", async () => {
  const crudo = JSON.stringify(evento);
  const firma = await hmacHex(secreto, jsonCanonico(evento));
  const ok = cabeceras({ "x-signature-v2": firma, "x-timestamp": String(ahora) });
  assert.equal(await firmaValida(crudo, ok, secreto, ahora), true);
  assert.equal(await firmaValida(crudo, ok, "otro", ahora), false);
  assert.equal(await firmaValida(crudo.replace("Approved", "Declined"), ok, secreto, ahora), false);
  assert.equal(await firmaValida(crudo, ok, secreto, ahora + 301), false);
  assert.equal(await firmaValida(crudo, ok, secreto, ahora + 300), true);
  assert.equal(await firmaValida(crudo, ok, secreto, ahora - 301), false);
  assert.equal(await firmaValida(crudo, cabeceras({ "x-signature-v2": firma }), secreto, ahora), false);   // sin hora
  assert.equal(await firmaValida(crudo, cabeceras({ "x-timestamp": String(ahora) }), secreto, ahora), false);   // sin firma
});

test("la firma sobre el cuerpo crudo y la de la clave anterior también valen", async () => {
  const crudo = JSON.stringify(evento, null, 2);   // con otro formato: V2 no depende de los espacios
  const cruda = await hmacHex(secreto, crudo);
  assert.equal(await firmaValida(crudo, cabeceras({ "x-signature": cruda, "x-timestamp": String(ahora) }), secreto, ahora), true);
  const v2 = await hmacHex("clave_vieja", jsonCanonico(evento));
  assert.equal(await firmaValida(crudo, cabeceras({ "x-signature-v2-previous": v2, "x-timestamp": String(ahora) }), "clave_vieja", ahora), true);
  assert.equal(await firmaValida("no es json", cabeceras({ "x-signature": cruda, "x-timestamp": String(ahora) }), secreto, ahora), false);
  assert.equal(await firmaValida(crudo, cabeceras({ "x-signature-v2": "", "x-timestamp": String(ahora) }), "", ahora), false);
});

test("los estados finales se traducen y los demás no cambian el resultado", () => {
  assert.equal(resultadoDeEstado("Approved"), "aprobado");
  assert.equal(resultadoDeEstado("Declined"), "rechazado");
  assert.equal(resultadoDeEstado("In Review"), "dudoso");
  for (const e of ["Not Started", "In Progress", "Abandoned", "Expired", "Resubmitted", "Kyc Expired", "", undefined]) assert.equal(resultadoDeEstado(e as any), null);
});

test("el DNI se compara solo por sus dígitos", () => {
  assert.equal(soloDigitos("30.123.456"), "30123456");
  assert.equal(dniCoincide(evento, "30123456"), "coincide");
  assert.equal(dniCoincide(evento, "30.123.456"), "coincide");
  assert.equal(dniCoincide(evento, "30123457"), "no_coincide");
  assert.equal(dniCoincide(evento, null), null);
  assert.equal(dniCoincide({ decision: {} }, "30123456"), null);
});

test("la actualización guarda solo resultados y descarta repetidos y viejos", () => {
  const nueva = armarActualizacion(evento, {}, "30123456")!;
  assert.equal(nueva.identity_result, "aprobado");
  assert.equal(nueva.dni_coincide, "coincide");
  assert.equal(nueva.provider_status, "Approved");
  assert.equal(nueva.es_prueba, false);
  assert.deepEqual(Object.keys(nueva).sort(), ["dni_coincide", "es_prueba", "identity_result", "last_event_id", "provider_status", "provider_updated_at"]);
  assert.equal(JSON.stringify(nueva).includes("first_name"), false);          // ningún dato personal
  assert.equal(armarActualizacion(evento, { last_event_id: evento.event_id }, "30123456"), null);   // repetido
  assert.equal(armarActualizacion(evento, { provider_updated_at: new Date((ahora + 60) * 1000).toISOString() }, "30123456"), null);   // viejo
  const enCurso = armarActualizacion({ ...evento, status: "In Progress", decision: undefined, event_id: "otro" }, {}, "30123456")!;
  assert.equal(enCurso.identity_result, undefined);
  assert.equal(enCurso.provider_status, "In Progress");
  assert.equal(armarActualizacion({ ...evento, environment: "sandbox" }, {}, "1")!.es_prueba, true);
  assert.equal(armarActualizacion({ ...evento, status: "In Review" }, {}, "30123456")!.identity_result, "dudoso");
  assert.equal(armarActualizacion({}, {}, "1"), null);
});
