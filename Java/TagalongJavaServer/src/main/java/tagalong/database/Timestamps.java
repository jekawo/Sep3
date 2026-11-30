package tagalong.database;

import com.google.protobuf.Timestamp;

import java.time.Instant;

public final class Timestamps
{
    private Timestamps()
    {
    }

    public static Timestamp toProto(Instant instant)
    {
        return Timestamp.newBuilder()
                .setSeconds(instant.getEpochSecond())
                .setNanos(instant.getNano())
                .build();
    }
}
