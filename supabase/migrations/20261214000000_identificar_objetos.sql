-- Identificar objetos: juego de a dos. La función de subida guarda el lugar del jugador (1 o 2), así el
-- segundo perfil de la familia anota sus resultados en la misma partida. Se puede correr más de una vez.

create or replace function public.upload_game_session(payload jsonb)
returns void
language plpgsql
security definer
set search_path = ''
as $$
declare
    v_profile  uuid := (payload ->> 'profile_id')::uuid;
    v_slot     int  := coalesce((payload ->> 'player_slot')::int, 1);
    s          jsonb := payload -> 'session';
    m          jsonb := payload -> 'metrics';
    d          jsonb;
    v_session  uuid;
    v_participant uuid;
begin
    if auth.uid() is null or v_profile is null or not public.is_parent_of(v_profile) then
        raise exception 'not_allowed' using errcode = '42501';
    end if;
    if s is null then
        raise exception 'missing_session';
    end if;
    if v_slot not in (1, 2) then
        raise exception 'invalid_player_slot';
    end if;
    v_session := (s ->> 'id')::uuid;

    -- una partida que ya existe solo admite a otro jugador si es de un chico de la misma cuenta
    if exists (select 1 from public.game_session_participants where session_id = v_session)
       and not exists (select 1 from public.game_session_participants p
                        where p.session_id = v_session and public.is_parent_of(p.profile_id)) then
        raise exception 'session_belongs_to_another_profile' using errcode = '42501';
    end if;

    insert into public.game_sessions
        (id, game_id, started_at, ended_at, duration_sec, paused_sec, completed, difficulty, level)
    values (
        v_session, (s ->> 'game_id')::uuid, (s ->> 'started_at')::timestamptz, (s ->> 'ended_at')::timestamptz,
        (s ->> 'duration_sec')::int, coalesce((s ->> 'paused_sec')::int, 0),
        coalesce((s ->> 'completed')::boolean, false), s ->> 'difficulty', (s ->> 'level')::int)
    on conflict (id) do nothing;

    insert into public.game_session_participants (session_id, profile_id, player_slot)
    values (v_session, v_profile, v_slot)
    on conflict (session_id, player_slot) do nothing;

    -- si ese lugar de la partida ya era de otro niño, se corta y se revierte todo
    select id into v_participant
      from public.game_session_participants
     where session_id = v_session and player_slot = v_slot and profile_id = v_profile;
    if v_participant is null then
        raise exception 'session_belongs_to_another_profile' using errcode = '42501';
    end if;

    -- las metricas cuelgan del participante (el niño de esta sesion), no de la sesion
    if m is not null then
        insert into public.metrics (id, participant_id, correct_answers, wrong_answers, hints_used, recorded_at)
        values ((m ->> 'id')::uuid, v_participant, (m ->> 'correct_answers')::int, (m ->> 'wrong_answers')::int,
                coalesce((m ->> 'hints_used')::int, 0), coalesce((m ->> 'recorded_at')::timestamptz, now()))
        on conflict (id) do nothing;
    end if;

    for d in select * from jsonb_array_elements(coalesce(payload -> 'details', '[]'::jsonb)) loop
        insert into public.game_metrics_detail (id, participant_id, metric_key, metric_value)
        values ((d ->> 'id')::uuid, v_participant, d ->> 'metric_key', (d ->> 'metric_value')::float)
        on conflict (participant_id, metric_key) do update set metric_value = excluded.metric_value;
    end loop;
end;
$$;

revoke all on function public.upload_game_session(jsonb) from public, anon;
grant execute on function public.upload_game_session(jsonb) to authenticated;

update public.games set is_active = true where name = 'objetos';
