using EInvoice.Abstractions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EInvoice.Integrators.Bien;

// Bien'in herkese açık test hesabı (test ortamı: https://connect-test.bienteknoloji.com.tr/Services/Integration):
//   Kullanıcı adı: Bientest
//   Parola:        Bientest123
// Hesap Bien Teknoloji'nin kendi VKN'si (1700318993) adına. Bağlantı, mükellef sorgusu ve ValidateInvoice çalışıyor;
// 2026-12 itibarıyla bu kullanıcıda seri yetkisi tanımlı olmadığından SendInvoice "Kullanıcı seri yetkileri alınırken
// hata oluştu" diye reddediliyor. Gönderimi denemek için Bien'den seri tanımlatılmalı.
public static class DependencyInjection
{
    public static IServiceCollection AddBienIntegrator(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<BienOptions>(configuration.GetSection(BienOptions.Section));
        services.AddHttpClient(BienIntegrator.HttpClientName, client => client.Timeout = TimeSpan.FromSeconds(60));
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IEInvoiceIntegrator, BienIntegrator>();
        return services;
    }
}
