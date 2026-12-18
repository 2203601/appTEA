-- La verificación de identidad con Didit es obligatoria: el administrador solo puede aprobar o rechazar
-- a un profesional cuando Didit ya devolvió un resultado. Para aprobar, el resultado no puede ser "rechazado".
-- Además, el resultado que escribió Didit no se pisa: lo que cambia la revisión es solo el estado de la cuenta.
-- (Si más adelante se quiere permitir la revisión manual, se quita el bloque "identidad_pendiente".)

create or replace function public.review_professional(
    p_professional     uuid,
    p_status           text,
    p_identity_result  text,
    p_registry_result  text,
    p_reason           text default null)
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
    v_row uuid;
    v_en_revision boolean := p_status = 'pending';
    v_bio_id uuid;
    v_bio_resultado text;
begin
    if auth.uid() is null or not public.is_admin() then
        raise exception 'not_allowed' using errcode = '42501';
    end if;
    if p_status not in ('verified', 'rejected', 'suspended', 'pending') then
        raise exception 'invalid_status';
    end if;
    if p_status = 'verified'
       and (p_identity_result is distinct from 'aprobado' or p_registry_result is distinct from 'habilitado') then
        raise exception 'verification_incomplete';
    end if;
    if v_en_revision and coalesce(btrim(p_reason), '') = '' then
        raise exception 'reason_required';
    end if;

    if not exists (select 1 from public.professionals where id = p_professional) then
        raise exception 'not_found';
    end if;

    -- La última verificación biométrica que ya tiene resultado
    select id, identity_result into v_bio_id, v_bio_resultado
      from public.identity_verifications
     where professional_id = p_professional and method = 'biometrica' and identity_result is not null
     order by created_at desc limit 1;

    if p_status in ('verified', 'rejected') then
        if v_bio_id is null then
            raise exception 'identidad_pendiente';
        end if;
        if p_status = 'verified' and v_bio_resultado = 'rechazado' then
            raise exception 'identidad_rechazada';
        end if;
    end if;

    v_row := v_bio_id;
    if v_row is null then
        select id into v_row from public.identity_verifications
         where professional_id = p_professional order by created_at desc limit 1;
    end if;
    if v_row is null then
        insert into public.identity_verifications (professional_id) values (p_professional) returning id into v_row;
    end if;

    update public.identity_verifications
       set identity_result     = case when v_row = v_bio_id then identity_result
                                      else coalesce(p_identity_result, case when v_en_revision then identity_result end) end,
           registry_source     = case when p_registry_result is not null then 'REFEPS'
                                      when v_en_revision then registry_source end,
           registry_checked_at = case when p_registry_result is not null then now()
                                      when v_en_revision then registry_checked_at end,
           registry_result     = coalesce(p_registry_result, case when v_en_revision then registry_result end),
           reviewed_by         = auth.uid(),
           rejection_reason    = case when p_status = 'rejected' then p_reason end,
           review_note         = case when v_en_revision then btrim(p_reason) end,
           status              = case when v_en_revision then 'dudoso' else p_status end,
           verified_at         = case when p_status = 'verified' then now() end,
           dni_document_url    = case when v_en_revision then dni_document_url end
     where id = v_row;

    update public.professionals
       set verification_status = p_status,
           verified_at         = case when p_status = 'verified' then now() end
     where id = p_professional;
end;
$$;
revoke all on function public.review_professional(uuid, text, text, text, text) from public, anon;
grant execute on function public.review_professional(uuid, text, text, text, text) to authenticated;
