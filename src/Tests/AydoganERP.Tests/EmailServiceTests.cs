using System.Text;
using System.Text.Json;
using BuildingBlocks.Application.Common.Email;
using BuildingBlocks.Application.Common.Interfaces;
using BuildingBlocks.Infrastructure.Email;
using BuildingBlocks.Infrastructure.Inbox;
using BuildingBlocks.Infrastructure.Outbox;
using BuildingBlocks.Infrastructure.Security;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using TenantManagement.Application.Abstractions;
using TenantManagement.Application.Features.Tenants.Commands.CreateTenant;
using TenantManagement.Application.Features.Tenants.Common;
using TenantManagement.Contracts;
using TenantManagement.Domain.Entities;
using TenantManagement.Infrastructure.Data;

namespace AydoganERP.Tests;

public class EmailServiceTests
{
    private static readonly string TestEncryptionKey = Convert.ToBase64String(Enumerable.Repeat((byte)7, 32).ToArray());

    [Fact]
    public void EmailOptions_Validate_Disabled_AllowsPlaceholderSmtpSettings()
    {
        var options = new EmailOptions
        {
            Enabled = false,
            FrontendBaseUrl = "http://localhost:5173",
            FromAddress = "",
            Smtp = new SmtpOptions { Host = "", Port = 0, TimeoutSeconds = 0 }
        };

        options.Validate();
    }

    [Theory]
    [InlineData("not-a-url")]
    [InlineData("ftp://app.aydoganerp.com")]
    [InlineData("")]
    public void EmailOptions_Validate_RejectsInvalidFrontendBaseUrl(string url)
    {
        var options = new EmailOptions { Enabled = false, FrontendBaseUrl = url };

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void EmailOptions_Validate_Enabled_AcceptsValidConfiguration()
    {
        var options = CreateEnabledOptions();

        options.Validate();
        Assert.False(options.Smtp.CheckCertificateRevocation);
    }

    [Theory]
    [InlineData("", "smtp.example.com", 587, 30, SmtpSecurityMode.StartTls)]
    [InlineData("invalid-email", "smtp.example.com", 587, 30, SmtpSecurityMode.StartTls)]
    [InlineData("noreply@aydoganerp.com", "", 587, 30, SmtpSecurityMode.StartTls)]
    [InlineData("noreply@aydoganerp.com", "smtp.example.com", 0, 30, SmtpSecurityMode.StartTls)]
    [InlineData("noreply@aydoganerp.com", "smtp.example.com", 70000, 30, SmtpSecurityMode.StartTls)]
    [InlineData("noreply@aydoganerp.com", "smtp.example.com", 587, 0, SmtpSecurityMode.StartTls)]
    [InlineData("noreply@aydoganerp.com", "smtp.example.com", 587, 301, SmtpSecurityMode.StartTls)]
    [InlineData("noreply@aydoganerp.com", "smtp.example.com", 587, 30, (SmtpSecurityMode)99)]
    public void EmailOptions_Validate_Enabled_RejectsInvalidSettings(
        string fromAddress,
        string host,
        int port,
        int timeoutSeconds,
        SmtpSecurityMode security)
    {
        var options = new EmailOptions
        {
            Enabled = true,
            FrontendBaseUrl = "https://app.aydoganerp.com",
            FromAddress = fromAddress,
            FromName = "AydoganERP",
            Smtp = new SmtpOptions
            {
                Host = host,
                Port = port,
                TimeoutSeconds = timeoutSeconds,
                Security = security
            }
        };

        Assert.Throws<InvalidOperationException>(options.Validate);
    }

    [Fact]
    public void EmailLinkBuilder_NormalizesTrailingSlash_AndEncodesToken()
    {
        var builder = new EmailLinkBuilder(Options.Create(new EmailOptions
        {
            FrontendBaseUrl = "https://app.aydoganerp.com/// "
        }));

        Assert.Equal(
            "https://app.aydoganerp.com/auth/accept-invitation?token=abc%2B123%2F%3D",
            builder.BuildAcceptInvitationUrl("abc+123/="));
        Assert.Equal("https://app.aydoganerp.com/auth/login", builder.BuildLoginUrl());
    }

    [Fact]
    public void EmailLinkBuilder_SupportsCustomInvitationAndLoginPaths()
    {
        var builder = new EmailLinkBuilder(Options.Create(new EmailOptions
        {
            FrontendBaseUrl = "https://bulutpars.com/",
            AcceptInvitationPath = "accept-invitation/",
            LoginPath = "/login/"
        }));

        Assert.Equal(
            "https://bulutpars.com/accept-invitation?token=tok123",
            builder.BuildAcceptInvitationUrl("tok123"));
        Assert.Equal("https://bulutpars.com/login", builder.BuildLoginUrl());
    }

    [Fact]
    public void EmbeddedEmailTemplateRenderer_EncodesDoubleBrace_AndKeepsTripleBraceRaw()
    {
        var renderer = CreateTenantTemplateRenderer();

        var html = renderer.Render("TenantWelcome", new Dictionary<string, string?>
        {
            ["Title"] = "Hoş Geldiniz",
            ["IntroText"] = "Merhaba",
            ["TenantName"] = "<script>alert(1)</script> A.Ş.",
            ["Subdomain"] = "demo-firma",
            ["CustomDomainRow"] = "<tr><td>Özel</td><td>erp.demo.com</td></tr>",
            ["PlanLabel"] = "Kurumsal",
            ["AdminEmail"] = "admin@demo.com",
            ["ExpirationRow"] = "",
            ["ActionUrl"] = "https://app.aydoganerp.com/auth/login",
            ["ActionButtonText"] = "Giriş Yap",
            ["ActionNote"] = "Not",
            ["Year"] = "2026"
        });

        Assert.Contains("&lt;script&gt;alert(1)&lt;/script&gt; A.Ş.", html);
        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains("<tr><td>Özel</td><td>erp.demo.com</td></tr>", html);
    }

    [Fact]
    public void EmbeddedEmailTemplateRenderer_MissingTemplate_ThrowsFileNotFound()
    {
        var renderer = CreateTenantTemplateRenderer();

        Assert.Throws<FileNotFoundException>(() =>
            renderer.Render("DoesNotExist", new Dictionary<string, string?>()));
    }

    [Fact]
    public void TenantWelcomeEmailBuilder_NewInvitation_BuildsInvitationEmailInTurkeyTime()
    {
        var builder = new TenantWelcomeEmailBuilder(
            CreateTenantTemplateRenderer(),
            new EmailLinkBuilder(Options.Create(new EmailOptions { FrontendBaseUrl = "https://app.aydoganerp.com" })));

        var expiresAtUtc = new DateTime(2026, 12, 31, 10, 30, 0, DateTimeKind.Utc);
        var message = builder.Build(
            "Acme <Teknoloji>",
            "acme",
            "erp.acme.com",
            TenantPlans.Standard,
            new TenantAdminGrant("admin@acme.com", AddedExistingUser: false, "tok_secret_123", expiresAtUtc));

        Assert.Equal("admin@acme.com", message.To);
        Assert.Equal("AydoganERP'ye Hoş Geldiniz — Acme <Teknoloji>", message.Subject);
        Assert.Contains("https://app.aydoganerp.com/auth/accept-invitation?token=tok_secret_123", message.HtmlBody);
        Assert.Contains("Acme &lt;Teknoloji&gt;", message.HtmlBody);
        Assert.Contains("Standart", message.HtmlBody);
        Assert.Contains("erp.acme.com", message.HtmlBody);
        Assert.Contains("31.12.2026 13:30 TSİ", message.HtmlBody);
        Assert.Contains("Hesabımı Oluştur ve Başla", message.HtmlBody);
        Assert.NotNull(message.TextBody);
        Assert.Contains("https://app.aydoganerp.com/auth/accept-invitation?token=tok_secret_123", message.TextBody);
        Assert.Contains("31.12.2026 13:30 TSİ", message.TextBody);
    }

    [Fact]
    public void TenantWelcomeEmailBuilder_ExistingUser_BuildsLoginEmailWithoutExpirationRow()
    {
        var builder = new TenantWelcomeEmailBuilder(
            CreateTenantTemplateRenderer(),
            new EmailLinkBuilder(Options.Create(new EmailOptions { FrontendBaseUrl = "https://app.aydoganerp.com" })));

        var message = builder.Build(
            "Beta Lojistik",
            "beta",
            customDomain: null,
            TenantPlans.Enterprise,
            new TenantAdminGrant("existing@beta.com", AddedExistingUser: true, InvitationToken: null, InvitationExpiresAt: null));

        Assert.Equal("existing@beta.com", message.To);
        Assert.Equal("Yeni Kiracı Yetkiniz Hazır — Beta Lojistik", message.Subject);
        Assert.Contains("https://app.aydoganerp.com/auth/login", message.HtmlBody);
        Assert.Contains("Kurumsal", message.HtmlBody);
        Assert.Contains("Sisteme Giriş Yap", message.HtmlBody);
        Assert.DoesNotContain("Davet Geçerlilik", message.HtmlBody);
        Assert.DoesNotContain("Özel Alan Adı", message.HtmlBody);
    }

    [Fact]
    public async Task SmtpEmailSender_WhenDisabled_CompletesWithoutConnecting()
    {
        var sender = new SmtpEmailSender(
            Options.Create(new EmailOptions { Enabled = false }),
            NullLogger<SmtpEmailSender>.Instance);

        await sender.SendAsync(new EmailMessage("user@test.local", "Test", "<p>Hi</p>", "Hi"));
    }

    [Fact]
    public void SmtpEmailSender_BuildMimeMessage_PopulatesAllHeadersBodyAndAttachments()
    {
        var options = CreateEnabledOptions();
        var pdfBytes = Encoding.UTF8.GetBytes("%PDF-1.4");
        var message = new EmailMessage(
            To: "to@example.com",
            Subject: "Konu",
            HtmlBody: "<p>Merhaba</p>",
            TextBody: "Merhaba",
            Cc: ["cc@example.com"],
            Bcc: ["bcc@example.com"],
            ReplyTo: "reply@example.com",
            Attachments: [new EmailAttachment("test.pdf", "application/pdf", pdfBytes)]);

        using var mime = SmtpEmailSender.BuildMimeMessage(options, message);

        Assert.Equal("AydoganERP", mime.From.Mailboxes.Single().Name);
        Assert.Equal("noreply@aydoganerp.com", mime.From.Mailboxes.Single().Address);
        Assert.EndsWith("@aydoganerp.com", mime.MessageId, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("to@example.com", mime.To.Mailboxes.Single().Address);
        Assert.Equal("cc@example.com", mime.Cc.Mailboxes.Single().Address);
        Assert.Equal("bcc@example.com", mime.Bcc.Mailboxes.Single().Address);
        Assert.Equal("reply@example.com", mime.ReplyTo.Mailboxes.Single().Address);
        Assert.Equal("Konu", mime.Subject);
        Assert.Contains("<p>Merhaba</p>", mime.HtmlBody);
        Assert.Equal("Merhaba", mime.TextBody);
        Assert.Single(mime.Attachments);
    }

    [Fact]
    public async Task SendEmailConsumer_UnprotectsBody_AndDeduplicatesByInboxMessageId()
    {
        using var db = CreateInMemoryMasterDb();
        var protector = CreateSecretProtector();
        var fakeSender = new RecordingEmailSender();
        var consumer = new SendEmailConsumer(fakeSender, protector, db);

        var ev = new SendEmailRequestedEvent(
            To: "admin@demo.com",
            Subject: "Hoş Geldiniz",
            HtmlBody: protector.Protect("<p>token=SECRET123</p>", SendEmailRequestedEvent.BodyProtectionPurpose),
            TextBody: protector.Protect("token=SECRET123", SendEmailRequestedEvent.BodyProtectionPurpose),
            IsBodyProtected: true);

        var messageId = Guid.NewGuid();
        var context = CreateConsumeContext(ev, messageId);

        await consumer.Consume(context);
        await consumer.Consume(context);

        var sent = Assert.Single(fakeSender.Messages);
        Assert.Equal("admin@demo.com", sent.To);
        Assert.Equal("Hoş Geldiniz", sent.Subject);
        Assert.Equal("<p>token=SECRET123</p>", sent.HtmlBody);
        Assert.Equal("token=SECRET123", sent.TextBody);
        Assert.Equal(1, await db.InboxMessages.CountAsync(m => m.MessageId == messageId));
    }

    [Fact]
    public async Task CreateTenantCommandHandler_EnqueuesEncryptedWelcomeEmail_OnSuccess()
    {
        using var db = CreateInMemoryMasterDb();
        var protector = CreateSecretProtector();
        var rawToken = "INVITE_TOKEN_PLAIN_999";
        var onboarding = new FakeOnboarding(new OnboardedTenant(
            Guid.NewGuid(),
            new TenantAdminGrant("owner@acme.com", AddedExistingUser: false, rawToken, DateTime.UtcNow.AddDays(7))));
        var welcomeBuilder = new TenantWelcomeEmailBuilder(
            CreateTenantTemplateRenderer(),
            new EmailLinkBuilder(Options.Create(new EmailOptions { FrontendBaseUrl = "https://app.aydoganerp.com" })));
        var handler = new CreateTenantCommandHandler(db, onboarding, new FakeSuperAdmin(), welcomeBuilder, protector);

        var result = await handler.Handle(
            new CreateTenantCommand("Acme A.Ş.", "acme", null, TenantPlans.Basic, "owner@acme.com"),
            CancellationToken.None);

        Assert.NotNull(result);
        var outboxMessage = Assert.Single(await db.OutboxMessages.ToListAsync());
        Assert.DoesNotContain(rawToken, outboxMessage.Payload);

        var deserialized = JsonSerializer.Deserialize<SendEmailRequestedEvent>(outboxMessage.Payload);
        Assert.NotNull(deserialized);
        Assert.True(deserialized.IsBodyProtected);
        Assert.Equal("owner@acme.com", deserialized.To);
        var decryptedHtml = protector.Unprotect(deserialized.HtmlBody, SendEmailRequestedEvent.BodyProtectionPurpose);
        Assert.Contains(rawToken, decryptedHtml);
    }

    [Fact]
    public async Task CreateTenantCommandHandler_DoesNotEnqueueEmail_WhenDomainConflicts()
    {
        using var db = CreateInMemoryMasterDb();
        var protector = CreateSecretProtector();
        var onboarding = new FakeOnboarding(result: null);
        var welcomeBuilder = new TenantWelcomeEmailBuilder(
            CreateTenantTemplateRenderer(),
            new EmailLinkBuilder(Options.Create(new EmailOptions { FrontendBaseUrl = "https://app.aydoganerp.com" })));
        var handler = new CreateTenantCommandHandler(db, onboarding, new FakeSuperAdmin(), welcomeBuilder, protector);

        var result = await handler.Handle(
            new CreateTenantCommand("Acme A.Ş.", "taken", null, TenantPlans.Basic, "owner@acme.com"),
            CancellationToken.None);

        Assert.Null(result);
        Assert.Empty(await db.OutboxMessages.ToListAsync());
    }

    private static EmailOptions CreateEnabledOptions() =>
        new()
        {
            Enabled = true,
            FrontendBaseUrl = "https://app.aydoganerp.com",
            FromAddress = "noreply@aydoganerp.com",
            FromName = "AydoganERP",
            Smtp = new SmtpOptions
            {
                Host = "smtp.example.com",
                Port = 587,
                Security = SmtpSecurityMode.StartTls,
                TimeoutSeconds = 30
            }
        };

    private static EmbeddedEmailTemplateRenderer CreateTenantTemplateRenderer() =>
        new([new EmailTemplateSource(typeof(TenantWelcomeEmailBuilder).Assembly, "TenantManagement.Application.Templates")]);

    private static AesGcmSecretProtector CreateSecretProtector() =>
        new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Encryption:ActiveKeyId"] = "test1",
            ["Encryption:Keys:test1"] = TestEncryptionKey
        }).Build());

    private static MasterDbContext CreateInMemoryMasterDb()
    {
        var options = new DbContextOptionsBuilder<MasterDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new MasterDbContext(options);
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        public List<EmailMessage> Messages { get; } = [];

        public Task SendAsync(EmailMessage message, CancellationToken cancellationToken = default)
        {
            Messages.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeOnboarding(OnboardedTenant? result) : ITenantAdminOnboarding
    {
        public Task<OnboardedTenant?> CreateTenantAsync(NewTenant tenant, string adminEmail, Guid invitedByUserId,
            CancellationToken cancellationToken = default) => Task.FromResult(result);

        public Task<TenantAdminGrant> GrantAdminAsync(Guid tenantId, string adminEmail, Guid invitedByUserId,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    private sealed class FakeSuperAdmin : ICurrentUserService
    {
        public string Ip => "127.0.0.1";
        public string UserEmail => "superadmin@test.local";
        public Guid? UserId => Guid.Parse("99999999-9999-9999-9999-999999999999");
        public bool IsSuperAdmin => true;
        public IReadOnlySet<string> Permissions { get; } = new HashSet<string>();
        public IReadOnlySet<string> TenantPermissions { get; } = new HashSet<string>();
        public bool CanAccessAllBranches => true;
    }

    private static ConsumeContext<T> CreateConsumeContext<T>(T message, Guid messageId)
        where T : class
    {
        var proxy = System.Reflection.DispatchProxy.Create<ConsumeContext<T>, ConsumeContextProxy<T>>();
        ((ConsumeContextProxy<T>)(object)proxy).Initialize(message, messageId);
        return proxy;
    }

    private class ConsumeContextProxy<T> : System.Reflection.DispatchProxy
        where T : class
    {
        private T _message = null!;
        private Guid _messageId;

        public void Initialize(T message, Guid messageId)
        {
            _message = message;
            _messageId = messageId;
        }

        protected override object? Invoke(System.Reflection.MethodInfo? targetMethod, object?[]? args) =>
            targetMethod?.Name switch
            {
                "get_Message" => _message,
                "get_MessageId" => (Guid?)_messageId,
                "get_CancellationToken" => CancellationToken.None,
                _ => throw new NotSupportedException($"Unexpected call to {targetMethod?.Name}")
            };
    }
}
