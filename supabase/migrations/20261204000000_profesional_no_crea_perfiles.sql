-- Un profesional no crea perfiles de niños: hasta ahora solo lo impedía la aplicación.
-- La función es security definer para poder mirar la tabla professionals sin depender de sus políticas.
create function public.is_professional()
returns boolean
language sql stable security definer
set search_path = ''
as $$
    select exists (select 1 from public.professionals where user_id = auth.uid())
$$;

-- La familia sigue gestionando sus perfiles igual; solo se agrega la condición al crear o modificar.
drop policy profiles_parent_all on public.profiles;
create policy profiles_parent_all on public.profiles for all to authenticated
    using (user_id = auth.uid())
    with check (user_id = auth.uid() and not public.is_professional());
