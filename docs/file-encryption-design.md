# Design: encrypting booking attachments

Status: implemented on `feature/file-encryption`, on top of `sprin3_bookings_files`.

## Requirements

- Files on disk are unreadable without a key that is not on the disk.
- Someone who joins a trip by invite can open its files at once, even if no other member is active.
- Someone who forgets their password does not lose files, also in a trip where they are the only member, as long as they have their recovery code.

## Limits

| An attacker who has | Can read files? |
|---|---|
| The file volume | No |
| The file volume and the database | No |
| Volume, database and server configuration | No, except trips of members without keys yet (see Members without keys) |
| A stolen access token and the server configuration | Yes, that user's trips |
| An invite link and the database | That trip's key |
| Control of the running WebApi | Yes: it sees passwords and plain files |

The trip key covers every member of a trip, while the data server shows an attachment only to the booking's creator and participants. That rule stays an access check; encryption does not enforce it.

This is encryption at rest, not end-to-end encryption. File names, sizes and types stay readable in the database.

## Keys

```
password      ──PBKDF2──> unwraps ─┐
recovery code ──HKDF────> unwraps ─┴─> user private key ──> trip key ──> file key ──> file
```

| Key | Algorithm | Stored as |
|---|---|---|
| Password KEK | PBKDF2-SHA512, 600 000 iterations, 32 bytes | Never stored |
| Recovery code | 16 random bytes, shown to the user | Never stored |
| User key pair | ECDH P-256 | Public key in clear; private key twice, encrypted for the password and for the recovery code |
| Trip key | 32 random bytes | Per member: ephemeral ECDH with the member's public key, HKDF-SHA256, AES-GCM |
| File key | 32 random bytes | AES-GCM encrypted with the trip key |
| Server key | 32 random bytes | Configuration (`FileKeys:ServerKey`), separate from `Jwt:Key` |

- The password salt for keys is **not** `password_salt`. With the same salt and settings, the KEK would equal the first 32 bytes of the stored password hash.
- ECDH P-256 rather than RSA, because the private key (about 140 bytes) has to fit in the access token.
- Every AES-GCM operation uses a new 12-byte nonce. Additional authenticated data ties a value to its owner: the public key for private keys, the user id for the token claim, trip id and user id for trip keys, stored file name for file keys and files.

File layout on disk: `version (1 byte) | nonce (12) | tag (16) | ciphertext`.

## Accounts

### Registration and login

1. Registration generates the key pair, a recovery code and the two encrypted copies of the private key. The response contains the recovery code, shown once.
2. Login verifies the password, then decrypts the private key.
3. A user without keys (registered earlier) gets them at this point, and the login response carries the recovery code. The write only succeeds if no keys exist, so two simultaneous logins end up with the same pair.

No separate password prompt is needed anywhere. A user can create a new recovery code from their profile by entering their password.

The client keeps `LoginResponse` in `sessionStorage`, so it must remove the recovery code before saving it.

### Access token

The JWT gets one claim, `fk`: the private key AES-GCM encrypted with the server key, with the user id as authenticated data. The token is readable by its holder and appears in the SignalR query string, so the raw key must never be in it.

### Forced login

- `OnTokenValidated` rejects a token that has no `fk` claim or one that does not decrypt.
- `Refresh` returns 401 when the stored refresh token has no wrapped private key.
- The client must clear its tokens on a 401. Today it only does so when a refresh fails.

At rollout, every user therefore logs in once. Changing the server key has the same effect.

### Refresh

There is no password during a refresh, so the refresh token carries the key:

- On login, store the private key encrypted with `HKDF(refresh token, "tagalong/refresh-key")` in the token's row. The database holds only the token's hash, so it cannot decrypt this.
- On refresh, decrypt it with the presented token, then store it again under the new token.
- Marking a token as used also clears the stored key.

### Password change

`UserService.Update` already verifies the old password. Decrypt the private key with it, encrypt it with the new password and a new salt, and save it in the same update as the password hash.

### Forgotten password

`POST /api/users/recover` takes username or email, recovery code and new password.

1. Decrypt the private key with the recovery code. Success proves the caller holds the code; any failure gets the same 401. Limit the number of attempts.
2. In one update: new password hash, private key under the new password, private key under a new recovery code.
3. Delete the user's refresh tokens and return the new code.

The key pair does not change, so trip keys and files are untouched. Nothing has to be re-encrypted, whether the trip has one member or many.

### Lost password and recovery code

Nothing can decrypt the private key. After an account reset, other members could share their trips again, but files in trips with no other member are lost. The client says so where it shows the code. A reset flow for this case is not part of this design.

## Trips

**Rule: everyone who can become a member gets a copy of the trip key before or while they join.** Nobody waits for another member.

A trip gets its key when it is created. A trip from before rollout gets one before its first invite, link or upload, and the copies go to all members and open direct invites. The data server saves the set only if the trip has none yet (lock the trip row); otherwise the existing one is read.

| Way in | What happens |
|---|---|
| Creating the trip | Key generated and wrapped for the creator |
| Direct invite | The inviter's request wraps the key for the invitee's public key and saves it just before the invite. Declining deletes it. The data server still requires membership for every file request. |
| Invite link | The creator's request stores the key encrypted with `HKDF(link token, "tagalong/invite-key")` on the link. Accepting presents the token, so WebApi can decrypt it and wrap it for the new member, saved in the same transaction as the membership. |

Invite link tokens are stored in plain text today. Store their hash instead, as for refresh tokens, or the database alone would open the key. `CreateInviteLink` returns the raw token from WebApi, which generated it.

### Members without keys

Only users registered before rollout, and only until their next login, have no public key. Their copy of a trip key is encrypted with the server key and marked as such. Their next login replaces it with a normal copy.

## Files

### Upload

1. Check upload access and validate the file as today (size, extension, content type, signature).
2. Unwrap the uploader's copy of the trip key.
3. Generate a file key, encrypt the content, write it, and save the wrapped file key with the metadata.

`size_bytes` stays the size of the plain file.

### Open

Check access as today, unwrap trip key and file key, decrypt into memory (files are at most 5 MB), return the bytes. A failed tag check is an error and is logged; nothing is returned.

## Changes

### Database

```sql
ALTER TABLE users ADD COLUMN IF NOT EXISTS public_key TEXT;
ALTER TABLE users ADD COLUMN IF NOT EXISTS wrapped_private_key TEXT;
ALTER TABLE users ADD COLUMN IF NOT EXISTS key_salt TEXT;
ALTER TABLE users ADD COLUMN IF NOT EXISTS recovery_wrapped_private_key TEXT;

ALTER TABLE refresh_tokens ADD COLUMN IF NOT EXISTS wrapped_private_key TEXT;

CREATE TABLE IF NOT EXISTS trip_keys (
    trip_id        BIGINT NOT NULL REFERENCES trips (id) ON DELETE CASCADE,
    user_id        BIGINT NOT NULL REFERENCES users (id) ON DELETE CASCADE,
    wrapped_key    TEXT NOT NULL,
    server_wrapped BOOLEAN NOT NULL DEFAULT FALSE,
    PRIMARY KEY (trip_id, user_id)
);

-- token holds the hash from now on
ALTER TABLE trip_invite_links ADD COLUMN IF NOT EXISTS wrapped_trip_key TEXT;

ALTER TABLE booking_attachments ADD COLUMN IF NOT EXISTS wrapped_file_key TEXT NOT NULL;
```

The last statement requires an empty table. See Rollout.

### Java data server

It only stores wrapped values and does no cryptography.

- New `key.proto` / `KeyService`: get and set user keys, get a trip key, create a trip's keys (only if none), save a copy, delete a copy.
- Saving a copy for someone else requires that the caller holds a copy for that trip.
- `InviteService`: a way to read a link's wrapped key by token hash, and accept requests that carry the new member's copy.
- New fields on the user, refresh token and attachment messages and DAOs.

### WebApi

| Where | Change |
|---|---|
| New `Helpers/FileCrypto.cs` | Key generation, wrapping, file encryption |
| New `Services/TripKeyService.cs` | Get or create a trip key, wrap it for members and invitees |
| `UserService`, `UsersController` | Create keys, rewrap on password change, recovery endpoint |
| `AuthenticationService` | `fk` claim, key carried across refreshes, replace server-wrapped copies at login |
| `Program.cs` | `OnTokenValidated` check, read and validate both keys at startup |
| `TripService` | Create the trip key with the trip |
| `InviteService` | Wrap on invite and link, hash link tokens |
| `FileService` | Encrypt in `SaveFile`, decrypt in `Open` |

### Client

- Show the recovery code once, after registration or first login, let the user copy it, and warn that losing both it and the password loses files.
- "Forgot password" page.
- Clear tokens and go to login on a 401, in `AuthorizationHelper.SendAuthorizedAsync`. `HttpFileService.UploadAsync` sends its own request and needs the same.

### Deployment

- A `BookingFiles` volume with `FileStorage__Path` pointing at it. Without it, files disappear when the container is recreated.
- `FileKeys__ServerKey` as an environment variable.

## Deleted bookings and trips

Deleting a booking reads its stored file names first and then removes the files. Deleting a trip, or an account that was the only member of a trip, removes the attachment rows by cascade. The data server reads the stored file names first, in the same transaction, and returns them, and the WebApi then removes the files.

## Who sees an attachment

Unchanged: the booking's creator and guests or travellers. Someone who has just joined sees a file once they are added to that booking.

## Rollout

- The attachment feature is not merged, so ship encryption with it and there are no files to migrate: delete any local test files and rows.
- Delete existing invite links. They have no wrapped key, so people joining through them could not open files. Members create new ones.

## Build order (done)

1. `FileCrypto` with unit tests: round trips, wrong key, altered ciphertext, wrong authenticated data.
2. Schema, protos and DAOs.
3. Register, login, refresh, password change and the forced login.
4. Recovery code and recovery endpoint.
5. Trip keys: creation and every way into a trip.
6. Encrypt and decrypt in `FileService`, file cleanup on delete.
7. Client pages and deployment settings.

Tests to include: a new member opens a file with no other request in between, through both invite paths; a sole member recovers with the code and opens the same file.
