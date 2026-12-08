-- Armario del dino. Cada juego terminado da una estrella; con ellas se compran accesorios.
-- Lo puesto va en profiles.pet_appearance (ya existía); falta lo comprado.
alter table public.profiles add column if not exists pet_items text;

-- Estrellas ganadas por un perfil: sus partidas terminadas.
-- security invoker: valen las políticas de siempre (solo se cuentan partidas que el usuario puede ver).
create or replace function public.pet_stars(p_profile_id uuid)
returns int
language sql
stable
security invoker
set search_path = public
as $$
    select count(*)::int
    from public.game_session_participants p
    join public.game_sessions s on s.id = p.session_id
    where p.profile_id = p_profile_id and s.completed
$$;

revoke all on function public.pet_stars(uuid) from public, anon;
grant execute on function public.pet_stars(uuid) to authenticated;
