-- LinkedArtNet.Alignment store, PostgreSQL. Applied by PostgresAlignmentStore.InitialiseAsync; every statement is
-- idempotent so re-applying is safe. Later versions append statements guarded by schema_version.

-- a big index build wants memory; a session setting, so it applies only to the connection running this script
set maintenance_work_mem = '1GB';

create table if not exists schema_version (
    version     integer primary key,
    applied_at  timestamptz not null default now()
);

create table if not exists entities (
    id                  text primary key,
    dataset             text not null,
    class               text not null,
    label               text,
    labels              text[] not null default '{}',
    normalised_labels   text[] not null default '{}',
    begin_earliest      timestamptz,
    begin_latest        timestamptz,
    end_earliest        timestamptz,
    end_latest          timestamptz,
    lifespan_text       text,
    nationalities       text[] not null default '{}',
    roles               text[] not null default '{}',
    status              text not null default 'provisional',
    merged_into         text references entities(id),
    created_at          timestamptz not null default now(),
    updated_at          timestamptz not null default now(),
    run_id              text
);
create index if not exists entities_dataset_class on entities (dataset, class);
create index if not exists entities_normalised_labels on entities using gin (normalised_labels);
create index if not exists entities_status on entities (status);

create table if not exists entity_equivalents (
    entity_id       text not null references entities(id) on delete cascade,
    uri             text not null,
    source          text not null,
    method          text not null,
    confidence      double precision not null default 1,
    decided_at      timestamptz not null default now(),
    dataset_version text,
    run_id          text,
    primary key (entity_id, uri)
);
create index if not exists entity_equivalents_uri on entity_equivalents (uri);

create table if not exists source_strings (
    id              bigserial primary key,
    dataset         text not null,
    context         text not null,
    raw             text not null,
    normalised      text not null,
    parsed          jsonb,
    first_seen      timestamptz not null default now(),
    last_seen       timestamptz not null default now(),
    occurrences     integer not null default 1,
    unique (dataset, context, normalised)
);
create index if not exists source_strings_normalised on source_strings (dataset, normalised);

create table if not exists decisions (
    id                  bigserial primary key,
    source_string_id    bigint not null references source_strings(id) on delete cascade,
    entity_id           text references entities(id),
    method              text not null,
    evidence            jsonb,
    reviewer            text,
    decided_at          timestamptz not null default now(),
    dataset_version     text,
    run_id              text,
    valid               boolean not null default true
);
create index if not exists decisions_valid_string on decisions (source_string_id) where valid;
create index if not exists decisions_entity on decisions (entity_id);

create table if not exists authority_records (
    uri                 text primary key,
    source              text not null,
    label               text,
    labels              text[] not null default '{}',
    normalised_labels   text[] not null default '{}',
    type                text,
    begin_earliest      timestamptz,
    begin_latest        timestamptz,
    end_earliest        timestamptz,
    end_latest          timestamptz,
    lifespan_text       text,
    same_as             text[] not null default '{}',
    data                jsonb,
    fetched_at          timestamptz not null default now(),
    source_version      text
);
-- the label index is one partial GIN index per source (see version 5 below and PostgresAlignmentStore.EnsureSourceIndexesAsync)
create index if not exists authority_records_same_as on authority_records using gin (same_as);
-- richer statistics on the label array: with the default sample the planner estimated 164,000 matches for a name
-- that had none over ten million rows, and launched parallel workers for every lookup (idempotent)
alter table authority_records alter column normalised_labels set statistics 1000;

create table if not exists runs (
    id              text primary key,
    dataset         text not null,
    manifest        jsonb,
    dumps           jsonb,
    started_at      timestamptz not null default now(),
    finished_at     timestamptz,
    git_sha         text,
    counts          jsonb,
    report          text
);
create index if not exists runs_dataset_started on runs (dataset, started_at desc);

create table if not exists overrides (
    dataset         text not null,
    context         text not null default '',
    normalised      text not null,
    target          text not null,
    source          text not null,
    note            text,
    primary key (dataset, context, normalised)
);

insert into schema_version (version) values (1) on conflict do nothing;

-- version 2 (2026-10-18): the workbench's users, projects, memberships and notes (design doc 12, section 4)

create table if not exists users (
    login           text primary key,
    display_name    text,
    created_at      timestamptz not null default now(),
    last_seen       timestamptz
);

create table if not exists projects (
    dataset         text primary key,
    name            text not null,
    description     text,
    identifier_base text not null,
    manifest        jsonb,
    created_at      timestamptz not null default now(),
    updated_at      timestamptz not null default now()
);

create table if not exists memberships (
    dataset         text not null references projects(dataset) on delete cascade,
    login           text not null references users(login) on delete cascade,
    role            text not null,
    added_at        timestamptz not null default now(),
    primary key (dataset, login)
);

create table if not exists notes (
    id              bigserial primary key,
    dataset         text not null,
    target          text not null,
    author          text,
    text            text not null,
    created_at      timestamptz not null default now()
);
create index if not exists notes_target on notes (dataset, target);

insert into schema_version (version) values (2) on conflict do nothing;

-- version 3 (2026-10-18, after review): a string has at most one valid decision, enforced; each decision records
-- the one it superseded so an undo restores exactly that. Older duplicates, if any, keep only the newest valid.
alter table decisions add column if not exists supersedes bigint references decisions(id);
update decisions d set valid = false
  where d.valid and d.id < (select max(x.id) from decisions x where x.source_string_id = d.source_string_id and x.valid);
create unique index if not exists decisions_one_valid on decisions (source_string_id) where valid;

insert into schema_version (version) values (3) on conflict do nothing;

-- version 4 (2026-10-19) put source and type into one composite GIN label index (btree_gin). Superseded the same day
-- by version 5: in GIN every value carries the list of rows holding it, so the entry for the LoC source listed ten
-- million rows and every LoC lookup walked it. Nothing to do here on a fresh store.
insert into schema_version (version) values (4) on conflict do nothing;

-- version 5 (2026-10-19): one partial GIN label index per source, authority_records_labels_<source>, so a lookup for one
-- source touches only that source's rows and no index entry lists more than that source's rows. The store creates
-- the index for a new source when its records first arrive. authority_sources lists the sources loaded, with their
-- record counts, for the lookups that span every source and for the workbench's indexes page.
create table if not exists authority_sources (
    source      text primary key,
    records     bigint not null default 0,
    loaded_at   timestamptz not null default now()
);
do $$ declare s record; begin
  if not exists (select 1 from schema_version where version >= 5) then
    drop index if exists authority_records_source_labels;
    insert into authority_sources (source, records, loaded_at)
      select source, count(*), coalesce(max(fetched_at), now()) from authority_records group by source
      on conflict (source) do update set records = excluded.records, loaded_at = excluded.loaded_at;
    for s in select source from authority_sources where source ~ '^[a-z0-9_]+$' loop
      execute format('create index if not exists %I on authority_records using gin (normalised_labels) where source = %L', 'authority_records_labels_' || s.source, s.source);
    end loop;
  end if;
end $$;

insert into schema_version (version) values (5) on conflict do nothing;

-- version 6 (2026-10-19): indexes for undoing a run and for the entity side of reconciling. Undoing the first
-- corpus-wide run (36,823 decisions) timed out on the per-entity checks for want of these.
create index if not exists entities_run on entities (run_id);
create index if not exists entities_merged_into on entities (merged_into) where merged_into is not null;
create index if not exists decisions_run on decisions (run_id);
create index if not exists entity_equivalents_run on entity_equivalents (run_id);
create index if not exists source_strings_dataset_context on source_strings (dataset, context);

insert into schema_version (version) values (6) on conflict do nothing;

-- version 7 (2026-10-20): strings made of parts (design doc 10, section 7.6). A list string ("Dublin; New York") is
-- decided as its parts: each part is a source string of its own, shared by every parent that names it, linked here in
-- order. The parent's decision has method 'list' and no entity.
create table if not exists source_string_parts (
    parent_id   bigint not null references source_strings(id) on delete cascade,
    position    integer not null,
    part_id     bigint not null references source_strings(id) on delete cascade,
    role        text,
    primary key (parent_id, position)
);
create index if not exists source_string_parts_part on source_string_parts (part_id);

insert into schema_version (version) values (7) on conflict do nothing;

-- version 8 (2026-10-26): the records behind the strings, for the desk (design doc 12 section 5; the first slice of the
-- collect stage). Up to a few example records per string from a source export: the record's id, title and date, the
-- element the string came from, and the record's naming fields as JSON for the desk's card.
create table if not exists string_examples (
    string_id   bigint not null references source_strings(id) on delete cascade,
    record_id   text not null,
    source      text not null,
    title       text,
    date        text,
    field       text not null,
    record      jsonb,
    primary key (string_id, record_id)
);
create index if not exists string_examples_source on string_examples (source);

insert into schema_version (version) values (8) on conflict do nothing;

-- version 9 (2026-11-07): a skipped string goes to the back of the desk (the owner: "these ones come back to the front of
-- the desk in the next session"). The desk's order is the unskipped by id, then the skipped by when they were skipped.
alter table source_strings add column if not exists skipped_at timestamptz;

insert into schema_version (version) values (9) on conflict do nothing;

-- version 10 (2026-11-07): deleting a string cascades to its decisions, and each decision deleted is checked against every
-- decision's `supersedes`, which had no index, and found by `source_string_id`, whose index covered the valid rows only: the
-- first cleanup-parts timed out on 168 strings. Both paths indexed.
create index if not exists decisions_string on decisions (source_string_id);
create index if not exists decisions_supersedes on decisions (supersedes);

insert into schema_version (version) values (10) on conflict do nothing;

-- version 11 (2026-11-15): records and occurrences (design doc 12 section 14.1 and 14.2). A record is named by its source
-- system and its identifier there, which is unique within one export and not promised to last; an occurrence is a string in
-- a field of a record, every one of them, where string_examples kept three a string. The fingerprint is a hash of what the
-- record says apart from its identifier, for finding a renumbered record at a later collect (14.5; not used yet). A part's
-- occurrence names the whole value it is a part of. string_examples is no longer written or read; it is left in place.
create table if not exists records (
    dataset       text not null,
    system        text not null,
    record_id     text not null,
    title         text,
    date          text,
    fields        jsonb,
    fingerprint   text,
    first_collect text,
    last_collect  text,
    gone_at       timestamptz,
    primary key (dataset, system, record_id)
);
create table if not exists occurrences (
    dataset          text not null,
    system           text not null,
    record_id        text not null,
    string_id        bigint not null references source_strings(id) on delete cascade,
    field            text not null,
    position         integer not null default 0,
    parent_string_id bigint references source_strings(id) on delete set null,
    primary key (dataset, system, record_id, string_id),
    foreign key (dataset, system, record_id) references records (dataset, system, record_id) on delete cascade
);
create index if not exists occurrences_string on occurrences (string_id);
create index if not exists occurrences_parent on occurrences (parent_string_id) where parent_string_id is not null;

insert into schema_version (version) values (11) on conflict do nothing;

-- version 12 (2026-11-15): names set aside on an entity (the owner at "Plymouth", whose TGN record's former name "Sutton"
-- drew the place of publication "Sutton" to it). A name here is one the entity's sources give that the project's strings
-- are not to be matched on: it is out of labels and of normalised_labels, and no update, pull or merge puts it back.
alter table entities add column if not exists set_aside_labels text[] not null default '{}';

insert into schema_version (version) values (12) on conflict do nothing;

-- version 13 (2026-11-22): findings, the cataloguers' list (design doc 12 section 14.4): something a source record could say
-- better, seen by a person at the desk or by a check. A finding names the record by its system and identifier, the field and
-- what it said when the finding was raised. status: open, sent (exported), mended (as a person says), declined.
-- closed_collect and value_after are for the collect that confirms a mend (14.5), not written yet.
create table if not exists findings (
    id              bigserial primary key,
    dataset         text not null,
    system          text not null,
    record_id       text not null,
    field           text,
    value           text,
    kind            text not null,
    suggestion      text,
    why             text,
    string_id       bigint references source_strings(id) on delete set null,
    raised_by       text,
    raised_at       timestamptz not null default now(),
    status          text not null default 'open',
    status_by       text,
    status_at       timestamptz,
    closed_collect  text,
    value_after     text,
    note            text
);
create index if not exists findings_record on findings (dataset, system, record_id);
create index if not exists findings_string on findings (string_id);

insert into schema_version (version) values (13) on conflict do nothing;

-- version 14 (2026-11-23): a decision for one record (design doc 12 section 14.3). The string's decision is the default for every
-- record it is in; a record may carry its own, which wins there: "Kingston" is Kingston, Ontario in a McGill-Queen's book and
-- Kingston upon Thames in a Kingston University one. Keyed on the record, the field and the string's normalised text, not on
-- row numbers, so that it survives a collect. Invalidated, never deleted.
create table if not exists record_decisions (
    id          bigserial primary key,
    dataset     text not null,
    system      text not null,
    record_id   text not null,
    field       text not null,
    normalised  text not null,
    entity_id   text references entities(id),
    method      text not null,
    evidence    jsonb,
    reviewer    text,
    decided_at  timestamptz not null default now(),
    run_id      text,
    valid       boolean not null default true,
    supersedes  bigint references record_decisions(id),
    closed_at   timestamptz,
    closed_why  text
);
create unique index if not exists record_decisions_one_valid on record_decisions (dataset, system, record_id, field, normalised) where valid;
create index if not exists record_decisions_entity on record_decisions (entity_id);

insert into schema_version (version) values (14) on conflict do nothing;

-- version 15 (2026-11-27): names written with a hyphen that a compound heading's split broke, said so at the desk. Where a source writes
-- one mark for the subdivision separator and for a hyphen ("Drury--Lowe family"), and no index holds the name, a reviewer joins it once
-- and the splitter reads it joined wherever it stands. A decision of a person's, kept by name; also the report of hyphens the export lost.
create table if not exists hyphenated_names (
    dataset     text not null,
    normalised  text not null,
    written     text not null,
    reviewer    text,
    added_at    timestamptz not null default now(),
    primary key (dataset, normalised)
);

insert into schema_version (version) values (15) on conflict do nothing;

-- Version 16 (2026-11-27): a record's title, for "an earlier record of this title": the desk's sign of a reprint, whose author may
-- be long dead when a living namesake fits its date.
create index if not exists records_title on records (dataset, lower(title));

insert into schema_version (version) values (16) on conflict do nothing;

-- Version 17 (2026-11-28): the sixth check's list, kept because it takes minutes to make (Align find-cited): a string decided onto an
-- entity none of whose records cites the string's books, and a record of the same name that does. A row a reviewer says is right as it
-- is stays, marked, so that the next making does not bring it back.
create table if not exists cited_elsewhere (
    dataset       text not null,
    string_id     bigint not null references source_strings(id) on delete cascade,
    cited_uri     text not null,
    entity_id     text not null,
    cited_label   text,
    title         text not null,
    citation      text not null,
    found_at      timestamptz not null default now(),
    dismissed_at  timestamptz,
    dismissed_by  text,
    primary key (dataset, string_id, cited_uri)
);

insert into schema_version (version) values (17) on conflict do nothing;

-- Version 18 (2026-11-28): the decisions a person made, newest first, for the project's home page: without it the page read every
-- decision to find the last thirty (1.4 seconds of its 3).
create index if not exists decisions_by_reviewer on decisions (decided_at desc, id desc) where reviewer is not null;

insert into schema_version (version) values (18) on conflict do nothing;

-- Version 19 (2026-11-28): which authority record links to an identifier ("the LoC or Wikidata record whose own links name this VIAF
-- number"): asked for an identifier a source's cataloguers gave (the archive's authorities carry VIAF numbers, which the store has
-- no index of its own for) and by several pages; without it the question read ten million records.
create index if not exists authority_same_as on authority_records using gin (same_as);

insert into schema_version (version) values (19) on conflict do nothing;

-- version 20 (2026-11-29): the address an entity is published under, where that is not its own. A project built afresh beside
-- another in the one store cannot reuse the other's entity ids (they are the store's keys), and what the other project published
-- (PMC's entities are in LUX under their 2024 addresses) must keep its address when the fresh project goes forward. One row an
-- entity, one entity an address: filled by matching (PostgresAlignmentStore.MatchPublishedAsync), read when the project is written out.
create table if not exists published_as (
    entity_id      text primary key references entities(id) on delete cascade,
    dataset        text not null,
    uri            text not null,
    from_dataset   text not null,
    how            text not null,            -- 'identifier': the two share an identifier of a source; 'strings': one of them has none, and they share strings
    shared_strings integer not null,
    matched_at     timestamptz not null default now(),
    unique (dataset, uri)
);
insert into schema_version (version) values (20) on conflict do nothing;

-- version 21 (2026-12-01): what a source's record of a WORK says of who made it, asked on demand by a record's title (the Library of
-- Congress's works at id.loc.gov: Authorities/LocWorks.cs). A record is asked once and the answer kept, the empty answer too: the
-- service asks three seconds between calls, and a card must not wait on it twice.
create table if not exists work_lookups (
    dataset     text not null,
    system      text not null,
    record_id   text not null,
    source      text not null,               -- 'loc'
    title_asked text not null,
    works_found integer not null,            -- works of the record's own title; 0 where the source has none
    asked_at    timestamptz not null default now(),
    primary key (dataset, system, record_id, source)
);
create table if not exists work_agents (
    dataset     text not null,
    system      text not null,
    record_id   text not null,
    source      text not null,
    work_uri    text not null,
    work_title  text,
    agent_uri   text not null,               -- the name record's address, as the indexes key it
    agent_label text,
    primary key (dataset, system, record_id, source, work_uri, agent_uri)
);
insert into schema_version (version) values (21) on conflict do nothing;

-- Version 22: what a helper answered when asked about a family of names (the workbench's Families page), kept so that an answer
-- outlives a restart (the owner, 2026-12-01). One row for a family: the latest answer, which carries the answer it checked.
-- Nothing is decided by a row here; what a person keeps is in the project's manifest.
create table if not exists family_advice (
    dataset   text not null,
    family    text not null,                 -- the family's key, as the families are found
    advice    jsonb not null,
    asked_at  timestamptz not null default now(),
    primary key (dataset, family)
);
insert into schema_version (version) values (22) on conflict do nothing;

-- Version 23: JOBS (the API split, 2026-12-08): anything that takes longer than a page should wait, asked for through the
-- back end and taken in turn by its one runner. Kept here so a job outlives a restart; one found "running" when a back end
-- starts is marked "interrupted". A job's lines are what it said as it went, numbered from 1.
create table if not exists jobs (
    id          text primary key,
    kind        text not null,               -- 'write-output', ...
    dataset     text,                        -- the project it is of; null for a job of no one project (an authority load)
    arguments   jsonb not null default '{}',
    asked_by    text not null,               -- the person it was asked for
    client      text,                        -- the client that asked on their behalf
    state       text not null default 'waiting',  -- waiting, running, done, failed, stopped, interrupted
    asked_at    timestamptz not null default now(),
    started_at  timestamptz,
    ended_at    timestamptz,
    step        text,
    result      jsonb,
    error       text,
    stop_asked  boolean not null default false,
    lines       integer not null default 0
);
create index if not exists jobs_state_asked on jobs (state, asked_at);
create index if not exists jobs_dataset_asked on jobs (dataset, asked_at desc);
create table if not exists job_lines (
    job_id  text not null references jobs (id) on delete cascade,
    n       integer not null,
    at      timestamptz not null default now(),
    step    text,
    text    text not null,
    primary key (job_id, n)
);
insert into schema_version (version) values (23) on conflict do nothing;

-- Version 24: A JOB'S PROGRESS (the owner, 2026-12-08: "for all jobs, it would be good to see progress and estimated completion
-- time"): when the step it is in began, and the latest count the step reported (how many done, of how many where that is
-- known, of what). Estimates are worked out from these and from how long earlier jobs like it took (their lines' times).
alter table jobs add column if not exists step_started_at timestamptz;
alter table jobs add column if not exists progress_done bigint;
alter table jobs add column if not exists progress_total bigint;
alter table jobs add column if not exists progress_unit text;
alter table jobs add column if not exists progress_at timestamptz;
insert into schema_version (version) values (24) on conflict do nothing;

-- Version 25: what a helper said of one string's card at the review desk (step 6, 2026-12-11), asked on demand or read from
-- a file of answers. One row for a string: the latest answer, which carries the hash of the question it was given, so that an
-- answer to a card that has changed since is known for one. Nothing is decided by a row here: a person presses the card's buttons.
create table if not exists desk_advice (
    dataset    text not null,
    string_id  bigint not null,
    advice     jsonb not null,
    asked_at   timestamptz not null default now(),
    primary key (dataset, string_id)
);
insert into schema_version (version) values (25) on conflict do nothing;

-- Version 26: what a helper said of whether a work fits the heading its name was joined to (the list of names decided by a
-- work's record, 2026-12-20), read from a file of answers. One row for a string: the latest answer, with the hash of the
-- question it was given. Nothing is decided or changed by a row here: the list shows it, and a person takes back what is wrong.
create table if not exists fit_advice (
    dataset    text not null,
    string_id  bigint not null,
    advice     jsonb not null,
    asked_at   timestamptz not null default now(),
    primary key (dataset, string_id)
);
insert into schema_version (version) values (26) on conflict do nothing;
