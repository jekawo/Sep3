package tagalong.server;

import io.grpc.Server;
import io.grpc.ServerBuilder;
import tagalong.dao.*;
import tagalong.database.DatabaseConnection;

import java.io.IOException;
import java.sql.Connection;
import java.sql.SQLException;

/** Entry point of the data server. */
public class TagalongServer
{
  /** Wires the DAOs and services together and serves gRPC. */
  public static void main(String[] args)
      throws IOException, InterruptedException
  {

    TripDAOImpl tripDAO = new TripDAOImpl();
    ActivityDAOImpl activityDAO = new ActivityDAOImpl();
    VoteDAOImpl voteDAO = new VoteDAOImpl();
    ExpenseDAOImpl expenseDAO = new ExpenseDAOImpl();
    TripAccess tripAccess = new TripAccess(tripDAO);

    Server server = ServerBuilder
        .forPort(5001)
        .addService(new UserServiceImpl(new UserDAOImpl()))
        .addService(new RefreshTokenServiceImpl(new RefreshTokenDAOImpl()))
        .addService(new TripServiceImpl(tripDAO))
        .addService(new InviteServiceImpl(new InviteLinkDAOImpl(), new DirectInviteDAOImpl(), tripDAO, new UserDAOImpl()))
        .addService(new ActivityServiceImpl(activityDAO, voteDAO, tripAccess))
        .addService(new VoteServiceImpl(activityDAO, voteDAO, tripAccess))
        .addService(new BudgetServiceImpl(new BudgetDAOImpl(), tripAccess))
        .addService(new ExpenseServiceImpl(expenseDAO, tripAccess))
        .addService(new TravelBookingServiceImpl(new TravelBookingDAOImpl(), tripAccess))
        .addService(new EmergencyContactServiceImpl(
            new EmergencyContactDAOImpl(), tripAccess))
        .addService(new StayBookingServiceImpl(new StayBookingDAOImpl(), tripAccess))
        .addService(new BookingAttachmentServiceImpl(new BookingAttachmentDAOImpl()))
        .addService(new KeyServiceImpl(new KeyDAOImpl()))
        .addService(new NotificationServiceImpl(new NotificationDAOImpl()))
        .build();

    try (Connection connection = DatabaseConnection.getConnection())
    {
      System.out.println("Connected to PostgreSQL");
    }
    catch (SQLException e)
    {
      System.out.println("Database connection failed!");
      e.printStackTrace();
    }

    server.start();

    // Stop taking requests first, then close the pooled database connections.
    Runtime.getRuntime().addShutdownHook(new Thread(() ->
    {
      server.shutdown();
      DatabaseConnection.close();
    }));

    System.out.println("Tagalong gRPC server started on port 5001");

    server.awaitTermination();
  }
}
