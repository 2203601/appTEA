-- La familia ve un reporte solo si el profesional lo comparte.
alter table public.reports add column shared boolean not null default false;

-- El profesional vinculado ve los reportes del niño; el adulto, solo los compartidos
drop policy reports_select on public.reports;
create policy reports_select on public.reports for select to authenticated
    using (public.is_professional_of(profile_id) or (shared and public.is_parent_of(profile_id)));

-- Los juegos de un reporte se ven solo si se ve el reporte
drop policy report_games_select on public.report_games;
create policy report_games_select on public.report_games for select to authenticated
    using (exists (select 1 from public.reports r where r.id = report_id));

-- Compartir (o dejar de compartir) es lo único que se puede cambiar, y solo quien generó el reporte
revoke update on public.reports from anon, authenticated;
grant  update (shared) on public.reports to authenticated;
create policy reports_share on public.reports for update to authenticated
    using (generated_by = public.my_professional_id() and public.is_professional_of(profile_id))
    with check (generated_by = public.my_professional_id() and public.is_professional_of(profile_id));
