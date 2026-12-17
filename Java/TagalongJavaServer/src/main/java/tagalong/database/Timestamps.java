package tagalong.database;

import com.google.protobuf.Timestamp;

import java.time.Instant;

/** Converts between Java and protobuf timestamps. */
public final class Timestamps
{
    private Timestamps()
    {
    }

    /** Converts an instant to a protobuf timestamp. */
    public static Timestamp toProto(Instant instant)
    {
        return Timestamp.newBuilder()
                .setSeconds(instant.getEpochSecond())
                .setNanos(instant.getNano())
                .build();
    }
}
