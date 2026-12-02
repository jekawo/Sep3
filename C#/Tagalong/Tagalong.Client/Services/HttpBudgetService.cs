using System.Net.Http.Json;
using Tagalong.Client.Helpers;
using Tagalong.Client.Services.Interfaces;
using Tagalong.Contracts.DTOs;

namespace Tagalong.Client.Services;

public class HttpBudgetService : IBudgetService
{
    private readonly HttpClient client;
    private readonly TokenStore tokenStore;

    public HttpBudgetService(HttpClient client, TokenStore tokenStore)
    {
        this.client = client;
        this.tokenStore = tokenStore;
    }

    public async Task<BudgetSummaryDto> GetBudgetSummaryAsync(int tripId)
    {
        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Get, $"/api/trips/{tripId}/budget");

        BudgetSummaryDto? summary =
            await response.Content.ReadFromJsonAsync<BudgetSummaryDto>();

        return summary ?? throw new Exception("Could not load the budget");
    }

    public async Task SetBudgetAsync(int tripId, decimal? budget)
    {
        // Written in full: the DTOs namespace has request classes with the same names as these.
        var request = new Tagalong.Contracts.Request.SetBudgetRequest { Budget = budget };

        using HttpResponseMessage response = await client.SendAuthorizedAsync(
            tokenStore, HttpMethod.Put, $"/api/trips/{tripId}/budget", request);
    }
}
