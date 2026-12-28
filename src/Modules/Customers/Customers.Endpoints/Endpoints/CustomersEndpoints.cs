using BuildingBlocks.Application.Messaging;
using BuildingBlocks.Infrastructure.Security;
using Carter;
using Customers.Application.Features.Customers.Commands.ChangeCustomerStatus;
using Customers.Application.Features.Customers.Commands.CreateCustomer;
using Customers.Application.Features.Customers.Commands.UpdateCustomer;
using Customers.Application.Features.Customers.Queries.CheckCustomerCode;
using Customers.Application.Features.Customers.Queries.GetCustomerById;
using Customers.Application.Features.Customers.Queries.GetNextCustomerCode;
using Customers.Application.Features.Customers.Queries.ListCustomers;
using Customers.Application.Features.Customers.Queries.LookupCustomers;
using Customers.Domain.Entities;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Customers.Domain.Enums;

namespace Customers.Endpoints.Endpoints;

public class CustomersEndpoints : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/customers").WithTags("Customers - Customers");

        group.MapGet("/", async (
                ISender sender,
                CancellationToken cancellationToken,
                int page = 1,
                int pageSize = 20,
                string? q = null,
                CustomerType? type = null,
                CustomerStatus? status = null,
                Guid? cityId = null,
                string? balanceStatus = null,
                PartyType? partyType = null,
                string? sortBy = null,
                bool sortDesc = false) =>
                TypedResults.Ok(await sender.Send(
                    new ListCustomersQuery(page, pageSize, q, type, status, cityId, balanceStatus, partyType, sortBy, sortDesc),
                    cancellationToken)))
            .RequirePermission("customer.read")
            .WithSummary("Cari kartları listele")
            .WithDescription("Müşteri, tedarikçi veya her iki türdeki cari kartları borç/alacak/bakiye özetleriyle sayfalı listeler. Arama (`q`), tür (`type`), durum (`status`), il (`cityId`), bakiye durumu (`balanceStatus`: `debit`|`credit`|`zero`) ve kişi/kurum türü (`partyType`) ile filtrelenebilir; `sortBy` (`code`, `customerName`, `cityName`, `debitTotal`, `creditTotal`, `balance`, `status`) ve `sortDesc` ile sıralanabilir.");

        group.MapGet("/lookup", async (
                ISender sender,
                CancellationToken cancellationToken,
                string? q = null,
                Guid? id = null,
                CustomerType? type = null) =>
                TypedResults.Ok(await sender.Send(new LookupCustomersQuery(q, id, type), cancellationToken)))
            .RequirePermission("customer.read")
            .WithSummary("Cari seçim listesi (lookup) getir")
            .WithDescription("Fatura, irsaliye ve tahsilat formlarındaki arama/seçim kutuları için hafif cari kart listesi döndürür. İsteğe bağlı olarak metin (`q`), belirli kimlik (`id`) veya cari türüne (`type`) göre daraltılabilir.");

        group.MapGet("/check-code", async (
                string code,
                Guid? excludeCustomerId,
                ISender sender,
                CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.Send(new CheckCustomerCodeQuery(code, excludeCustomerId), cancellationToken)))
            .RequirePermission("customer.read")
            .WithSummary("Cari kodu müsaitlik kontrolü yap")
            .WithDescription("Verilen cari kodunun şirket içinde başka bir cari kartta kullanılıp kullanılmadığını kontrol eder. Güncelleme sırasında mevcut kaydı hariç tutmak için `excludeCustomerId` gönderilebilir.");

        group.MapGet("/next-code", async (
                ISender sender,
                CancellationToken cancellationToken,
                string? prefix = null) =>
                TypedResults.Ok(new NextCustomerCodeResponse(await sender.Send(new GetNextCustomerCodeQuery(prefix), cancellationToken))))
            .RequirePermission("customer.read")
            .WithSummary("Sıradaki cari kodunu öner")
            .WithDescription("Şirketin cari kod sayacına veya verilen öneke (`prefix`) göre kullanılabilecek bir sonraki cari kodunu hesaplar. Yeni cari kart oluşturma ekranında otomatik kod önerisi için kullanılır.");

        group.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.Send(new GetCustomerByIdQuery(id), cancellationToken)))
            .RequirePermission("customer.read")
            .WithSummary("Cari kart detayını getir")
            .WithDescription("Kimliği (`id`) verilen müşteri veya tedarikçi kartının iletişim, vergi ve adres dahil tüm detay bilgilerini döndürür.");

        group.MapPost("/", async (CreateCustomerCommand command, ISender sender, CancellationToken cancellationToken) =>
            {
                var customer = await sender.Send(command, cancellationToken);
                return TypedResults.Created($"/api/customers/{customer.Id}", customer);
            })
            .RequirePermission("customer.create")
            .WithSummary("Yeni cari kart oluştur")
            .WithDescription("Aktif şirket altında yeni bir müşteri, tedarikçi veya çift yönlü cari kart oluşturur. Oluşturulan kaydı ve `Location` başlığını `201 Created` olarak döndürür.");

        group.MapPut("/{id:guid}", async (Guid id, UpdateCustomerCommand command, ISender sender, CancellationToken cancellationToken) =>
                TypedResults.Ok(await sender.Send(command with { Id = id }, cancellationToken)))
            .RequirePermission("customer.update")
            .WithSummary("Cari kartı güncelle")
            .WithDescription("Belirtilen cari kartın unvan, vergi, iletişim, adres ve ticari bilgilerini günceller. Rota üzerindeki `id` değeri komut gövdesiyle eşleştirilir.");

        group.MapPatch("/{id:guid}/status", async (Guid id, ChangeStatusRequest request, ISender sender, CancellationToken cancellationToken) =>
            {
                await sender.Send(new ChangeCustomerStatusCommand(id, request.Status), cancellationToken);
                return TypedResults.NoContent();
            })
            .RequirePermission("customer.update")
            .WithSummary("Cari kart durumunu değiştir")
            .WithDescription("Cari kartı aktif veya pasif duruma alır. Pasif yapılan cariler geçmiş belgelerini korur ancak yeni işlem seçimlerinde gizlenebilir.");
    }
}

public record ChangeStatusRequest(CustomerStatus Status);
public record NextCustomerCodeResponse(string Code);
