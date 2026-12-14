-- 1) Se puede eliminar la cuenta de un profesional aunque haya generado reportes.
--    Los reportes se conservan (son del seguimiento del niño) y quedan sin autor: "profesional eliminado".
--    Nadie puede editarlos ni compartirlos después, porque las políticas comparan generated_by con quien llama.
alter table public.reports alter column generated_by drop not null;
alter table public.reports drop constraint if exists reports_generated_by_fkey;
alter table public.reports
    add constraint reports_generated_by_fkey
    foreign key (generated_by) references public.professionals (id) on delete set null;

-- 2) Resultado dudoso: el administrador deja la solicitud en revisión, con una nota de qué falta revisar.
--    La cuenta sigue 'pending' (no puede vincular pacientes) hasta que se apruebe o se rechace.
alter table public.identity_verifications add column if not exists review_note text;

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

    select id into v_row from public.identity_verifications
     where professional_id = p_professional order by created_at desc limit 1;
    if v_row is null then
        insert into public.identity_verifications (professional_id) values (p_professional) returning id into v_row;
    end if;

    update public.identity_verifications
       set identity_result     = coalesce(p_identity_result, case when v_en_revision then identity_result end),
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
           -- camino manual: el documento se descarta al resolver (en revisión todavía hace falta)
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
