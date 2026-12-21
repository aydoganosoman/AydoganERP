import api from '@/lib/axios';

export type LicenseStatusCode = 0 | 1 | 2 | 3 | 4; // Trial, Active, GracePeriod, Expired, Suspended
export type BillingCycleCode = 0 | 1 | 2; // Monthly, Yearly, Custom
export type CustomerTypeCode = 0 | 1; // Corporate, Individual
export type BillingPaymentStatusCode = 0 | 1 | 2 | 3; // Pending, Paid, Overdue, Waived
export type BillingPaymentMethodCode = 0 | 1 | 2 | 3; // BankTransfer, CreditCard, Cash, CompOrDemo

export interface TenantLicenseEvent {
    id: string;
    eventType: string;
    summary: string;
    oldValue: string | null;
    newValue: string | null;
    note: string | null;
    performedByUserId: string | null;
    createdAt: string;
}

export interface TenantBillingRecord {
    id: string;
    periodStart: string;
    periodEnd: string;
    amount: number;
    vatRate: number;
    totalAmount: number;
    currency: number;
    paymentStatus: BillingPaymentStatusCode;
    paymentMethod: BillingPaymentMethodCode;
    paidAt: string | null;
    invoiceNumber: string | null;
    ettn: string | null;
    notes: string | null;
    createdAt: string;
}

export interface CreateTenantBillingRecordInput {
    periodStart: string;
    periodEnd: string;
    amount: number;
    vatRate: number;
    currency: number;
    paymentStatus: BillingPaymentStatusCode;
    paymentMethod: BillingPaymentMethodCode;
    paidAt: string | null;
    invoiceNumber: string | null;
    ettn: string | null;
    notes: string | null;
    extendLicenseToPeriodEnd: boolean;
}

export interface UpdateTenantBillingRecordInput {
    paymentStatus: BillingPaymentStatusCode;
    paidAt: string | null;
    invoiceNumber: string | null;
    ettn: string | null;
    notes: string | null;
}

export interface TenantBillingProfile {
    customerType: CustomerTypeCode;
    legalTitle: string;
    taxNumber: string | null;
    taxOffice: string | null;
    mersisNo: string | null;
    tradeRegisterNo: string | null;
    isEInvoiceTaxpayer: boolean;
    eInvoiceAlias: string | null;
    country: string;
    cityId: string | null;
    districtId: string | null;
    postalCode: string | null;
    addressLine: string | null;
    contactName: string | null;
    billingEmail: string | null;
    phone: string | null;
    billingCurrency: number;
    billingCycle: BillingCycleCode;
    contractNo: string | null;
    adminNotes: string | null;
    updatedAt: string;
    isComplete: boolean;
}

export interface PlanDefinition {
    key: string;
    userLimit: number | null;
    companyLimit: number | null;
    storageQuotaMb: number | null;
    monthlyEInvoiceLimit: number | null;
}

export interface TenantFeatureState {
    key: string;
    name: string;
    description: string;
    isEnabled: boolean;
    planDefault: boolean;
    isOverridden: boolean;
}

export interface TenantQuotas {
    userLimit: number | null;
    userLimitOverride: number | null;
    companyLimit: number | null;
    companyLimitOverride: number | null;
    storageQuotaMb: number | null;
    storageQuotaMbOverride: number | null;
    monthlyEInvoiceLimit: number | null;
    monthlyEInvoiceLimitOverride: number | null;
    usedStorageBytes: number;
    currentMonthEInvoiceCount: number;
}

export interface TenantSummary {
    id: string;
    name: string;
    subdomain: string;
    customDomain: string | null;
    plan: string;
    isActive: boolean;
    licenseStatus: string;
    licenseEndsAt: string | null;
    trialEndsAt: string | null;
    remainingDays: number | null;
    createdAt: string;
    userCount: number;
    companyCount: number;
    userLimit: number | null;
    companyLimit: number | null;
    billingLegalTitle: string | null;
    billingTaxNumber: string | null;
    billingProfileComplete: boolean;
}

export interface TenantKpiSummary {
    totalCount: number;
    activeCount: number;
    trialCount: number;
    gracePeriodCount: number;
    expiringSoonCount: number;
    expiredCount: number;
    suspendedCount: number;
    missingBillingInfoCount: number;
}

export interface TenantMemberRole {
    roleName: string;
    companyId: string | null;
}

export interface TenantMember {
    userId: string;
    email: string;
    status: string;
    roles: TenantMemberRole[];
}

export interface TenantCompany {
    id: string;
    name: string;
    isDefault: boolean;
    status: number;
    taxNumber: string | null;
}

export interface PendingInvitation {
    id: string;
    email: string;
    expiresAt: string;
    roleNames: string[];
}

export interface TenantDetail {
    id: string;
    name: string;
    subdomain: string;
    customDomain: string | null;
    plan: string;
    isActive: boolean;
    licenseStatus: LicenseStatusCode;
    effectiveLicenseStatus: string;
    licenseStartsAt: string | null;
    licenseEndsAt: string | null;
    trialEndsAt: string | null;
    gracePeriodDays: number;
    remainingDays: number | null;
    suspensionReason: string | null;
    createdAt: string;
    userLimit: number | null;
    /** The hand-set limit: null follows the plan, 0 means no limit. */
    userLimitOverride: number | null;
    quotas: TenantQuotas;
    features: TenantFeatureState[];
    billingProfile: TenantBillingProfile | null;
    companies: TenantCompany[];
    users: TenantMember[];
    pendingInvitations: PendingInvitation[];
}

/** An existing account joins at once; a new address gets an invitation link, shown only this once. */
export interface TenantAdminGrant {
    email: string;
    addedExistingUser: boolean;
    invitationToken: string | null;
    invitationExpiresAt: string | null;
}

export interface PagedResult<T> {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
}

export interface TenantQuery {
    search?: string;
    isActive?: boolean;
    plan?: string;
    licenseStatus?: string;
    expiringWithinDays?: number;
    missingBillingInfo?: boolean;
    sortBy?: string;
    sortDesc?: boolean;
    page: number;
    pageSize: number;
}

export interface InitialBillingInput {
    customerType: CustomerTypeCode;
    legalTitle: string;
    taxNumber: string | null;
    taxOffice: string | null;
    billingEmail: string | null;
    phone: string | null;
    addressLine: string | null;
}

export interface NewTenant {
    name: string;
    subdomain: string;
    customDomain: string | null;
    plan: string;
    adminEmail: string;
    licenseStatus?: LicenseStatusCode;
    licenseEndsAt?: string | null;
    trialEndsAt?: string | null;
    gracePeriodDays?: number;
    billing?: InitialBillingInput | null;
}

export interface UpdateTenantProfileInput {
    name: string;
    customDomain: string | null;
}

export interface UpdateTenantLicenseInput {
    licenseStatus: LicenseStatusCode;
    licenseStartsAt: string | null;
    licenseEndsAt: string | null;
    trialEndsAt: string | null;
    gracePeriodDays: number;
}

export interface UpsertTenantBillingInput {
    customerType: CustomerTypeCode;
    legalTitle: string;
    taxNumber: string | null;
    taxOffice: string | null;
    mersisNo: string | null;
    tradeRegisterNo: string | null;
    isEInvoiceTaxpayer: boolean;
    eInvoiceAlias: string | null;
    country: string;
    cityId: string | null;
    districtId: string | null;
    postalCode: string | null;
    addressLine: string | null;
    contactName: string | null;
    billingEmail: string | null;
    phone: string | null;
    billingCurrency: number;
    billingCycle: BillingCycleCode;
    contractNo: string | null;
    adminNotes: string | null;
}

export interface UpdateTenantQuotasInput {
    userLimitOverride: number | null;
    companyLimitOverride: number | null;
    storageQuotaMbOverride: number | null;
    monthlyEInvoiceLimitOverride: number | null;
}

export const tenantApi = {
    list: (query: TenantQuery) => api.get<PagedResult<TenantSummary>>('/tenants', { params: query }).then((r) => r.data),
    summary: () => api.get<TenantKpiSummary>('/tenants/summary').then((r) => r.data),
    get: (id: string) => api.get<TenantDetail>(`/tenants/${id}`).then((r) => r.data),
    plans: () => api.get<string[]>('/tenants/plans').then((r) => r.data),
    planCatalog: () => api.get<PlanDefinition[]>('/tenants/plans/catalog').then((r) => r.data),
    create: (tenant: NewTenant) => api.post<{ id: string; admin: TenantAdminGrant }>('/tenants', tenant).then((r) => r.data),
    updateProfile: (id: string, input: UpdateTenantProfileInput) => api.put(`/tenants/${id}`, input),
    updateLicense: (id: string, input: UpdateTenantLicenseInput) =>
        api.put<{ effectiveLicenseStatus: string }>(`/tenants/${id}/license`, input).then((r) => r.data),
    upsertBilling: (id: string, input: UpsertTenantBillingInput) =>
        api.put<TenantBillingProfile>(`/tenants/${id}/billing`, input).then((r) => r.data),
    copyBillingFromCompany: (id: string, companyId: string) =>
        api.post<TenantBillingProfile>(`/tenants/${id}/billing/copy-from-company/${companyId}`).then((r) => r.data),
    grantAdmin: (id: string, email: string) => api.post<TenantAdminGrant>(`/tenants/${id}/admins`, { email }).then((r) => r.data),
    suspend: (id: string, reason?: string | null) => api.post(`/tenants/${id}/suspend`, reason ? { reason } : {}),
    reactivate: (id: string) => api.post(`/tenants/${id}/reactivate`),
    changeUserLimit: (id: string, limit: number | null) => api.put<{ userLimit: number | null }>(`/tenants/${id}/user-limit`, { limit }).then((r) => r.data),
    updateQuotas: (id: string, input: UpdateTenantQuotasInput) => api.put<TenantQuotas>(`/tenants/${id}/quotas`, input).then((r) => r.data),
    setFeature: (id: string, featureKey: string, isEnabled: boolean | null) =>
        api.put<TenantFeatureState>(`/tenants/${id}/features/${encodeURIComponent(featureKey)}`, { isEnabled }).then((r) => r.data),
    resetFeatures: (id: string) => api.post(`/tenants/${id}/features/reset`),
    licenseEvents: (id: string, take = 50) =>
        api.get<TenantLicenseEvent[]>(`/tenants/${id}/license-events`, { params: { take } }).then((r) => r.data),
    billingRecords: (id: string) =>
        api.get<TenantBillingRecord[]>(`/tenants/${id}/billing-records`).then((r) => r.data),
    createBillingRecord: (id: string, input: CreateTenantBillingRecordInput) =>
        api.post<TenantBillingRecord>(`/tenants/${id}/billing-records`, input).then((r) => r.data),
    updateBillingRecord: (id: string, recordId: string, input: UpdateTenantBillingRecordInput) =>
        api.patch<TenantBillingRecord>(`/tenants/${id}/billing-records/${recordId}`, input).then((r) => r.data),
    deleteBillingRecord: (id: string, recordId: string) =>
        api.delete(`/tenants/${id}/billing-records/${recordId}`),
    changePlan: (id: string, plan: string) => api.put<{ plan: string }>(`/tenants/${id}/plan`, { plan }).then((r) => r.data)
};

const planLabels: Record<string, string> = { Basic: 'Temel', Standard: 'Standart', Enterprise: 'Kurumsal' };

export function planLabel(plan: string): string {
    return planLabels[plan] ?? plan;
}

export function planOptions(plans: string[]) {
    return plans.map((value) => ({ value, label: planLabel(value) }));
}

export const licenseStatusOptions = [
    { value: 0 as LicenseStatusCode, key: 'Trial', label: 'Deneme' },
    { value: 1 as LicenseStatusCode, key: 'Active', label: 'Aktif' },
    { value: 2 as LicenseStatusCode, key: 'GracePeriod', label: 'Ek Süre' },
    { value: 3 as LicenseStatusCode, key: 'Expired', label: 'Süresi Dolmuş' },
    { value: 4 as LicenseStatusCode, key: 'Suspended', label: 'Askıda' }
];

const licenseStatusLabels: Record<string, string> = {
    Trial: 'Deneme',
    Active: 'Aktif',
    GracePeriod: 'Ek Süre',
    Expired: 'Süresi Dolmuş',
    Suspended: 'Askıda'
};

export function licenseStatusLabel(status: string): string {
    return licenseStatusLabels[status] ?? status;
}

export function licenseStatusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (status) {
        case 'Active':
            return 'success';
        case 'Trial':
            return 'info';
        case 'GracePeriod':
            return 'warn';
        case 'Expired':
        case 'Suspended':
            return 'danger';
        default:
            return 'secondary';
    }
}

export const customerTypeOptions = [
    { value: 0 as CustomerTypeCode, label: 'Tüzel Kişi (Şirket)' },
    { value: 1 as CustomerTypeCode, label: 'Gerçek Kişi (Şahıs)' }
];

export function customerTypeLabel(type: CustomerTypeCode): string {
    return type === 1 ? 'Gerçek Kişi (Şahıs)' : 'Tüzel Kişi (Şirket)';
}

export const billingCycleOptions = [
    { value: 0 as BillingCycleCode, label: 'Aylık' },
    { value: 1 as BillingCycleCode, label: 'Yıllık' },
    { value: 2 as BillingCycleCode, label: 'Özel' }
];

export function billingCycleLabel(cycle: BillingCycleCode): string {
    return billingCycleOptions.find((o) => o.value === cycle)?.label ?? 'Aylık';
}

export const billingCurrencyOptions = [
    { value: 0, label: 'TRY (₺)' },
    { value: 1, label: 'USD ($)' },
    { value: 2, label: 'EUR (€)' },
    { value: 3, label: 'GBP (£)' }
];

export function billingCurrencyLabel(code: number): string {
    return billingCurrencyOptions.find((o) => o.value === code)?.label ?? 'TRY (₺)';
}

const memberStatusLabels: Record<string, string> = { Active: 'Aktif', Suspended: 'Askıda', Invited: 'Davet edildi' };

export function memberStatusLabel(status: string): string {
    return memberStatusLabels[status] ?? status;
}

const companyStatusLabels: Record<number, string> = { 0: 'Aktif', 1: 'Askıda' };

export function companyStatusLabel(status: number): string {
    return companyStatusLabels[status] ?? String(status);
}

/** The page where an invited person sets their password. */
export function invitationLink(token: string): string {
    return `${window.location.origin}/auth/accept-invitation?token=${encodeURIComponent(token)}`;
}

export function isEmail(value: string): boolean {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value.trim());
}

export function formatDate(value: string | null | undefined): string {
    return value ? new Date(value).toLocaleDateString('tr-TR', { day: '2-digit', month: '2-digit', year: 'numeric' }) : '-';
}

/** The server's answer in words a person can act on; some endpoints answer with a plain string. */
export function tenantErrorMessage(error: any, fallback = 'İşlem tamamlanamadı.'): string {
    const status = error?.response?.status;
    const body = error?.response?.data;
    if (typeof body === 'string' && body) return body;
    if (body?.errors) {
        const messages = Object.values(body.errors as Record<string, string[]>).flat();
        if (messages.length) return messages.join(' ');
    }
    if (body?.code === 'tenant_suspended' || body?.code === 'tenant_license_expired') return body.title;
    if (body?.detail) return body.detail;
    if (status === 403) return 'Bu işlem için yetkiniz yok.';
    if (status === 404) return 'Kiracı bulunamadı.';
    return body?.title ?? fallback;
}

export function userLimitLabel(limit: number | null): string {
    return limit === null ? 'Sınırsız' : String(limit);
}

export function formatStorageMb(mb: number | null): string {
    if (mb === null) return 'Sınırsız';
    if (mb >= 1024) {
        const gb = mb / 1024;
        return Number.isInteger(gb) ? `${gb} GB` : `${gb.toFixed(1)} GB`;
    }
    return `${mb} MB`;
}

export function formatBytes(bytes: number): string {
    if (!bytes || bytes <= 0) return '0 MB';
    const mb = bytes / (1024 * 1024);
    if (mb >= 1024) return `${(mb / 1024).toFixed(2)} GB`;
    if (mb >= 0.1) return `${mb.toFixed(1)} MB`;
    return `${(bytes / 1024).toFixed(0)} KB`;
}

export function quotaPercent(used: number, limit: number | null): number {
    if (limit === null || limit <= 0) return 0;
    return Math.min(100, Math.round((used / limit) * 100));
}

export const paymentStatusOptions = [
    { value: 0 as BillingPaymentStatusCode, label: 'Bekliyor' },
    { value: 1 as BillingPaymentStatusCode, label: 'Ödendi' },
    { value: 2 as BillingPaymentStatusCode, label: 'Gecikmiş' },
    { value: 3 as BillingPaymentStatusCode, label: 'Ücretsiz / Muaf' }
];

export function paymentStatusLabel(status: BillingPaymentStatusCode): string {
    return paymentStatusOptions.find((o) => o.value === status)?.label ?? String(status);
}

export function paymentStatusSeverity(status: BillingPaymentStatusCode): 'success' | 'warn' | 'danger' | 'secondary' {
    switch (status) {
        case 1:
            return 'success';
        case 0:
            return 'warn';
        case 2:
            return 'danger';
        default:
            return 'secondary';
    }
}

export const paymentMethodOptions = [
    { value: 0 as BillingPaymentMethodCode, label: 'Havale / EFT' },
    { value: 1 as BillingPaymentMethodCode, label: 'Kredi Kartı' },
    { value: 2 as BillingPaymentMethodCode, label: 'Nakit' },
    { value: 3 as BillingPaymentMethodCode, label: 'Demo / Hediye' }
];

export function paymentMethodLabel(method: BillingPaymentMethodCode): string {
    return paymentMethodOptions.find((o) => o.value === method)?.label ?? String(method);
}

const currencySymbols: Record<number, string> = { 0: '₺', 1: '$', 2: '€', 3: '£' };

export function formatMoney(amount: number, currency: number): string {
    const formatted = amount.toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    return `${formatted} ${currencySymbols[currency] ?? '₺'}`;
}

export function formatDateTime(value: string | null | undefined): string {
    return value
        ? new Date(value).toLocaleString('tr-TR', {
              day: '2-digit',
              month: '2-digit',
              year: 'numeric',
              hour: '2-digit',
              minute: '2-digit'
          })
        : '-';
}

const eventTypeLabels: Record<string, string> = {
    PlanChanged: 'Plan',
    LicenseUpdated: 'Lisans',
    BillingUpdated: 'Fatura Profili',
    QuotasUpdated: 'Kotalar',
    FeatureChanged: 'Modül',
    FeaturesReset: 'Modül Sıfırlama',
    Suspended: 'Askıya Alma',
    Reactivated: 'Etkinleştirme',
    BillingRecordAdded: 'Ödeme Kaydı',
    BillingRecordUpdated: 'Ödeme Güncelleme',
    BillingRecordDeleted: 'Ödeme Silme',
    StatusAutoTransitioned: 'Otomatik Geçiş'
};

export function licenseEventTypeLabel(type: string): string {
    return eventTypeLabels[type] ?? type;
}

export function licenseEventTypeSeverity(type: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
    switch (type) {
        case 'Reactivated':
        case 'BillingRecordAdded':
            return 'success';
        case 'Suspended':
        case 'BillingRecordDeleted':
            return 'danger';
        case 'StatusAutoTransitioned':
            return 'warn';
        case 'PlanChanged':
        case 'LicenseUpdated':
            return 'info';
        default:
            return 'secondary';
    }
}
