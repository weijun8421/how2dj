-- HOW 2 DJ cloud schema (v1.2)
-- Apply to a Supabase project's Postgres database.

create table if not exists public.user_settings (
  user_id uuid primary key references auth.users(id) on delete cascade,
  config jsonb not null default '{}'::jsonb,
  updated_at timestamptz not null default now()
);

create table if not exists public.tracks (
  track_key text primary key,
  title text not null default '',
  artist text not null default '',
  album text,
  bpm double precision,
  key text,
  isrc text,
  duration_ms bigint,
  source text,
  updated_at timestamptz not null default now()
);

create table if not exists public.play_events (
  id bigint generated always as identity primary key,
  user_id uuid not null references auth.users(id) on delete cascade,
  client_event_id text not null,
  track_key text not null,
  next_track_key text,
  transition_seconds double precision,
  transition_beat double precision,
  played_at timestamptz not null,
  session_id text,
  source text,
  created_at timestamptz not null default now(),
  unique (user_id, client_event_id)
);

create index if not exists play_events_track_idx
  on public.play_events (track_key) where next_track_key is not null;
create index if not exists play_events_user_time_idx
  on public.play_events (user_id, played_at desc);

create table if not exists public.sets (
  id uuid primary key default gen_random_uuid(),
  user_id uuid not null references auth.users(id) on delete cascade,
  title text not null default '',
  description text not null default '',
  style text,
  author_name text not null default '',
  is_public boolean not null default false,
  items jsonb not null default '[]'::jsonb,
  imported_from uuid,
  created_at timestamptz not null default now(),
  updated_at timestamptz not null default now(),
  published_at timestamptz
);

create index if not exists sets_public_idx on public.sets (is_public, updated_at desc);
create index if not exists sets_user_idx on public.sets (user_id, updated_at desc);

alter table public.user_settings enable row level security;
alter table public.tracks enable row level security;
alter table public.play_events enable row level security;
alter table public.sets enable row level security;

drop policy if exists "own settings" on public.user_settings;
create policy "own settings" on public.user_settings
  for all to authenticated
  using (auth.uid() = user_id)
  with check (auth.uid() = user_id);

drop policy if exists "tracks read" on public.tracks;
create policy "tracks read" on public.tracks
  for select to anon, authenticated using (true);

drop policy if exists "own events insert" on public.play_events;
create policy "own events insert" on public.play_events
  for insert to authenticated with check (auth.uid() = user_id);

drop policy if exists "own events read" on public.play_events;
create policy "own events read" on public.play_events
  for select to authenticated using (auth.uid() = user_id);

drop policy if exists "sets read" on public.sets;
create policy "sets read" on public.sets
  for select to anon, authenticated using (is_public or auth.uid() = user_id);

drop policy if exists "sets create" on public.sets;
create policy "sets create" on public.sets
  for insert to authenticated with check (auth.uid() = user_id);

drop policy if exists "sets update" on public.sets;
create policy "sets update" on public.sets
  for update to authenticated
  using (auth.uid() = user_id)
  with check (auth.uid() = user_id);

drop policy if exists "sets delete" on public.sets;
create policy "sets delete" on public.sets
  for delete to authenticated using (auth.uid() = user_id);

grant usage on schema public to anon, authenticated;
grant select on public.tracks to anon, authenticated;
grant select, insert, update on public.user_settings to authenticated;
grant select, insert on public.play_events to authenticated;
grant usage, select on sequence public.play_events_id_seq to authenticated;
grant select on public.sets to anon, authenticated;
grant insert, update, delete on public.sets to authenticated;

create or replace function public.set_updated_at()
returns trigger
language plpgsql
as $$
begin
  new.updated_at = now();
  return new;
end;
$$;

drop trigger if exists user_settings_updated_at on public.user_settings;
create trigger user_settings_updated_at
  before update on public.user_settings
  for each row execute function public.set_updated_at();

drop trigger if exists sets_updated_at on public.sets;
create trigger sets_updated_at
  before update on public.sets
  for each row execute function public.set_updated_at();

create or replace function public.ingest_play_events(p_events jsonb, p_tracks jsonb default '[]'::jsonb)
returns integer
language plpgsql
security definer
set search_path = public, pg_temp
as $$
declare
  uid uuid := auth.uid();
  n integer := 0;
begin
  if uid is null then
    raise exception 'not authenticated' using errcode = '28000';
  end if;

  if p_tracks is not null then
    insert into public.tracks(track_key, title, artist, album, bpm, key, isrc, duration_ms, source, updated_at)
    select
      t->>'track_key',
      coalesce(t->>'title', ''),
      coalesce(t->>'artist', ''),
      nullif(t->>'album', ''),
      nullif(t->>'bpm', '')::double precision,
      nullif(t->>'key', ''),
      nullif(t->>'isrc', ''),
      nullif(t->>'duration_ms', '')::bigint,
      nullif(t->>'source', ''),
      now()
    from jsonb_array_elements(p_tracks) t
    where coalesce(t->>'track_key', '') <> ''
    on conflict (track_key) do update set
      title = coalesce(nullif(excluded.title, ''), public.tracks.title),
      artist = coalesce(nullif(excluded.artist, ''), public.tracks.artist),
      album = coalesce(excluded.album, public.tracks.album),
      bpm = coalesce(excluded.bpm, public.tracks.bpm),
      key = coalesce(excluded.key, public.tracks.key),
      isrc = coalesce(excluded.isrc, public.tracks.isrc),
      duration_ms = coalesce(excluded.duration_ms, public.tracks.duration_ms),
      source = coalesce(excluded.source, public.tracks.source),
      updated_at = now();
  end if;

  if p_events is not null then
    insert into public.play_events(
      user_id, client_event_id, track_key, next_track_key,
      transition_seconds, transition_beat, played_at, session_id, source
    )
    select
      uid,
      e->>'client_event_id',
      e->>'track_key',
      nullif(e->>'next_track_key', ''),
      nullif(e->>'transition_seconds', '')::double precision,
      nullif(e->>'transition_beat', '')::double precision,
      coalesce(nullif(e->>'played_at', '')::timestamptz, now()),
      nullif(e->>'session_id', ''),
      nullif(e->>'source', '')
    from jsonb_array_elements(p_events) e
    where coalesce(e->>'client_event_id', '') <> ''
      and coalesce(e->>'track_key', '') <> ''
    on conflict (user_id, client_event_id) do nothing;

    get diagnostics n = row_count;
  end if;

  return n;
end;
$$;

revoke all on function public.ingest_play_events(jsonb, jsonb) from public;
grant execute on function public.ingest_play_events(jsonb, jsonb) to authenticated;

create or replace function public.next_track_recommendations(p_track text, p_limit integer default 5)
returns table(
  next_track_key text,
  title text,
  artist text,
  bpm double precision,
  key text,
  n bigint,
  share double precision,
  avg_seconds double precision,
  dj_count bigint
)
language sql
stable
security definer
set search_path = public, pg_temp
as $$
  with total as (
    select count(*)::double precision t
    from public.play_events
    where track_key = p_track and next_track_key is not null
  ),
  agg as (
    select
      e.next_track_key,
      count(*)::bigint n,
      count(distinct e.user_id)::bigint dj_count,
      avg(e.transition_seconds)::double precision avg_seconds
    from public.play_events e
    where e.track_key = p_track and e.next_track_key is not null
    group by e.next_track_key
  )
  select
    a.next_track_key,
    coalesce(tr.title, '') as title,
    coalesce(tr.artist, '') as artist,
    tr.bpm,
    tr.key,
    a.n,
    case when (select t from total) > 0
      then least(1.0, a.n::double precision / (select t from total))
      else 0 end as share,
    a.avg_seconds,
    a.dj_count
  from agg a
  left join public.tracks tr on tr.track_key = a.next_track_key
  order by a.n desc, a.dj_count desc, a.avg_seconds asc nulls last, a.next_track_key
  limit least(greatest(coalesce(p_limit, 5), 1), 20);
$$;

revoke all on function public.next_track_recommendations(text, integer) from public;
grant execute on function public.next_track_recommendations(text, integer) to authenticated;
