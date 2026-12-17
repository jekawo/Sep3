-- User accounts and their wrapped keys.
CREATE TABLE IF NOT EXISTS users (
    id            BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    username      TEXT NOT NULL,
    email         TEXT NOT NULL,
    password_hash TEXT NOT NULL,
    password_salt TEXT NOT NULL,
    -- Display name. Optional, since registration does not ask for it.
    name          TEXT
);

-- Adds the column to databases created before it existed.
ALTER TABLE users ADD COLUMN IF NOT EXISTS name TEXT;

-- Set when the account is deleted. The row stays, anonymized, because trips other people
-- share still point to it (who created or paid for something).
ALTER TABLE users ADD COLUMN IF NOT EXISTS deleted_at TIMESTAMPTZ;

-- Usernames and emails are unique regardless of upper and lower case.
CREATE UNIQUE INDEX IF NOT EXISTS users_username_unique ON users (lower(username));
CREATE UNIQUE INDEX IF NOT EXISTS users_email_unique ON users (lower(email));

-- Login sessions. Only the token's hash is stored.
CREATE TABLE IF NOT EXISTS refresh_tokens (
    token_hash TEXT PRIMARY KEY,
    user_id    BIGINT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    expires_at TIMESTAMPTZ NOT NULL,
    used       BOOLEAN NOT NULL DEFAULT FALSE
);

-- A user's emergency contacts, told apart by phone number. The primary key also serves the
-- lookups by user_id, so no extra index is needed.
CREATE TABLE IF NOT EXISTS emergency_contacts (
    user_id    BIGINT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    name       VARCHAR(100) NOT NULL,
    phone      VARCHAR(30) NOT NULL,
    relation   VARCHAR(50),
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    PRIMARY KEY (user_id, phone)
);

-- Group trips.
CREATE TABLE IF NOT EXISTS trips (
    id          BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    title       TEXT NOT NULL,
    destination TEXT,
    start_date  DATE,
    end_date    DATE,
    description TEXT,
    budget      NUMERIC(12, 2) CHECK (budget >= 0),
    created_by  BIGINT NOT NULL REFERENCES users (id)
);

-- Who is on which trip, with each member's personal budget.
CREATE TABLE IF NOT EXISTS trip_members (
    trip_id   BIGINT NOT NULL REFERENCES trips (id) ON DELETE CASCADE,
    user_id   BIGINT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    joined_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    PRIMARY KEY (trip_id, user_id)
);

-- Activities suggested for a trip.
CREATE TABLE IF NOT EXISTS activities (
    id               BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    trip_id          BIGINT NOT NULL REFERENCES trips (id) ON DELETE CASCADE,
    title            TEXT NOT NULL,
    description      TEXT,
    location         TEXT,
    link             TEXT,
    category         TEXT,
    activity_date    DATE,
    start_time       TIME,
    end_time         TIME,
    price_per_person NUMERIC(12, 2) CHECK (price_per_person >= 0),
    created_by       BIGINT NOT NULL REFERENCES users (id),
    created_at       TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- One vote per user per activity.
CREATE TABLE IF NOT EXISTS votes (
    id          BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    activity_id BIGINT NOT NULL REFERENCES activities (id) ON DELETE CASCADE,
    user_id     BIGINT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    value       SMALLINT NOT NULL CHECK (value IN (-1, 1)),
    UNIQUE (activity_id, user_id)
);

-- Shareable invite links.
CREATE TABLE IF NOT EXISTS trip_invite_links (
    id         BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    trip_id    BIGINT NOT NULL REFERENCES trips (id) ON DELETE CASCADE,
    token      TEXT NOT NULL UNIQUE,
    expires_at TIMESTAMPTZ NOT NULL,
    created_by BIGINT NOT NULL REFERENCES users (id),
    created_at TIMESTAMPTZ NOT NULL DEFAULT now()
);

-- Invites addressed to one username or email.
CREATE TABLE IF NOT EXISTS trip_direct_invites (
    id         BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    trip_id    BIGINT NOT NULL REFERENCES trips (id) ON DELETE CASCADE,
    recipient  TEXT NOT NULL,
    status     TEXT NOT NULL DEFAULT 'PENDING' CHECK (status IN ('PENDING', 'ACCEPTED', 'DECLINED')),
    expires_at TIMESTAMPTZ NOT NULL,
    invited_by BIGINT NOT NULL REFERENCES users (id),
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    UNIQUE (trip_id, recipient)
);

-- Expenses are money someone paid during the trip
-- the amount is always the total even if "per person" was selected
CREATE TABLE IF NOT EXISTS expenses (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    trip_id         BIGINT NOT NULL REFERENCES trips (id) ON DELETE CASCADE,
    title           TEXT NOT NULL,
    amount          NUMERIC(12, 2) NOT NULL CHECK (amount > 0),
    split_type      TEXT NOT NULL CHECK (split_type IN ('TOTAL', 'PER_PERSON')),
    expense_date    DATE NOT NULL,
    paid_by         BIGINT NOT NULL REFERENCES users (id),
    created_by      BIGINT NOT NULL REFERENCES users (id),
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at      TIMESTAMPTZ
);

-- A row per person that an expense is split between
-- Share is what they owe
-- The server works out the shares
CREATE TABLE IF NOT EXISTS expense_participants (
    expense_id      BIGINT NOT NULL REFERENCES expenses (id) ON DELETE CASCADE,
    user_id         BIGINT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    share           NUMERIC(12, 2) NOT NULL CHECK (share >= 0),
    PRIMARY KEY (expense_id, user_id)
);

-- Transport bookings and agreements.
CREATE TABLE IF NOT EXISTS travel_bookings (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    trip_id         BIGINT NOT NULL REFERENCES trips (id) ON DELETE CASCADE,
    kind            TEXT NOT NULL CHECK (kind IN ('BOOKING', 'AGREEMENT')),
    transport       TEXT NOT NULL CHECK (transport IN ('TRAIN', 'FLIGHT', 'BUS', 'CAR', 'FERRY', 'WALK', 'OTHER')),
    from_place      TEXT NOT NULL,
    to_place        TEXT,
    travel_date     DATE NOT NULL,
    departure_time  TIME,
    arrival_time    TIME,
    place           TEXT,
    reference       TEXT,
    comment         TEXT,
    created_by      BIGINT NOT NULL REFERENCES users (id),
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at      TIMESTAMPTZ
);

-- Who travels on each travel booking.
CREATE TABLE IF NOT EXISTS travel_booking_travellers (
    booking_id      BIGINT NOT NULL REFERENCES travel_bookings (id) ON DELETE CASCADE,
    user_id         BIGINT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    PRIMARY KEY (booking_id, user_id)
);

-- Accommodation bookings.
CREATE TABLE IF NOT EXISTS stay_bookings (
    id              BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    trip_id         BIGINT NOT NULL REFERENCES trips (id) ON DELETE CASCADE,
    name            TEXT NOT NULL,
    address         TEXT,
    check_in        DATE NOT NULL,
    check_out       DATE NOT NULL,
    reference       TEXT,
    price           NUMERIC(12, 2) CHECK (price >= 0),
    comment         TEXT,
    created_by      BIGINT NOT NULL REFERENCES users (id),
    created_at      TIMESTAMPTZ NOT NULL DEFAULT now(),
    updated_at      TIMESTAMPTZ,
    CHECK (check_out > check_in)
);

-- Who stays on each stay booking.
CREATE TABLE IF NOT EXISTS stay_booking_guests (
    booking_id      BIGINT NOT NULL REFERENCES stay_bookings (id) ON DELETE CASCADE,
    user_id         BIGINT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    PRIMARY KEY (booking_id, user_id)
);

-- Metadata of the encrypted files on bookings.
CREATE TABLE IF NOT EXISTS booking_attachments (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    stay_booking_id BIGINT REFERENCES stay_bookings (id) ON DELETE CASCADE,
    travel_booking_id BIGINT REFERENCES travel_bookings (id) ON DELETE CASCADE,
    file_name TEXT NOT NULL,
    stored_file_name TEXT NOT NULL UNIQUE,

    content_type TEXT NOT NULL CHECK (
        content_type IN (
            'application/pdf',
            'image/png',
            'image/jpeg'
        )
    ),

    size_bytes BIGINT NOT NULL CHECK (
        size_bytes > 0 AND size_bytes <= 5242880
    ),

    uploaded_by BIGINT NOT NULL REFERENCES users (id),
    uploaded_at TIMESTAMPTZ NOT NULL DEFAULT now(),

    CONSTRAINT exactly_one_booking CHECK (
        (stay_booking_id IS NOT NULL AND travel_booking_id IS NULL)
        OR
        (stay_booking_id IS NULL AND travel_booking_id IS NOT NULL)
    )
);


ALTER TABLE trip_members ADD COLUMN IF NOT EXISTS budget NUMERIC(12, 2) CHECK (budget >= 0);

-- In-app notifications. One row per recipient. read_at is NULL until the user has read it.
-- trip_id is optional context (which trip it is about) and the row goes away with the trip.
CREATE TABLE IF NOT EXISTS notifications (
    id         BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    user_id    BIGINT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    type       TEXT NOT NULL,
    title      TEXT NOT NULL,
    message    TEXT,
    trip_id    BIGINT REFERENCES trips (id) ON DELETE CASCADE,
    created_at TIMESTAMPTZ NOT NULL DEFAULT now(),
    read_at    TIMESTAMPTZ
);

CREATE INDEX IF NOT EXISTS notifications_user_created ON notifications (user_id, created_at DESC);

-- Who caused the notification (the person who sent an invite), and the thing it is about
-- (for an invite, the id in trip_direct_invites). Together with trip_id they let the client show
-- names, dates and the Accept/Decline buttons without extra requests.
ALTER TABLE notifications ADD COLUMN IF NOT EXISTS actor_id BIGINT REFERENCES users (id) ON DELETE SET NULL;
ALTER TABLE notifications ADD COLUMN IF NOT EXISTS reference_id BIGINT;
-- Indexes for the columns the queries look up by. Primary keys and UNIQUE constraints already
-- have one (for example trip_members (trip_id, user_id) and votes (activity_id, user_id)), but
-- only for their first column, so these cover the lookups that start from the other side.
CREATE INDEX IF NOT EXISTS trip_members_user_id ON trip_members (user_id);
CREATE INDEX IF NOT EXISTS activities_trip_id ON activities (trip_id);
CREATE INDEX IF NOT EXISTS expenses_trip_id ON expenses (trip_id);
CREATE INDEX IF NOT EXISTS expense_participants_user_id ON expense_participants (user_id);
CREATE INDEX IF NOT EXISTS travel_bookings_trip_id ON travel_bookings (trip_id);
CREATE INDEX IF NOT EXISTS travel_booking_travellers_user_id ON travel_booking_travellers (user_id);
CREATE INDEX IF NOT EXISTS stay_bookings_trip_id ON stay_bookings (trip_id);
CREATE INDEX IF NOT EXISTS stay_booking_guests_user_id ON stay_booking_guests (user_id);
-- Encrypted attachments, see docs/file-encryption-design.md. All keys are stored encrypted.
ALTER TABLE users ADD COLUMN IF NOT EXISTS public_key TEXT;
ALTER TABLE users ADD COLUMN IF NOT EXISTS wrapped_private_key TEXT;
ALTER TABLE users ADD COLUMN IF NOT EXISTS key_salt TEXT;
ALTER TABLE users ADD COLUMN IF NOT EXISTS recovery_wrapped_private_key TEXT;

ALTER TABLE refresh_tokens ADD COLUMN IF NOT EXISTS wrapped_private_key TEXT;

-- One copy of the trip's key per member, and per invited user.
CREATE TABLE IF NOT EXISTS trip_keys (
    trip_id        BIGINT NOT NULL REFERENCES trips (id) ON DELETE CASCADE,
    user_id        BIGINT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    wrapped_key    TEXT NOT NULL,
    -- True for users who had no key pair yet. Replaced at their next login.
    server_wrapped BOOLEAN NOT NULL DEFAULT FALSE,
    PRIMARY KEY (trip_id, user_id)
);

-- Invite link tokens are stored as hashes from here on. Links made before have no wrapped key,
-- so people joining through them could not open files: they are removed.
ALTER TABLE trip_invite_links ADD COLUMN IF NOT EXISTS wrapped_trip_key TEXT;
DELETE FROM trip_invite_links WHERE wrapped_trip_key IS NULL;

-- Fails if unencrypted attachments exist. Delete them first.
ALTER TABLE booking_attachments ADD COLUMN IF NOT EXISTS wrapped_file_key TEXT NOT NULL;

CREATE INDEX IF NOT EXISTS booking_attachments_stay_id ON booking_attachments (stay_booking_id);
CREATE INDEX IF NOT EXISTS booking_attachments_travel_id ON booking_attachments (travel_booking_id);