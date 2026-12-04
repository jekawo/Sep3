using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.Request;
using Tagalong.Contracts.Response;

namespace Tagalong.Client.Services;

public class HttpExpenseService : IExpenseService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;

    public HttpExpenseService(HttpClient client, TokenStore tokenStore)
    {
        this.client = client;
        this.tokenStore = tokenStore;
    }
    
    public async Task<ExpenseResponse> CreateExpenseAsync(
        int tripId, CreateExpenseRequest request)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Post, $"/api/trips/{tripId}/expenses", request);

        ExpenseResponse? expense =
            await response.Content.ReadFromJsonAsync<ExpenseResponse>();

        return expense ?? throw new Exception("Could not create expense");
    }
    
    public async Task<List<ExpenseResponse>> GetExpensesAsync(int tripId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, $"/api/trips/{tripId}/expenses");

        List<ExpenseResponse>? expenses =
            await response.Content.ReadFromJsonAsync<List<ExpenseResponse>>();

        return expenses ?? new List<ExpenseResponse>();
    }
    
    public async Task<ExpenseResponse> GetExpenseByIdAsync(
        int tripId, long expenseId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get,
            $"/api/trips/{tripId}/expenses/{expenseId}");

        ExpenseResponse? expense =
            await response.Content.ReadFromJsonAsync<ExpenseResponse>();

        return expense ?? throw new Exception("Could not load expense");
    }
    
    public async Task<ExpenseResponse> UpdateExpenseAsync(
        int tripId, long expenseId, UpdateExpenseRequest request)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Put,
            $"/api/trips/{tripId}/expenses/{expenseId}", request);

        ExpenseResponse? expense =
            await response.Content.ReadFromJsonAsync<ExpenseResponse>();

        return expense ?? throw new Exception("Could not update expense");
    }
    
    public async Task DeleteExpenseAsync(int tripId, long expenseId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Delete,
            $"/api/trips/{tripId}/expenses/{expenseId}");
    }
}