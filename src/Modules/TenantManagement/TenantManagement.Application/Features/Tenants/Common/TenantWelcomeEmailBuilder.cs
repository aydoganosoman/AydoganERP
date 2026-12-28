using System.Globalization;
using System.Net;
using System.Text;
using BuildingBlocks.Application.Common.Email;
using BuildingBlocks.Application.Common.Models;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;

namespace TenantManagement.Application.Features.Tenants.Common;

public sealed class TenantWelcomeEmailBuilder : ITenantWelcomeEmailBuilder
{
    private const string TemplateName = "TenantWelcome";
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IEmailTemplateRenderer _renderer;
    private readonly IEmailLinkBuilder _linkBuilder;

    public TenantWelcomeEmailBuilder(IEmailTemplateRenderer renderer, IEmailLinkBuilder linkBuilder)
    {
        _renderer = renderer;
        _linkBuilder = linkBuilder;
    }

    public EmailMessage Build(
        string tenantName,
        string subdomain,
        string? customDomain,
        string plan,
        TenantAdminGrant admin)
    {
        var isNewInvitation = !admin.AddedExistingUser && !string.IsNullOrWhiteSpace(admin.InvitationToken);
        var planLabel = MapPlanLabel(plan);

        var title = isNewInvitation ? "AydoganERP'ye Hoş Geldiniz" : "Yeni Kiracı Yetkiniz Hazır";
        var subject = isNewInvitation
            ? $"AydoganERP'ye Hoş Geldiniz — {tenantName}"
            : $"Yeni Kiracı Yetkiniz Hazır — {tenantName}";
        var introText = isNewInvitation
            ? $"{tenantName} kiracı hesabınız oluşturuldu. Kiracı yöneticisi (TenantAdmin) olarak hesabınızı aktifleştirmek ve şifrenizi belirlemek için aşağıdaki bağlantıyı kullanabilirsiniz."
            : $"{tenantName} kiracı hesabı oluşturuldu ve mevcut kullanıcı hesabınız bu kiracıya yönetici (TenantAdmin) olarak tanımlandı.";
        var actionUrl = isNewInvitation
            ? _linkBuilder.BuildAcceptInvitationUrl(admin.InvitationToken!)
            : _linkBuilder.BuildLoginUrl();
        var actionButtonText = isNewInvitation ? "Hesabımı Oluştur ve Başla" : "Sisteme Giriş Yap";
        var expirationText = admin.InvitationExpiresAt.HasValue ? FormatTurkeyDateTime(admin.InvitationExpiresAt.Value) : null;
        var actionNote = isNewInvitation
            ? "Bu davet bağlantısı tek kullanımlıktır ve güvenliğiniz için yalnızca belirtilen son geçerlilik tarihine kadar çalışır. Süresi dolarsa sistem yöneticinizden yeni bir davet talep edebilirsiniz."
            : "Mevcut e-posta adresiniz ve şifrenizle giriş yaptıktan sonra kiracı seçim ekranından yeni kiracınıza geçiş yapabilirsiniz.";

        var customDomainRow = string.IsNullOrWhiteSpace(customDomain)
            ? string.Empty
            : $"<tr><td style=\"padding:5px 0;color:#64748b;\">Özel Alan Adı</td><td style=\"padding:5px 0;color:#0f172a;font-weight:600;\">{WebUtility.HtmlEncode(customDomain)}</td></tr>";

        var expirationRow = isNewInvitation && expirationText is not null
            ? $"<tr><td style=\"padding:5px 0;color:#64748b;\">Davet Geçerlilik</td><td style=\"padding:5px 0;color:#b45309;font-weight:600;\">{WebUtility.HtmlEncode(expirationText)}</td></tr>"
            : string.Empty;

        var variables = new Dictionary<string, string?>(StringComparer.Ordinal)
        {
            ["Title"] = title,
            ["IntroText"] = introText,
            ["TenantName"] = tenantName,
            ["Subdomain"] = subdomain,
            ["CustomDomainRow"] = customDomainRow,
            ["PlanLabel"] = planLabel,
            ["AdminEmail"] = admin.Email,
            ["ExpirationRow"] = expirationRow,
            ["ActionUrl"] = actionUrl,
            ["ActionButtonText"] = actionButtonText,
            ["ActionNote"] = actionNote,
            ["Year"] = DateTime.UtcNow.Year.ToString(CultureInfo.InvariantCulture)
        };

        var htmlBody = _renderer.Render(TemplateName, variables);
        var textBody = BuildTextBody(
            title,
            introText,
            tenantName,
            subdomain,
            customDomain,
            planLabel,
            admin.Email,
            isNewInvitation ? expirationText : null,
            actionButtonText,
            actionUrl,
            actionNote
        );

        return new EmailMessage(admin.Email, subject, htmlBody, textBody);
    }

    private static string BuildTextBody(
        string title,
        string introText,
        string tenantName,
        string subdomain,
        string? customDomain,
        string planLabel,
        string adminEmail,
        string? expirationText,
        string actionButtonText,
        string actionUrl,
        string actionNote)
    {
        var sb = new StringBuilder();
        sb.AppendLine(title);
        sb.AppendLine();
        sb.AppendLine(introText);
        sb.AppendLine();
        sb.AppendLine($"Kiracı / Firma: {tenantName}");
        sb.AppendLine($"Alt Alan Adı: {subdomain}");
        if (!string.IsNullOrWhiteSpace(customDomain))
        {
            sb.AppendLine($"Özel Alan Adı: {customDomain}");
        }

        sb.AppendLine($"Plan: {planLabel}");
        sb.AppendLine($"Yönetici E-posta: {adminEmail}");
        if (expirationText is not null)
        {
            sb.AppendLine($"Davet Geçerlilik: {expirationText}");
        }

        sb.AppendLine();
        sb.AppendLine($"{actionButtonText}: {actionUrl}");
        sb.AppendLine();
        sb.AppendLine(actionNote);
        return sb.ToString();
    }

    private static string MapPlanLabel(string plan) =>
        plan switch
        {
            TenantPlans.Basic => "Temel",
            TenantPlans.Standard => "Standart",
            TenantPlans.Enterprise => "Kurumsal",
            _ => plan
        };

    private static string FormatTurkeyDateTime(DateTime utcDateTime)
    {
        var utc = DateTime.SpecifyKind(utcDateTime.ToUniversalTime(), DateTimeKind.Utc);
        var turkeyTime = utc + TurkeyDateRange.Offset;
        return $"{turkeyTime.ToString("dd.MM.yyyy HH:mm", TurkishCulture)} TSİ";
    }
}
