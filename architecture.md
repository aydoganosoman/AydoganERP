# Multi-Tenant SaaS Mimarisi & Altyapı Tasarım Dokümanı (v2)

Bu doküman 200 satır kuralına uygun olarak konu bazlı alt dokümanlara bölünmüştür:

1. [Genel Mimari, PostgreSQL RLS, Modül Yapısı ve Migration Temelleri](docs/architecture/01-overview-and-rls.md) (Bölüm 1–8)
2. [RLS Güvenliği, Connection Pooling, Auth, Background Jobs ve Observability](docs/architecture/02-rls-security-and-runtime.md) (Bölüm 9–15)
3. [Tenant Provisioning, KVKK/Yedekleme, Test ve Transactional Outbox + Inbox](docs/architecture/03-provisioning-and-messaging.md) (Bölüm 16–23)
4. [E-Fatura/E-Arşiv Entegrasyonu, Numaralandırma, Idempotency ve Saga](docs/architecture/04-einvoice-and-resilience.md) (Bölüm 24–27)
5. [Custom Fields, Raporlama, Workflow, API Versiyonlama, CI/CD, Audit ve Webhooks](docs/architecture/05-extensibility-and-ops.md) (Bölüm 28–36)

## İlgili Mimari Kurallar

- [CQRS & Application Katmanı Kuralları](docs/rules/cqrs-architecture.md)
- [Messaging: Transactional Outbox & Inbox Kuralları](docs/rules/messaging-outbox-inbox.md)
