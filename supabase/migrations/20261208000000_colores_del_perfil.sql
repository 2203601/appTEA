-- Colores que elige el adulto para cada perfil.
-- El fondo va en accessibility_config.color_palette (ya existía); falta la intensidad.
alter table public.accessibility_config add column if not exists intensity text;
