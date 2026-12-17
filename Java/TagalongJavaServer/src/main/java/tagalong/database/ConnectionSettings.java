package tagalong.database;

import java.net.URLDecoder;
import java.nio.charset.StandardCharsets;
import java.sql.SQLException;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Where and how to connect to the database: a JDBC url plus the user and password.
 *
 * They come from one setting, DB_CONNECTION_STRING, in either form:
 *   postgresql://user:password@host:5432/database?sslmode=require
 *   jdbc:postgresql://host:5432/database?user=...&password=...
 * The older DB_URL, DB_USER and DB_PASSWORD still work when DB_CONNECTION_STRING is not set.
 *
 * Error messages never contain the connection string, because it holds the password.
 */
record ConnectionSettings(String jdbcUrl, String user, String password)
{
  // postgresql://user:password@host[:port]/database[?options]
  private static final Pattern URI_FORM =
      Pattern.compile("^postgres(?:ql)?://([^:@/?#]+)(?::([^@/?#]*))?@([^@/?#]+/[^@]+)$");

  /** Reads the settings from the environment variables. */
  static ConnectionSettings fromEnvironment() throws SQLException
  {
    String connectionString = System.getenv("DB_CONNECTION_STRING");
    if (connectionString != null && !connectionString.isBlank())
    {
      return parse(connectionString.trim());
    }

    String url = System.getenv("DB_URL");
    if (url == null || url.isBlank())
    {
      throw new SQLException("DB_CONNECTION_STRING is not set");
    }
    return new ConnectionSettings(url, System.getenv("DB_USER"), System.getenv("DB_PASSWORD"));
  }

  /** Parses a postgresql:// or jdbc: connection string. */
  static ConnectionSettings parse(String connectionString) throws SQLException
  {
    // A JDBC url is used as it is. JDBC reads the user and password from its query parameters.
    if (connectionString.startsWith("jdbc:"))
    {
      return new ConnectionSettings(connectionString, null, null);
    }

    Matcher matcher = URI_FORM.matcher(connectionString);
    if (!matcher.matches())
    {
      throw new SQLException("DB_CONNECTION_STRING must look like "
          + "postgresql://user:password@host:5432/database (percent-encode @ : / ? # in the user "
          + "or password) or start with jdbc:");
    }

    // JDBC does not accept the user:password@ part, so it is split off.
    String password = matcher.group(2) == null ? null : decode(matcher.group(2));
    return new ConnectionSettings("jdbc:postgresql://" + matcher.group(3), decode(matcher.group(1)), password);
  }

  // URLDecoder would turn "+" into a space, which a password may contain.
  private static String decode(String value)
  {
    return URLDecoder.decode(value.replace("+", "%2B"), StandardCharsets.UTF_8);
  }
}
