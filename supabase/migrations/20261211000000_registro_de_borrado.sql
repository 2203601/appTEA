-- Política de borrado: al eliminar un perfil solo queda registrado QUE se eliminó y CUÁNDO, sin ningún dato
-- del niño ni del adulto. El registro lo hace la base (trigger), así no depende de la app.

create table public.profile_deletions (
    id          uuid primary key default gen_random_uuid(),
    deleted_at  timestamptz not null default now()
);

alter table public.profile_deletions enable row level security;
revoke all on public.profile_deletions from anon, authenticated;
grant select on public.profile_deletions to authenticated;

-- Solo el administrador lo consulta; nadie lo escribe ni lo modifica desde la API
create policy profile_deletions_admin_select on public.profile_deletions for select to authenticated
    using (public.is_admin());

create function public.log_profile_deletion()
returns trigger
language plpgsql
security definer
set search_path = ''
as $$
begin
    insert into public.profile_deletions default values;
    return old;
end;
$$;
revoke all on function public.log_profile_deletion() from public, anon, authenticated;

create trigger profiles_log_deletion
    after delete on public.profiles
    for each row execute function public.log_profile_deletion();

-- Las estadísticas del administrador suman los perfiles eliminados
create or replace function public.admin_stats()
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
        'users',            (select count(*) from public.users),
        'families',         (select count(*) from public.users where role = 'parent'),
        'profiles',         (select count(*) from public.profiles),
        'deleted_profiles', (select count(*) from public.profile_deletions),
        'professionals',    (select count(*) from public.professionals),
        'pending',          (select count(*) from public.professionals where verification_status = 'pending'),
        'verified',         (select count(*) from public.professionals where verification_status = 'verified'),
        'rejected',         (select count(*) from public.professionals where verification_status = 'rejected'),
        'suspended',        (select count(*) from public.professionals where verification_status = 'suspended'));
end;
$$;
revoke all on function public.admin_stats() from public, anon;
grant execute on function public.admin_stats() to authenticated;
