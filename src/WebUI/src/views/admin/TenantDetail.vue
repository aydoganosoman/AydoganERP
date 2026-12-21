<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import ChangePlanDialog from '@/components/admin/ChangePlanDialog.vue';
import ChangeUserLimitDialog from '@/components/admin/ChangeUserLimitDialog.vue';
import EditQuotasDialog from '@/components/admin/EditQuotasDialog.vue';
import GrantAdminDialog from '@/components/admin/GrantAdminDialog.vue';
import EditTenantProfileDialog from '@/components/admin/EditTenantProfileDialog.vue';
import EditLicenseDialog from '@/components/admin/EditLicenseDialog.vue';
import EditBillingProfileDialog from '@/components/admin/EditBillingProfileDialog.vue';
import AddBillingRecordDialog from '@/components/admin/AddBillingRecordDialog.vue';
import SuspendTenantDialog from '@/components/admin/SuspendTenantDialog.vue';
import { getCities, getDistricts, type Place } from '@/lib/reference';
import {
    billingCurrencyLabel,
    billingCycleLabel,
    companyStatusLabel,
    customerTypeLabel,
    formatBytes,
    formatDate,
    formatDateTime,
    formatMoney,
    formatStorageMb,
    licenseEventTypeLabel,
    licenseEventTypeSeverity,
    licenseStatusLabel,
    licenseStatusSeverity,
    memberStatusLabel,
    paymentMethodLabel,
    paymentStatusLabel,
    paymentStatusSeverity,
    planLabel,
    quotaPercent,
    tenantApi,
    tenantErrorMessage,
    userLimitLabel,
    type PlanDefinition,
    type TenantBillingRecord,
    type TenantDetail,
    type TenantLicenseEvent
} from '@/lib/tenants';
import { useTenantActions } from '@/lib/useTenantActions';

const route = useRoute();
const router = useRouter();
const toast = useToast();

const tenant = ref<TenantDetail | null>(null);
const loading = ref(true);
const error = ref('');
const plans = ref<string[]>([]);
const planCatalog = ref<PlanDefinition[]>([]);
const changingPlan = ref(false);
const changingLimit = ref(false);
const editingQuotas = ref(false);
const editingProfile = ref(false);
const editingLicense = ref(false);
const editingBilling = ref(false);
const addingBillingRecord = ref(false);
const suspending = ref(false);
const copyingBilling = ref(false);
const togglingFeature = ref<string | null>(null);
const resettingFeatures = ref(false);
const grantingAdmin = ref(false);
const grantEmail = ref<string | undefined>();

const licenseEvents = ref<TenantLicenseEvent[]>([]);
const billingRecords = ref<TenantBillingRecord[]>([]);
const cities = ref<Place[]>([]);
const districts = ref<Place[]>([]);

function openGrant(email?: string) {
    grantEmail.value = email;
    grantingAdmin.value = true;
}

const { busy, toggleActive, enter } = useTenantActions(load);

const companyNames = computed(() => new Map((tenant.value?.companies ?? []).map((c) => [c.id, c.name])));
const defaultCompany = computed(() => tenant.value?.companies.find((c) => c.isDefault) ?? tenant.value?.companies[0] ?? null);
const totalSeatsUsed = computed(() => (tenant.value?.users.length ?? 0) + (tenant.value?.pendingInvitations.length ?? 0));

const cityName = computed(() => {
    const id = tenant.value?.billingProfile?.cityId;
    return id ? cities.value.find((c) => c.id === id)?.name ?? null : null;
});
const districtName = computed(() => {
    const id = tenant.value?.billingProfile?.districtId;
    return id ? districts.value.find((d) => d.id === id)?.name ?? null : null;
});

const activeCompaniesCount = computed(() => tenant.value?.companies.filter((c) => c.status === 0).length ?? 0);
const usedStorageMb = computed(() => (tenant.value?.quotas.usedStorageBytes ?? 0) / (1024 * 1024));
const hasOverriddenFeatures = computed(() => tenant.value?.features.some((f) => f.isOverridden) ?? false);

onMounted(async () => {
    await load();
    const [planList, catalog] = await Promise.all([
        tenantApi.plans().catch(() => ['Basic', 'Standard', 'Enterprise']),
        tenantApi.planCatalog().catch(() => [])
    ]);
    plans.value = planList;
    planCatalog.value = catalog;
    cities.value = await getCities().catch(() => []);
    if (tenant.value?.billingProfile?.cityId) {
        districts.value = await getDistricts(tenant.value.billingProfile.cityId).catch(() => []);
    }
});

watch(() => route.params.id, () => route.name === 'admin-tenant-detail' && load());

async function load() {
    loading.value = true;
    error.value = '';
    try {
        const id = String(route.params.id);
        const [detail, events, records] = await Promise.all([
            tenantApi.get(id),
            tenantApi.licenseEvents(id).catch(() => []),
            tenantApi.billingRecords(id).catch(() => [])
        ]);
        tenant.value = detail;
        licenseEvents.value = events;
        billingRecords.value = records;
        if (tenant.value.billingProfile?.cityId) {
            districts.value = await getDistricts(tenant.value.billingProfile.cityId).catch(() => []);
        } else {
            districts.value = [];
        }
    } catch (e) {
        tenant.value = null;
        error.value = tenantErrorMessage(e, 'Kiracı yüklenemedi.');
    } finally {
        loading.value = false;
    }
}

async function copyBillingFromDefaultCompany() {
    if (!tenant.value || !defaultCompany.value) return;
    copyingBilling.value = true;
    try {
        await tenantApi.copyBillingFromCompany(tenant.value.id, defaultCompany.value.id);
        toast.add({ severity: 'success', summary: `${defaultCompany.value.name} bilgileri fatura profiline kopyalandı.`, life: 3000 });
        await load();
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Kopyalanamadı', detail: tenantErrorMessage(e), life: 5000 });
    } finally {
        copyingBilling.value = false;
    }
}

async function toggleFeature(featureKey: string, enabled: boolean | null) {
    if (!tenant.value) return;
    togglingFeature.value = featureKey;
    try {
        const updated = await tenantApi.setFeature(tenant.value.id, featureKey, enabled);
        const idx = tenant.value.features.findIndex((f) => f.key === updated.key);
        if (idx >= 0) tenant.value.features[idx] = updated;
        toast.add({
            severity: 'success',
            summary: `${updated.name}: ${updated.isEnabled ? 'Açık' : 'Kapalı'}${updated.isOverridden ? ' (Özel)' : ' (Plan varsayılanı)'}.`,
            life: 2500
        });
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Modül güncellenemedi', detail: tenantErrorMessage(e), life: 5000 });
        await load();
    } finally {
        togglingFeature.value = null;
    }
}

async function resetAllFeatures() {
    if (!tenant.value) return;
    resettingFeatures.value = true;
    try {
        await tenantApi.resetFeatures(tenant.value.id);
        toast.add({ severity: 'success', summary: 'Tüm modüller plan varsayılanına döndürüldü.', life: 3000 });
        await load();
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Sıfırlanamadı', detail: tenantErrorMessage(e), life: 5000 });
    } finally {
        resettingFeatures.value = false;
    }
}

async function markBillingRecordPaid(record: TenantBillingRecord) {
    if (!tenant.value) return;
    try {
        await tenantApi.updateBillingRecord(tenant.value.id, record.id, {
            paymentStatus: 1,
            paidAt: new Date().toISOString(),
            invoiceNumber: record.invoiceNumber,
            ettn: record.ettn,
            notes: record.notes
        });
        toast.add({ severity: 'success', summary: 'Ödeme kaydı ödendi olarak işaretlendi.', life: 2500 });
        await load();
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Güncellenemedi', detail: tenantErrorMessage(e), life: 5000 });
    }
}

async function deleteBillingRecord(record: TenantBillingRecord) {
    if (!tenant.value) return;
    try {
        await tenantApi.deleteBillingRecord(tenant.value.id, record.id);
        toast.add({ severity: 'success', summary: 'Ödeme kaydı silindi.', life: 2500 });
        await load();
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Silinemedi', detail: tenantErrorMessage(e), life: 5000 });
    }
}

function roleText(role: { roleName: string; companyId: string | null }) {
    if (!role.companyId) return `${role.roleName} (tüm firmalar)`;
    return `${role.roleName} (${companyNames.value.get(role.companyId) ?? 'firma'})`;
}
</script>

<template>
    <div class="flex flex-col gap-4">
        <div>
            <Button label="Kiracılar" icon="pi pi-arrow-left" text size="small" class="-ml-2" @click="router.push({ name: 'admin-tenants' })" />
        </div>

        <div v-if="loading && !tenant" class="card flex justify-center py-12">
            <ProgressSpinner style="width: 3rem; height: 3rem" aria-label="Yükleniyor" />
        </div>

        <Message v-else-if="error" severity="error">{{ error }}</Message>

        <template v-else-if="tenant">
            <div class="card">
                <div class="flex flex-wrap justify-between items-start gap-4">
                    <div>
                        <div class="flex items-center gap-3 flex-wrap">
                            <h2 class="text-2xl font-bold m-0">{{ tenant.name }}</h2>
                            <Tag :value="licenseStatusLabel(tenant.effectiveLicenseStatus)" :severity="licenseStatusSeverity(tenant.effectiveLicenseStatus)" />
                            <Button icon="pi pi-pencil" text rounded size="small" severity="secondary" v-tooltip.top="'Kiracı bilgilerini düzenle'"
                                aria-label="Kiracı bilgilerini düzenle" @click="editingProfile = true" />
                        </div>
                        <p class="text-muted-color m-0 mt-1">{{ tenant.subdomain }}<span v-if="tenant.customDomain"> · {{ tenant.customDomain }}</span></p>
                    </div>
                    <div class="flex flex-wrap gap-2">
                        <Button label="Kiracıya gir" icon="pi pi-sign-in" :loading="busy === tenant.id" @click="enter(tenant)" />
                        <Button label="Lisansı yönet" icon="pi pi-calendar" severity="info" outlined @click="editingLicense = true" />
                        <Button label="Planı değiştir" icon="pi pi-sliders-h" severity="secondary" outlined @click="changingPlan = true" />
                        <Button v-if="tenant.isActive" label="Askıya al" icon="pi pi-ban" severity="danger" outlined :disabled="busy === tenant.id"
                            @click="suspending = true" />
                        <Button v-else label="Yeniden etkinleştir" icon="pi pi-replay" severity="success" outlined :disabled="busy === tenant.id"
                            @click="toggleActive(tenant)" />
                    </div>
                </div>

                <Message v-if="tenant.effectiveLicenseStatus === 'Suspended'" severity="error" class="mt-4">
                    Bu kiracı askıda. Kullanıcıları giriş yapamaz ve açık oturumları çalışmaz; siz girmeye devam edebilirsiniz.
                    <span v-if="tenant.suspensionReason" class="block mt-1 font-medium">Neden: {{ tenant.suspensionReason }}</span>
                </Message>
                <Message v-else-if="tenant.effectiveLicenseStatus === 'Expired'" severity="error" class="mt-4">
                    Bu kiracının lisans süresi dolmuş. Kullanıcıları giriş yapamaz; "Lisansı yönet" üzerinden süreyi uzatabilirsiniz.
                </Message>
                <Message v-else-if="tenant.effectiveLicenseStatus === 'GracePeriod'" severity="warn" class="mt-4">
                    Bu kiracı ek süre (Grace Period) içindedir. Kalan ek süre: {{ Math.max(tenant.remainingDays ?? 0, 0) }} gün.
                </Message>

                <dl class="grid grid-cols-2 md:grid-cols-3 lg:grid-cols-6 gap-4 mt-6 mb-0">
                    <div>
                        <dt class="text-sm text-muted-color">Plan</dt>
                        <dd class="m-0 font-medium">{{ planLabel(tenant.plan) }}</dd>
                    </div>
                    <div>
                        <dt class="text-sm text-muted-color">Lisans Başlangıç</dt>
                        <dd class="m-0 font-medium">{{ formatDate(tenant.licenseStartsAt ?? tenant.createdAt) }}</dd>
                    </div>
                    <div>
                        <dt class="text-sm text-muted-color">{{ tenant.effectiveLicenseStatus === 'Trial' ? 'Deneme Bitiş' : 'Lisans Bitiş' }}</dt>
                        <dd class="m-0 font-medium">
                            <template v-if="tenant.effectiveLicenseStatus === 'Trial'">
                                {{ tenant.trialEndsAt ? formatDate(tenant.trialEndsAt) : 'Belirtilmemiş' }}
                            </template>
                            <template v-else>
                                {{ tenant.licenseEndsAt ? formatDate(tenant.licenseEndsAt) : 'Süresiz' }}
                            </template>
                        </dd>
                    </div>
                    <div>
                        <dt class="text-sm text-muted-color">Kalan / Ek Süre</dt>
                        <dd class="m-0 font-medium">
                            <span v-if="tenant.remainingDays !== null">
                                {{ tenant.remainingDays > 0 ? `${tenant.remainingDays} gün` : 'Doldu' }}
                            </span>
                            <span v-else>Süresiz</span>
                            <span class="text-xs text-muted-color ml-1">(+{{ tenant.gracePeriodDays }}g ek)</span>
                        </dd>
                    </div>
                    <div>
                        <dt class="text-sm text-muted-color">Kullanıcı</dt>
                        <dd class="m-0 font-medium flex items-center gap-1">
                            <span>{{ totalSeatsUsed }} / {{ userLimitLabel(tenant.userLimit) }}</span>
                            <span v-if="tenant.pendingInvitations.length" class="text-xs text-muted-color">
                                ({{ tenant.pendingInvitations.length }} davet)
                            </span>
                            <Button icon="pi pi-pencil" text rounded size="small" severity="secondary" aria-label="Kullanıcı sınırını değiştir"
                                @click="changingLimit = true" />
                        </dd>
                    </div>
                    <div>
                        <dt class="text-sm text-muted-color">Firma</dt>
                        <dd class="m-0 font-medium">{{ tenant.companies.length }}</dd>
                    </div>
                </dl>
            </div>

            <div class="card">
                <div class="flex flex-wrap justify-between items-center gap-2 mb-4">
                    <h3 class="text-lg font-semibold m-0">Kotalar & Kullanım</h3>
                    <Button label="Kotaları düzenle" icon="pi pi-sliders-h" size="small" outlined @click="editingQuotas = true" />
                </div>
                <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                    <div class="rounded-lg border border-surface p-3 flex flex-col gap-2">
                        <div class="flex justify-between items-center text-sm">
                            <span class="text-muted-color">Kullanıcı</span>
                            <Tag v-if="tenant.quotas.userLimitOverride !== null" value="Özel" severity="info" />
                        </div>
                        <div class="text-lg font-semibold">
                            {{ totalSeatsUsed }} / {{ userLimitLabel(tenant.quotas.userLimit) }}
                        </div>
                        <ProgressBar v-if="tenant.quotas.userLimit !== null" :value="quotaPercent(totalSeatsUsed, tenant.quotas.userLimit)" :showValue="false" style="height: 0.45rem" />
                        <div v-else class="text-xs text-muted-color">Sınırsız kullanım</div>
                    </div>

                    <div class="rounded-lg border border-surface p-3 flex flex-col gap-2">
                        <div class="flex justify-between items-center text-sm">
                            <span class="text-muted-color">Aktif Firma</span>
                            <Tag v-if="tenant.quotas.companyLimitOverride !== null" value="Özel" severity="info" />
                        </div>
                        <div class="text-lg font-semibold">
                            {{ activeCompaniesCount }} / {{ userLimitLabel(tenant.quotas.companyLimit) }}
                        </div>
                        <ProgressBar v-if="tenant.quotas.companyLimit !== null" :value="quotaPercent(activeCompaniesCount, tenant.quotas.companyLimit)" :showValue="false" style="height: 0.45rem" />
                        <div v-else class="text-xs text-muted-color">Sınırsız kullanım</div>
                    </div>

                    <div class="rounded-lg border border-surface p-3 flex flex-col gap-2">
                        <div class="flex justify-between items-center text-sm">
                            <span class="text-muted-color">Depolama</span>
                            <Tag v-if="tenant.quotas.storageQuotaMbOverride !== null" value="Özel" severity="info" />
                        </div>
                        <div class="text-lg font-semibold">
                            {{ formatBytes(tenant.quotas.usedStorageBytes) }} / {{ formatStorageMb(tenant.quotas.storageQuotaMb) }}
                        </div>
                        <ProgressBar v-if="tenant.quotas.storageQuotaMb !== null" :value="quotaPercent(usedStorageMb, tenant.quotas.storageQuotaMb)" :showValue="false" style="height: 0.45rem" />
                        <div v-else class="text-xs text-muted-color">Sınırsız kullanım</div>
                    </div>

                    <div class="rounded-lg border border-surface p-3 flex flex-col gap-2">
                        <div class="flex justify-between items-center text-sm">
                            <span class="text-muted-color">Aylık e-Belge</span>
                            <Tag v-if="tenant.quotas.monthlyEInvoiceLimitOverride !== null" value="Özel" severity="info" />
                        </div>
                        <div class="text-lg font-semibold">
                            {{ tenant.quotas.currentMonthEInvoiceCount }} / {{ userLimitLabel(tenant.quotas.monthlyEInvoiceLimit) }}
                        </div>
                        <ProgressBar v-if="tenant.quotas.monthlyEInvoiceLimit !== null" :value="quotaPercent(tenant.quotas.currentMonthEInvoiceCount, tenant.quotas.monthlyEInvoiceLimit)" :showValue="false" style="height: 0.45rem" />
                        <div v-else class="text-xs text-muted-color">Sınırsız kullanım</div>
                    </div>
                </div>
            </div>

            <div class="card">
                <div class="flex flex-wrap justify-between items-center gap-2 mb-4">
                    <div>
                        <h3 class="text-lg font-semibold m-0">Modüller & Özellikler</h3>
                        <p class="text-muted-color text-sm m-0 mt-0.5">
                            {{ planLabel(tenant.plan) }} planının varsayılan modülleri. Kiracıya özel olarak açıp kapatabilirsiniz.
                        </p>
                    </div>
                    <Button v-if="hasOverriddenFeatures" label="Plan varsayılanına sıfırla" icon="pi pi-refresh" size="small" severity="secondary" outlined
                        :loading="resettingFeatures" @click="resetAllFeatures" />
                </div>
                <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
                    <div v-for="feat in tenant.features" :key="feat.key"
                        class="rounded-lg border border-surface p-3 flex items-center justify-between gap-3">
                        <div class="min-w-0">
                            <div class="flex items-center gap-2 flex-wrap">
                                <span class="font-medium">{{ feat.name }}</span>
                                <Tag v-if="feat.isOverridden" value="Özel" severity="info" />
                                <Tag v-else value="Plan" severity="secondary" />
                            </div>
                            <div class="text-xs text-muted-color mt-1">{{ feat.description }}</div>
                        </div>
                        <div class="flex items-center gap-2 shrink-0">
                            <Button v-if="feat.isOverridden" v-tooltip.top="'Plan varsayılanına dön'" icon="pi pi-undo" text rounded size="small"
                                severity="secondary" :disabled="togglingFeature === feat.key" @click="toggleFeature(feat.key, null)" />
                            <ToggleSwitch :modelValue="feat.isEnabled" :disabled="togglingFeature === feat.key"
                                @update:modelValue="(val) => toggleFeature(feat.key, val)" />
                        </div>
                    </div>
                </div>
            </div>

            <div class="card">
                <div class="flex flex-wrap justify-between items-center gap-2 mb-4">
                    <div class="flex items-center gap-2">
                        <h3 class="text-lg font-semibold m-0">Müşteri & Fatura Bilgileri</h3>
                        <Tag v-if="tenant.billingProfile?.isComplete" value="Faturaya Hazır" severity="success" />
                        <Tag v-else value="Eksik Bilgi" severity="warn" />
                    </div>
                    <div class="flex flex-wrap gap-2">
                        <Button v-if="defaultCompany" label="Varsayılan firmadan kopyala" icon="pi pi-copy" size="small" severity="secondary" outlined
                            :loading="copyingBilling" @click="copyBillingFromDefaultCompany" />
                        <Button :label="tenant.billingProfile ? 'Düzenle' : 'Fatura bilgisi ekle'" icon="pi pi-pencil" size="small" outlined
                            @click="editingBilling = true" />
                    </div>
                </div>

                <div v-if="!tenant.billingProfile" class="text-muted-color py-3">
                    Bu kiracı için henüz müşteri/fatura bilgileri girilmemiş. Abonelik faturası kesebilmek için ekleyin veya varsayılan firmadan kopyalayın.
                </div>
                <dl v-else class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 m-0">
                    <div>
                        <dt class="text-xs text-muted-color">Resmi Fatura Ünvanı</dt>
                        <dd class="m-0 font-medium">{{ tenant.billingProfile.legalTitle || '-' }}</dd>
                    </div>
                    <div>
                        <dt class="text-xs text-muted-color">Mükellef Tipi</dt>
                        <dd class="m-0 font-medium">{{ customerTypeLabel(tenant.billingProfile.customerType) }}</dd>
                    </div>
                    <div>
                        <dt class="text-xs text-muted-color">VKN / TCKN</dt>
                        <dd class="m-0 font-medium">{{ tenant.billingProfile.taxNumber || '-' }}</dd>
                    </div>
                    <div>
                        <dt class="text-xs text-muted-color">Vergi Dairesi</dt>
                        <dd class="m-0 font-medium">{{ tenant.billingProfile.taxOffice || '-' }}</dd>
                    </div>
                    <div>
                        <dt class="text-xs text-muted-color">e-Fatura Durumu</dt>
                        <dd class="m-0 font-medium">
                            <Tag :value="tenant.billingProfile.isEInvoiceTaxpayer ? 'e-Fatura Mükellefi' : 'e-Arşiv'"
                                :severity="tenant.billingProfile.isEInvoiceTaxpayer ? 'info' : 'secondary'" />
                            <div v-if="tenant.billingProfile.eInvoiceAlias" class="text-xs text-muted-color mt-1 break-all">
                                {{ tenant.billingProfile.eInvoiceAlias }}
                            </div>
                        </dd>
                    </div>
                    <div>
                        <dt class="text-xs text-muted-color">Fatura E-posta / Telefon</dt>
                        <dd class="m-0 font-medium">
                            <div>{{ tenant.billingProfile.billingEmail || '-' }}</div>
                            <div v-if="tenant.billingProfile.phone" class="text-xs text-muted-color">{{ tenant.billingProfile.phone }}</div>
                        </dd>
                    </div>
                    <div>
                        <dt class="text-xs text-muted-color">Yetkili / Sözleşme No</dt>
                        <dd class="m-0 font-medium">
                            <div>{{ tenant.billingProfile.contactName || '-' }}</div>
                            <div v-if="tenant.billingProfile.contractNo" class="text-xs text-muted-color">Sözleşme: {{ tenant.billingProfile.contractNo }}</div>
                        </dd>
                    </div>
                    <div>
                        <dt class="text-xs text-muted-color">Faturalama Koşulu</dt>
                        <dd class="m-0 font-medium">
                            {{ billingCycleLabel(tenant.billingProfile.billingCycle) }} · {{ billingCurrencyLabel(tenant.billingProfile.billingCurrency) }}
                        </dd>
                    </div>
                    <div class="sm:col-span-2 lg:col-span-2">
                        <dt class="text-xs text-muted-color">Fatura Adresi</dt>
                        <dd class="m-0 font-medium">
                            {{ tenant.billingProfile.addressLine || '-' }}
                            <span v-if="districtName || cityName" class="text-muted-color">
                                — {{ [districtName, cityName, tenant.billingProfile.postalCode, tenant.billingProfile.country].filter(Boolean).join(' / ') }}
                            </span>
                        </dd>
                    </div>
                    <div v-if="tenant.billingProfile.mersisNo || tenant.billingProfile.tradeRegisterNo">
                        <dt class="text-xs text-muted-color">MERSİS / Ticaret Sicil</dt>
                        <dd class="m-0 font-medium">
                            {{ [tenant.billingProfile.mersisNo, tenant.billingProfile.tradeRegisterNo].filter(Boolean).join(' · ') }}
                        </dd>
                    </div>
                    <div v-if="tenant.billingProfile.adminNotes" class="sm:col-span-2 lg:col-span-4">
                        <dt class="text-xs text-muted-color">Yönetici İç Notları</dt>
                        <dd class="m-0 text-sm whitespace-pre-line">{{ tenant.billingProfile.adminNotes }}</dd>
                    </div>
                </dl>
            </div>

            <div class="card">
                <div class="flex justify-between items-center mb-3">
                    <h3 class="text-lg font-semibold m-0">Kullanıcılar</h3>
                    <Button label="Yönetici ekle" icon="pi pi-user-plus" size="small" outlined @click="openGrant()" />
                </div>
                <DataTable :value="tenant.users" dataKey="userId" size="small">
                    <template #empty><div class="text-muted-color py-3">Bu kiracının henüz kullanıcısı yok.</div></template>
                    <Column field="email" header="E-posta" />
                    <Column header="Durum">
                        <template #body="{ data }">
                            <Tag :value="memberStatusLabel(data.status)" :severity="data.status === 'Active' ? 'success' : 'secondary'" />
                        </template>
                    </Column>
                    <Column header="Roller">
                        <template #body="{ data }">
                            <div class="flex flex-wrap gap-1">
                                <Chip v-for="role in data.roles" :key="role.roleName + (role.companyId ?? '')" :label="roleText(role)" class="text-sm" />
                                <span v-if="data.roles.length === 0" class="text-muted-color">Rol yok</span>
                            </div>
                        </template>
                    </Column>
                </DataTable>
            </div>

            <div v-if="tenant.pendingInvitations.length" class="card">
                <h3 class="text-lg font-semibold mt-0 mb-1">Bekleyen davetler</h3>
                <p class="text-muted-color mt-0 mb-3 text-sm">Kabul edilmemiş davetler. Bağlantı kaybolduysa yenisini oluşturun; eskisi geçersiz olur.</p>
                <DataTable :value="tenant.pendingInvitations" dataKey="id" size="small">
                    <Column field="email" header="E-posta" />
                    <Column header="Rol">
                        <template #body="{ data }">{{ data.roleNames.join(', ') || '-' }}</template>
                    </Column>
                    <Column header="Son geçerlilik">
                        <template #body="{ data }">{{ formatDate(data.expiresAt) }}</template>
                    </Column>
                    <Column style="width: 12rem" bodyClass="text-right">
                        <template #body="{ data }">
                            <Button v-if="data.roleNames.includes('TenantAdmin')" label="Yeni bağlantı" icon="pi pi-link" size="small" text
                                @click="openGrant(data.email)" />
                        </template>
                    </Column>
                </DataTable>
            </div>

            <div class="card">
                <h3 class="text-lg font-semibold mt-0 mb-3">Firmalar</h3>
                <DataTable :value="tenant.companies" dataKey="id" size="small">
                    <template #empty><div class="text-center text-muted-color py-6">Bu kiracının henüz firması yok.</div></template>
                    <Column header="Firma">
                        <template #body="{ data }">
                            {{ data.name }}
                            <Tag v-if="data.isDefault" value="Varsayılan" severity="info" class="ml-2" />
                        </template>
                    </Column>
                    <Column header="Vergi No">
                        <template #body="{ data }">{{ data.taxNumber || '-' }}</template>
                    </Column>
                    <Column header="Durum">
                        <template #body="{ data }">
                            <Tag :value="companyStatusLabel(data.status)" :severity="data.status === 0 ? 'success' : 'secondary'" />
                        </template>
                    </Column>
                </DataTable>
            </div>

            <div class="card">
                <div class="flex flex-wrap justify-between items-center gap-2 mb-3">
                    <div>
                        <h3 class="text-lg font-semibold m-0">Abonelik Ödeme & Fatura Kayıtları</h3>
                        <p class="text-muted-color text-sm m-0 mt-0.5">Lisans yenileme, tahsilat ve kesilen fatura takibi.</p>
                    </div>
                    <Button label="Ödeme / Yenileme Kaydı" icon="pi pi-plus" size="small" outlined @click="addingBillingRecord = true" />
                </div>
                <DataTable :value="billingRecords" dataKey="id" size="small">
                    <template #empty><div class="text-muted-color py-3">Henüz ödeme/fatura kaydı yok.</div></template>
                    <Column header="Dönem">
                        <template #body="{ data }">{{ formatDate(data.periodStart) }} – {{ formatDate(data.periodEnd) }}</template>
                    </Column>
                    <Column header="Tutar" class="text-right">
                        <template #body="{ data }">
                            <div class="font-medium">{{ formatMoney(data.totalAmount, data.currency) }}</div>
                            <div class="text-xs text-muted-color">KDV Hariç: {{ formatMoney(data.amount, data.currency) }} (%{{ data.vatRate }})</div>
                        </template>
                    </Column>
                    <Column header="Durum">
                        <template #body="{ data }">
                            <Tag :value="paymentStatusLabel(data.paymentStatus)" :severity="paymentStatusSeverity(data.paymentStatus)" />
                            <div v-if="data.paidAt" class="text-xs text-muted-color mt-0.5">{{ formatDate(data.paidAt) }}</div>
                        </template>
                    </Column>
                    <Column header="Yöntem">
                        <template #body="{ data }">{{ paymentMethodLabel(data.paymentMethod) }}</template>
                    </Column>
                    <Column header="Fatura / Not">
                        <template #body="{ data }">
                            <div v-if="data.invoiceNumber" class="font-medium">{{ data.invoiceNumber }}</div>
                            <div v-if="data.notes" class="text-xs text-muted-color">{{ data.notes }}</div>
                            <span v-if="!data.invoiceNumber && !data.notes" class="text-muted-color">-</span>
                        </template>
                    </Column>
                    <Column style="width: 7rem">
                        <template #body="{ data }">
                            <div class="flex justify-end gap-1">
                                <Button v-if="data.paymentStatus !== 1 && data.paymentStatus !== 3" v-tooltip.top="'Ödendi işaretle'"
                                    icon="pi pi-check" text rounded size="small" severity="success" @click="markBillingRecordPaid(data)" />
                                <Button v-tooltip.top="'Sil'" icon="pi pi-trash" text rounded size="small" severity="danger"
                                    @click="deleteBillingRecord(data)" />
                            </div>
                        </template>
                    </Column>
                </DataTable>
            </div>

            <div class="card">
                <h3 class="text-lg font-semibold mt-0 mb-3">Lisans & Değişiklik Geçmişi</h3>
                <DataTable :value="licenseEvents" dataKey="id" size="small" :paginator="licenseEvents.length > 10" :rows="10">
                    <template #empty><div class="text-muted-color py-3">Henüz lisans değişiklik kaydı yok.</div></template>
                    <Column header="Tarih" style="width: 11rem">
                        <template #body="{ data }">{{ formatDateTime(data.createdAt) }}</template>
                    </Column>
                    <Column header="Tür" style="width: 10rem">
                        <template #body="{ data }">
                            <Tag :value="licenseEventTypeLabel(data.eventType)" :severity="licenseEventTypeSeverity(data.eventType)" />
                        </template>
                    </Column>
                    <Column header="Açıklama">
                        <template #body="{ data }">
                            <div>{{ data.summary }}</div>
                            <div v-if="data.oldValue || data.newValue" class="text-xs text-muted-color mt-0.5">
                                <span v-if="data.oldValue">{{ data.oldValue }} → </span>
                                <span v-if="data.newValue" class="font-medium text-color">{{ data.newValue }}</span>
                            </div>
                            <div v-if="data.note" class="text-xs text-muted-color mt-0.5">Not: {{ data.note }}</div>
                        </template>
                    </Column>
                </DataTable>
            </div>

            <EditTenantProfileDialog v-model:visible="editingProfile" :tenant="tenant" @saved="load" />
            <EditLicenseDialog v-model:visible="editingLicense" :tenant="tenant" @saved="load" />
            <EditBillingProfileDialog v-model:visible="editingBilling" :tenant="tenant" @saved="load" />
            <AddBillingRecordDialog v-model:visible="addingBillingRecord" :tenant="tenant" @saved="load" />
            <SuspendTenantDialog v-model:visible="suspending" :tenant="tenant" @suspended="load" />
            <ChangePlanDialog
                v-model:visible="changingPlan"
                :plans="plans"
                :planCatalog="planCatalog"
                :tenant="tenant"
                :currentUsage="{ users: totalSeatsUsed, companies: activeCompaniesCount }"
                @changed="load"
            />
            <EditQuotasDialog v-model:visible="editingQuotas" :tenant="tenant" :planCatalog="planCatalog" @saved="load" />
            <ChangeUserLimitDialog v-model:visible="changingLimit" :tenant="tenant" @changed="load" />
            <GrantAdminDialog v-model:visible="grantingAdmin" :tenant="tenant" :email="grantEmail" @granted="load" />
        </template>
    </div>
</template>
