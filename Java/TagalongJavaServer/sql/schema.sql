-- Outdated early draft, not used by the server. The current schema is ../database/schema.sql.

create table users (
                       id            bigserial primary key,
                       email         varchar(255) not null unique,
                       name          varchar(100) not null,
                       password_hash varchar(255) not null
);

create table trips (
                       id          bigserial primary key,
                       title       varchar(150) not null,
                       destination varchar(150),
                       start_date  date,
                       end_date    date,
                       description text,
                       created_by  bigint not null references users(id)
);

create table trip_members (
                              trip_id   bigint not null references trips(id) on delete cascade,
                              user_id   bigint not null references users(id) on delete cascade,
                              joined_at timestamptz not null default now(),
                              primary key (trip_id, user_id)
);

create table trip_invites (
                              id         bigserial primary key,
                              trip_id    bigint not null references trips(id) on delete cascade,
                              token      varchar(64) not null unique,
                              expires_at timestamptz not null,
                              created_by bigint not null references users(id)
);

create table activities (
                            id          bigserial primary key,
                            trip_id     bigint not null references trips(id) on delete cascade,
                            title       varchar(150) not null,
                            description text,
                            price       numeric(10,2),
                            location    varchar(200),
                            link        varchar(500),
                            created_by  bigint not null references users(id),
                            created_at  timestamptz not null default now()
);

-- value: 1 = op, -1 = ned. Én stemme pr. bruger pr. aktivitet.
create table votes (
                       id          bigserial primary key,
                       activity_id bigint not null references activities(id) on delete cascade,
                       user_id     bigint not null references users(id) on delete cascade,
                       value       smallint not null check (value in (-1, 1)),
                       unique (activity_id, user_id)
);

create index idx_activities_trip on activities(trip_id);
create index idx_votes_activity  on votes(activity_id);