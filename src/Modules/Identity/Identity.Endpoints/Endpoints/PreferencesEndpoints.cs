using System.Text.Json;
using BuildingBlocks.Application.Messaging;
using Carter;
using Identity.Application.Features.Preferences.Commands.DeleteUserPreference;
using Identity.Application.Features.Preferences.Commands.SaveUserPreference;
using Identity.Application.Features.Preferences.Queries.ListUserPreferences;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Identity.Endpoints.Endpoints;

public class PreferencesEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var preferences = app.MapGroup("/api/preferences")
            .RequireAuthorization()
            .WithTags("Identity - Preferences");

        preferences.MapGet("/", async (ISender sender, CancellationToken ct, string? prefix = null, bool globalOnly = false) =>
            TypedResults.Ok(await sender.Send(new ListUserPreferencesQuery(prefix, globalOnly), ct)))
            .WithSummary("Kullanıcı tercihlerini listele")
            .WithDescription("Oturum açmış kullanıcının arayüz ve tablo tercihlerini (filtre, sütun, tema vb.) döndürür. Anahtar öneki (`prefix`) veya yalnızca global tercihler (`globalOnly`) ile filtrelenebilir.");

        preferences.MapPut("/{key}", async (string key, SavePreferenceRequest request, ISender sender, CancellationToken ct) =>
            TypedResults.Ok(await sender.Send(new SaveUserPreferenceCommand(key, request.Value, request.IsGlobal), ct)))
            .WithSummary("Kullanıcı tercihini kaydet")
            .WithDescription("Belirtilen anahtar (`key`) için JSON formatındaki kullanıcı tercihini oluşturur veya günceller. `isGlobal` true ise şirket bağımsız saklanır.");

        preferences.MapDelete("/{key}", async (string key, ISender sender, CancellationToken ct, bool isGlobal = false) =>
        {
            await sender.Send(new DeleteUserPreferenceCommand(key, isGlobal), ct);
            return TypedResults.NoContent();
        })
            .WithSummary("Kullanıcı tercihini sil")
            .WithDescription("Belirtilen anahtara (`key`) ait kayıtlı kullanıcı tercihini kaldırır. Global tercihi silmek için `isGlobal=true` gönderilmelidir.");
    }
}

public record SavePreferenceRequest(JsonElement Value, bool IsGlobal = false);
