using System.Text.Json;

namespace AydoganERP.Tests.Integration;

/// <summary>Stock follows documents through the message broker, so a test waits for the inventory module to have answered.</summary>
internal static class StockWait
{
    /// <summary>
    /// The inventory module's record of the document once it has handled it (and, if asked, reached that status). Asserting
    /// "nothing moved" is only meaningful after this.
    /// </summary>
    public static async Task<JsonElement> ForStockAsync(this TestAccounts accounts, string token, string sourceType, Guid sourceId,
        string? status = null)
    {
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (true)
        {
            var document = await accounts.GetJsonAsync($"/api/stock-documents/{sourceType}/{sourceId}", token);
            var current = document.GetProperty("status").GetString();
            if (current != "Pending" && (status is null || current == status))
            {
                return document;
            }

            Assert.True(DateTime.UtcNow < deadline, $"{sourceType} {sourceId} is still {current}, not {status ?? "handled"}.");
            await Task.Delay(100);
        }
    }
}
