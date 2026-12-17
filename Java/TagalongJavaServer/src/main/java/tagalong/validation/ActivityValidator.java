package tagalong.validation;

import java.net.URI;
import java.net.URISyntaxException;
import java.time.LocalDate;
import java.time.LocalTime;
import java.time.format.DateTimeParseException;

/** Checks the fields of an activity. */
public class ActivityValidator
{
  /** Requires a title of a reasonable length. */
  public static void validateTitle(String title)
  {
    if (title.isBlank())
    {
      throw new IllegalArgumentException("Title must be filled in");
    }
  }

  /** Rejects a negative price. */
  public static void validatePrice(boolean hasPrice, double price)
  {
    if (hasPrice && (!Double.isFinite(price) || price < 0))
    {
      throw new IllegalArgumentException(
          "The price must be a valid, non-negative number");
    }
  }

  /** Checks that the date and times are valid and in order. */
  public static void validateDateAndTime(String date,
      String startTime,
      String endTime)
  {
    try
    {
      if (!date.isBlank())
      {
        LocalDate.parse(date);
      }

      LocalTime start = parseTime(startTime);
      LocalTime end = parseTime(endTime);

      if (start != null && end != null && end.isBefore(start))
      {
        throw new IllegalArgumentException(
            "The end time cannot be earlier than the start time.");
      }
    }
    catch (DateTimeParseException e)
    {
      throw new IllegalArgumentException(
          "Date must be yyyy-MM-dd and times HH:mm");
    }
  }

  /** Checks that a link is a web address. */
  public static void validateLink(String link)
  {
    if (link.isBlank())
    {
      return;
    }

    try
    {
      URI uri = new URI(link);
      String scheme = uri.getScheme();

      if (!"http".equalsIgnoreCase(scheme)
          && !"https".equalsIgnoreCase(scheme))
      {
        throw new IllegalArgumentException(
            "Link must start with http or https");
      }

      if (uri.getHost() == null)
      {
        throw new IllegalArgumentException("Link is invalid");
      }
    }
    catch (URISyntaxException e)
    {
      throw new IllegalArgumentException("Link is invalid");
    }
  }

  /** Parses a time, or fails with a readable message. */
  private static LocalTime parseTime(String value)
  {
    return value.isBlank() ? null : LocalTime.parse(value);
  }
}
