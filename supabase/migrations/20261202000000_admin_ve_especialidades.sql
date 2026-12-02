-- El administrador necesita ver la especialidad de cada profesional para verificarlo
-- (la politica prof_specialties_own solo deja ver las propias).
create policy prof_specialties_select_admin on public.professional_specialties for select to authenticated
    using (public.is_admin());

-- Numeros para la pantalla de inicio del administrador. Solo responde si quien llama es admin.
create function public.admin_stats()
returns json
language plpgsql
stable
security definer
set search_path = ''
as $$
begin
    if auth.uid() is null or not public.is_admin() then
        raise exception 'not_allowed' using errcode = '42501';
    end if;
    return json_build_object(
        'users',         (select count(*) from public.users),
        'families',      (select count(*) from public.users where role = 'parent'),
        'profiles',      (select count(*) from public.profiles),
        'professionals', (select count(*) from public.professionals),
        'pending',       (select count(*) from public.professionals where verification_status = 'pending'),
        'verified',      (select count(*) from public.professionals where verification_status = 'verified'),
        'rejected',      (select count(*) from public.professionals where verification_status = 'rejected'),
        'suspended',     (select count(*) from public.professionals where verification_status = 'suspended'));
end;
$$;
revoke all on function public.admin_stats() from public, anon;
grant execute on function public.admin_stats() to authenticated;
