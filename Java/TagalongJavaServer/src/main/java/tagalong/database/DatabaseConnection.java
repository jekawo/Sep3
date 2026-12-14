package tagalong.database;

import com.zaxxer.hikari.HikariConfig;
import com.zaxxer.hikari.HikariDataSource;

import java.sql.Connection;
import java.sql.SQLException;

/**
 * Hands out database connections from a pool (HikariCP).
 *
 * Opening a PostgreSQL connection takes tens of milliseconds, so the pool keeps a few open and
 * reuses them. Callers use it exactly as before: get a connection in a try-with-resources block,
 * and close() gives it back to the pool instead of closing it. The pool also rolls back anything
 * left uncommitted and turns auto-commit back on before the next caller gets the connection.
 */
public final class DatabaseConnection
{
  // The most connections open at the same time. Requests beyond that wait for a free one.
  private static final int MAX_CONNECTIONS = 10;

  // How long a request waits for a free connection before it fails.
  private static final long WAIT_MILLIS = 5_000;

  private static volatile HikariDataSource dataSource;

  private DatabaseConnection()
  {
  }

  public static Connection getConnection() throws SQLException
  {
    return dataSource().getConnection();
  }

  /** Closes every pooled connection. Called when the server shuts down. */
  public static synchronized void close()
  {
    if (dataSource != null)
    {
      dataSource.close();
      dataSource = null;
    }
  }

  // Created on first use, so a missing setting is reported as a normal SQLException
  // when the first query runs, like before the pool existed.
  private static HikariDataSource dataSource() throws SQLException
  {
    HikariDataSource current = dataSource;
    if (current != null)
    {
      return current;
    }

    synchronized (DatabaseConnection.class)
    {
      if (dataSource == null)
      {
        String url = System.getenv("DB_URL");
        if (url == null || url.isBlank())
        {
          throw new SQLException("DB_URL is not set");
        }

        HikariConfig config = new HikariConfig();
        config.setPoolName("tagalong");
        config.setJdbcUrl(url);
        config.setUsername(System.getenv("DB_USER"));
        config.setPassword(System.getenv("DB_PASSWORD"));
        config.setMaximumPoolSize(MAX_CONNECTIONS);
        config.setConnectionTimeout(WAIT_MILLIS);
        // Start even when the database is down: getConnection() then fails with an
        // SQLException, which the services already turn into INTERNAL.
        config.setInitializationFailTimeout(-1);

        dataSource = new HikariDataSource(config);
      }
      return dataSource;
    }
  }
}
