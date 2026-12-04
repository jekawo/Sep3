package tagalong.server;

import io.grpc.Server;
import io.grpc.ServerBuilder;
import tagalong.dao.*;
import tagalong.database.DatabaseConnection;

import java.io.IOException;
import java.sql.Connection;
import java.sql.SQLException;

public class TagalongServer
{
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
        .addService(new InviteServiceImpl(new InviteLinkDAOImpl(), new DirectInviteDAOImpl(), tripDAO))
        .addService(new ActivityServiceImpl(activityDAO, voteDAO, tripAccess))
        .addService(new VoteServiceImpl(activityDAO, voteDAO, tripAccess))
        .addService(new BudgetServiceImpl(new BudgetDAOImpl(), tripAccess))
        .addService(new ExpenseServiceImpl(expenseDAO, tripAccess))
        .addService(new EmergencyContactServiceImpl(new EmergencyContactDAOImpl()))
        .addService(new EmergencyContactServiceImpl(
            new EmergencyContactDAOImpl(), tripAccess))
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

    System.out.println("Tagalong gRPC server started on port 5001");

    server.awaitTermination();
  }
}
