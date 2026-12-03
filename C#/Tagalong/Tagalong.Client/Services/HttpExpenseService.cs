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
    
    
}