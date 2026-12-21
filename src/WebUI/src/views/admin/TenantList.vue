<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import type { DataTablePageEvent } from 'primevue/datatable';
import { useToast } from 'primevue/usetoast';
import CreateTenantDialog from '@/components/admin/CreateTenantDialog.vue';
import ChangePlanDialog from '@/components/admin/ChangePlanDialog.vue';
import SuspendTenantDialog from '@/components/admin/SuspendTenantDialog.vue';
import {
    formatDate,
    licenseStatusLabel,
    licenseStatusOptions,
    licenseStatusSeverity,
    planLabel,
    planOptions,
    tenantApi,
    tenantErrorMessage,
    userLimitLabel,
    type PlanDefinition,
    type TenantKpiSummary,
    type TenantSummary
} from '@/lib/tenants';
import { useTenantActions } from '@/lib/useTenantActions';
import { useAuthStore } from '@/stores/auth';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const tenantColumns: AppTableColumn[] = [
    { key: 'name', defaultLabel: 'Kiracı / Müşteri', locked: true, filterValue: (r) => `${r.name ?? ''} ${r.subdomain ?? ''} ${r.billingLegalTitle ?? ''} ${r.billingTaxNumber ?? ''}` },
    { key: 'plan', defaultLabel: 'Plan', format: (r) => String(planLabel(r.plan)) },
    { key: 'licenseStatus', defaultLabel: 'Lisans Durumu', filterValue: (r) => String(licenseStatusLabel(r.licenseStatus)) },
    { key: 'expiry', defaultLabel: 'Bitiş / Kalan', filterValue: (r) => expiryDisplay(r).text },
    { key: 'billing', defaultLabel: 'Fatura', width: '5rem', align: 'center', filterValue: (r) => (r.billingProfileComplete ? 'Tam' : 'Eksik') },
    { key: 'users', defaultLabel: 'Kullanıcı', align: 'right', filterable: false },
    { key: 'companies', defaultLabel: 'Firma', align: 'right', filterable: false }
];

const router = useRouter();
const toast = useToast();
const auth = useAuthStore();

const tenants = ref<TenantSummary[]>([]);
const summary = ref<TenantKpiSummary | null>(null);
const total = ref(0);
const loading = ref(true);
const search = ref('');
const planFilter = ref<string>('all');
const licenseFilter = ref<string>('all');
const expiringSoon = ref(false);
const missingBilling = ref(false);
const sortKey = ref('createdAt_desc');
const page = ref(1);
const pageSize = ref(20);
const plans = ref<string[]>([]);
const planCatalog = ref<PlanDefinition[]>([]);

const sortOptions = [
    { value: 'createdAt_desc', label: 'En yeni' },
    { value: 'createdAt_asc', label: 'En eski' },
    { value: 'licenseEndsAt_asc', label: 'Bitişi en yakın' },
    { value: 'name_asc', label: 'Ada göre (A-Z)' },
    { value: 'userCount_desc', label: 'En çok kullanıcı' }
];

const licenseFilterOptions = [
    { value: 'all', label: 'Tüm durumlar' },
    ...licenseStatusOptions.map((o) => ({ value: o.key, label: o.label }))
];

const creating = ref(false);
const planTenant = ref<TenantSummary | null>(null);
const changingPlan = ref(false);
const suspendTenant = ref<TenantSummary | null>(null);
const suspending = ref(false);

const { busy, toggleActive, enter } = useTenantActions(reloadAll);

const hasActiveFilters = computed(
    () => !!search.value.trim() || planFilter.value !== 'all' || licenseFilter.value !== 'all' || expiringSoon.value || missingBilling.value
);

onMounted(async () => {
    await Promise.all([reloadAll(), loadPlans()]);
});

async function loadPlans() {
    try {
        const [planList, catalog] = await Promise.all([tenantApi.plans(), tenantApi.planCatalog()]);
        plans.value = planList;
        planCatalog.value = catalog;
    } catch {
        plans.value = ['Basic', 'Standard', 'Enterprise'];
    }
}

async function reloadAll() {
    await Promise.all([load(), loadSummary()]);
}

async function loadSummary() {
    try {
        summary.value = await tenantApi.summary();
    } catch {
        // Non-blocking KPI bar
    }
}

async function load() {
    loading.value = true;
    try {
        const [sortBy, sortDir] = sortKey.value.split('_');
        const result = await tenantApi.list({
            search: search.value.trim() || undefined,
            plan: planFilter.value === 'all' ? undefined : planFilter.value,
            licenseStatus: licenseFilter.value === 'all' ? undefined : licenseFilter.value,
            expiringWithinDays: expiringSoon.value ? 30 : undefined,
            missingBillingInfo: missingBilling.value ? true : undefined,
            sortBy,
            sortDesc: sortDir !== 'asc',
            page: page.value,
            pageSize: pageSize.value
        });
        tenants.value = result.items;
        total.value = result.totalCount;
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Kiracılar yüklenemedi', detail: tenantErrorMessage(error), life: 6000 });
    } finally {
        loading.value = false;
    }
}

let searchTimer: ReturnType<typeof setTimeout> | undefined;
watch(search, () => {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(() => {
        page.value = 1;
        load();
    }, 300);
});

watch([planFilter, licenseFilter, expiringSoon, missingBilling, sortKey], () => {
    page.value = 1;
    load();
});

function clearFilters() {
    search.value = '';
    planFilter.value = 'all';
    licenseFilter.value = 'all';
    expiringSoon.value = false;
    missingBilling.value = false;
    sortKey.value = 'createdAt_desc';
    page.value = 1;
    load();
}

function applyKpiFilter(kind: 'all' | 'Active' | 'Trial' | 'expiring' | 'Expired' | 'Suspended' | 'missingBilling') {
    licenseFilter.value = 'all';
    expiringSoon.value = false;
    missingBilling.value = false;
    if (kind === 'Active' || kind === 'Trial' || kind === 'Expired' || kind === 'Suspended') {
        licenseFilter.value = kind;
    } else if (kind === 'expiring') {
        expiringSoon.value = true;
        sortKey.value = 'licenseEndsAt_asc';
    } else if (kind === 'missingBilling') {
        missingBilling.value = true;
    }
}

function onPage(event: DataTablePageEvent) {
    page.value = event.page + 1;
    pageSize.value = event.rows;
    load();
}

function openPlan(tenant: TenantSummary) {
    planTenant.value = tenant;
    changingPlan.value = true;
}

function openSuspend(tenant: TenantSummary) {
    suspendTenant.value = tenant;
    suspending.value = true;
}

function openDetail(id: string) {
    router.push({ name: 'admin-tenant-detail', params: { id } });
}

function expiryDisplay(t: TenantSummary): { text: string; severity: 'success' | 'info' | 'warn' | 'danger' | 'secondary' } {
    const endDate = t.licenseStatus === 'Trial' ? t.trialEndsAt : t.licenseEndsAt;
    if (!endDate) return { text: 'Süresiz', severity: 'secondary' };
    const dateStr = formatDate(endDate);
    if (t.remainingDays === null) return { text: dateStr, severity: 'secondary' };
    if (t.remainingDays <= 0) return { text: `${dateStr} (Doldu)`, severity: 'danger' };
    if (t.remainingDays <= 7) return { text: `${dateStr} (${t.remainingDays}g)`, severity: 'danger' };
    if (t.remainingDays <= 30) return { text: `${dateStr} (${t.remainingDays}g)`, severity: 'warn' };
    return { text: `${dateStr} (${t.remainingDays}g)`, severity: 'info' };
}
</script>

<template>
    <div class="flex flex-col gap-4">
        <div v-if="summary" class="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-7 gap-3">
            <button type="button" class="bg-surface-0 dark:bg-surface-900 border border-surface rounded-xl p-3 text-left cursor-pointer hover:border-primary transition-colors" @click="applyKpiFilter('all')">
                <div class="text-xs text-muted-color">Toplam Kiracı</div>
                <div class="text-2xl font-bold mt-1">{{ summary.totalCount }}</div>
            </button>
            <button type="button" class="bg-surface-0 dark:bg-surface-900 border border-surface rounded-xl p-3 text-left cursor-pointer hover:border-primary transition-colors" @click="applyKpiFilter('Active')">
                <div class="text-xs text-muted-color">Aktif</div>
                <div class="text-2xl font-bold text-green-600 mt-1">{{ summary.activeCount }}</div>
            </button>
            <button type="button" class="bg-surface-0 dark:bg-surface-900 border border-surface rounded-xl p-3 text-left cursor-pointer hover:border-primary transition-colors" @click="applyKpiFilter('Trial')">
                <div class="text-xs text-muted-color">Deneme</div>
                <div class="text-2xl font-bold text-blue-600 mt-1">{{ summary.trialCount }}</div>
            </button>
            <button type="button" class="bg-surface-0 dark:bg-surface-900 border border-surface rounded-xl p-3 text-left cursor-pointer hover:border-primary transition-colors" @click="applyKpiFilter('expiring')">
                <div class="text-xs text-muted-color">Yaklaşan (≤30g)</div>
                <div class="text-2xl font-bold text-amber-600 mt-1">{{ summary.expiringSoonCount }}</div>
            </button>
            <button type="button" class="bg-surface-0 dark:bg-surface-900 border border-surface rounded-xl p-3 text-left cursor-pointer hover:border-primary transition-colors" @click="applyKpiFilter('Expired')">
                <div class="text-xs text-muted-color">Süresi Dolmuş</div>
                <div class="text-2xl font-bold text-red-600 mt-1">{{ summary.expiredCount }}</div>
            </button>
            <button type="button" class="bg-surface-0 dark:bg-surface-900 border border-surface rounded-xl p-3 text-left cursor-pointer hover:border-primary transition-colors" @click="applyKpiFilter('Suspended')">
                <div class="text-xs text-muted-color">Askıda</div>
                <div class="text-2xl font-bold text-red-500 mt-1">{{ summary.suspendedCount }}</div>
            </button>
            <button type="button" class="bg-surface-0 dark:bg-surface-900 border border-surface rounded-xl p-3 text-left cursor-pointer hover:border-primary transition-colors" @click="applyKpiFilter('missingBilling')">
                <div class="text-xs text-muted-color">Fatura Eksik</div>
                <div class="text-2xl font-bold text-orange-500 mt-1">{{ summary.missingBillingInfoCount }}</div>
            </button>
        </div>

        <div class="card">
            <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
                <div>
                    <h2 class="text-2xl font-bold m-0">Kiracılar & Lisans Yönetimi</h2>
                    <p class="text-muted-color m-0 mt-1">Platformdaki tüm müşteriler, lisans süreleri ve fatura profilleri.</p>
                </div>
                <Button label="Yeni Kiracı" icon="pi pi-plus" @click="creating = true" />
            </div>

            <div class="flex flex-wrap items-center gap-3 mb-4">
                <IconField class="grow min-w-60 max-w-md">
                    <InputIcon class="pi pi-search" />
                    <InputText v-model="search" placeholder="Ad, resmi ünvan, VKN/TCKN veya alan adı ara" class="w-full" aria-label="Kiracı ara" />
                </IconField>
                <Select v-model="planFilter" :options="[{ value: 'all', label: 'Tüm planlar' }, ...planOptions(plans)]" optionLabel="label"
                    optionValue="value" class="w-40" aria-label="Plan" />
                <Select v-model="licenseFilter" :options="licenseFilterOptions" optionLabel="label" optionValue="value" class="w-44" aria-label="Lisans durumu" />
                <Select v-model="sortKey" :options="sortOptions" optionLabel="label" optionValue="value" class="w-44" aria-label="Sıralama" />
                <ToggleButton v-model="expiringSoon" onLabel="≤30 Gün" offLabel="≤30 Gün" onIcon="pi pi-clock" offIcon="pi pi-clock" size="small" />
                <ToggleButton v-model="missingBilling" onLabel="Fatura Eksik" offLabel="Fatura Eksik" onIcon="pi pi-file-excel" offIcon="pi pi-file" size="small" />
                <Button v-if="hasActiveFilters" label="Temizle" icon="pi pi-filter-slash" text size="small" @click="clearFilters" />
            </div>

            <AppDataTable
                table-key="admin.tenants"
                :columns="tenantColumns"
                :value="tenants"
                :loading="loading"
                lazy
                paginator
                :rows="pageSize"
                :rowsPerPageOptions="[10, 20, 50]"
                :totalRecords="total"
                :first="(page - 1) * pageSize"
                dataKey="id"
                rowHover
                class="cursor-pointer"
                currentPageReportTemplate="{totalRecords} kiracıdan {first}-{last}"
                paginatorTemplate="FirstPageLink PrevPageLink PageLinks NextPageLink LastPageLink RowsPerPageDropdown CurrentPageReport"
                @page="onPage"
                @row-click="(e) => openDetail(e.data.id)"
            >
                <template #empty>
                    <div class="text-center text-muted-color py-6">{{ hasActiveFilters ? 'Filtrelere uyan kiracı yok.' : 'Henüz kiracı yok.' }}</div>
                </template>
                <template #cell-name="{ data }">
                    <div class="font-medium">{{ data.name }}</div>
                    <div class="text-xs text-muted-color">
                        {{ data.subdomain }}<span v-if="data.customDomain"> · {{ data.customDomain }}</span>
                    </div>
                    <div v-if="data.billingLegalTitle || data.billingTaxNumber" class="text-xs text-muted-color mt-0.5">
                        <span v-if="data.billingLegalTitle">{{ data.billingLegalTitle }}</span>
                        <span v-if="data.billingTaxNumber"> · VKN/TCKN: {{ data.billingTaxNumber }}</span>
                    </div>
                </template>
                <template #cell-licenseStatus="{ data }">
                    <Tag :value="licenseStatusLabel(data.licenseStatus)" :severity="licenseStatusSeverity(data.licenseStatus)" />
                </template>
                <template #cell-expiry="{ data }">
                    <Tag :value="expiryDisplay(data).text" :severity="expiryDisplay(data).severity" />
                </template>
                <template #cell-billing="{ data }">
                    <i v-if="data.billingProfileComplete" v-tooltip.top="'Fatura bilgileri tam'" class="pi pi-check-circle text-green-600 text-lg" />
                    <i v-else v-tooltip.top="'Fatura bilgileri eksik'" class="pi pi-exclamation-circle text-orange-500 text-lg" />
                </template>
                <template #cell-users="{ data }">
                    <span :class="{ 'text-red-600 font-semibold': data.userLimit !== null && data.userCount >= data.userLimit }">
                        {{ data.userCount }} / {{ userLimitLabel(data.userLimit) }}
                    </span>
                </template>
                <template #cell-companies="{ data }">
                    <span :class="{ 'text-red-600 font-semibold': data.companyLimit !== null && data.companyCount >= data.companyLimit }">
                        {{ data.companyCount }} / {{ userLimitLabel(data.companyLimit) }}
                    </span>
                </template>
                <template #trailing-columns>
                    <Column style="width: 9rem; min-width: 9rem" :reorderableColumn="false">
                        <template #body="{ data }">
                            <div class="flex justify-end gap-1 flex-nowrap" @click.stop>
                                <Button v-tooltip.top="'Kiracıya gir'" icon="pi pi-sign-in" text rounded aria-label="Kiracıya gir"
                                    :loading="busy === data.id" :class="{ 'p-button-outlined': auth.currentTenantId === data.id }" @click="enter(data)" />
                                <Button v-tooltip.top="'Planı değiştir'" icon="pi pi-sliders-h" text rounded severity="secondary" aria-label="Planı değiştir"
                                    @click="openPlan(data)" />
                                <Button v-if="data.isActive" v-tooltip.top="'Askıya al'" icon="pi pi-ban" text rounded severity="danger" aria-label="Askıya al"
                                    :disabled="busy === data.id" @click="openSuspend(data)" />
                                <Button v-else v-tooltip.top="'Yeniden etkinleştir'" icon="pi pi-replay" text rounded severity="success" aria-label="Yeniden etkinleştir"
                                    :disabled="busy === data.id" @click="toggleActive(data)" />
                            </div>
                        </template>
                    </Column>
                </template>
            </AppDataTable>

            <CreateTenantDialog v-model:visible="creating" :plans="plans" @created="(id) => openDetail(id)" />
            <ChangePlanDialog
                v-model:visible="changingPlan"
                :plans="plans"
                :planCatalog="planCatalog"
                :tenant="planTenant"
                :currentUsage="planTenant ? { users: planTenant.userCount, companies: planTenant.companyCount } : undefined"
                @changed="reloadAll"
            />
            <SuspendTenantDialog v-model:visible="suspending" :tenant="suspendTenant" @suspended="reloadAll" />
        </div>
    </div>
</template>
