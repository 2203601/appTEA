-- Fecha de nacimiento del niño: la app calcula la edad a partir de ella, así no queda desactualizada.
alter table public.profiles add column birth_date date;

-- Los perfiles que ya existían solo tienen la edad: se les pone el 1 de enero del año que corresponde,
-- como fecha aproximada, hasta que la familia la corrija desde Editar.
update public.profiles
   set birth_date = make_date(extract(year from current_date)::int - age, 1, 1)
 where birth_date is null and age is not null;

-- La columna age queda solo por los perfiles viejos: la app ya no la lee ni la escribe.
comment on column public.profiles.age is 'En desuso: la edad se calcula a partir de birth_date.';
