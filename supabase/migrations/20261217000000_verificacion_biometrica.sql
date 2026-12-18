-- Verificacion biometrica de profesionales (Didit).
-- Se guardan solo resultados: estado del proveedor, resultado de identidad (aprobado / rechazado / dudoso)
-- y si el DNI validado coincide con el cargado. Nunca imagenes, nombres ni datos biometricos.
-- Las escribe la Edge Function didit-webhook con la service_role key; la app no puede.

alter table public.identity_verifications add column if not exists provider_status     text;
alter table public.identity_verifications add column if not exists provider_updated_at timestamptz;
alter table public.identity_verifications add column if not exists last_event_id       text;
-- 'coincide' / 'no_coincide'; null si no se pudo comparar (texto y no booleano, para que la app distinga null de falso)
alter table public.identity_verifications add column if not exists dni_coincide        text
    check (dni_coincide in ('coincide', 'no_coincide'));
-- los resultados del ambiente de pruebas de Didit no sirven como verificacion real
alter table public.identity_verifications add column if not exists es_prueba           boolean not null default false;

-- una sesion del proveedor corresponde a una sola fila
create unique index if not exists identity_verifications_proveedor_sesion
    on public.identity_verifications (provider, provider_reference_id);
-- (sin condicion: asi el upsert de la funcion puede usarlo; las filas sin referencia, como las manuales, no chocan porque null no se compara)
