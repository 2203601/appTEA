-- Apellido del niño: obligatorio en la app para los perfiles nuevos. Los perfiles creados antes quedan
-- sin apellido (null) y se muestran solo con el nombre.
alter table public.profiles add column last_name text;
