<script setup lang="ts">
import { onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import type { DataTablePageEvent } from 'primevue/datatable';
import { useToast } from 'primevue/usetoast';
import CreateTenantDialog from '@/components/admin/CreateTenantDialog.vue';
import ChangePlanDialog from '@/components/admin/ChangePlanDialog.vue';
import { formatDate, planLabel, userLimitLabel, tenantApi, tenantErrorMessage, type TenantSummary } from '@/lib/tenants';
import { useTenantActions } from '@/lib/useTenantActions';
import { useAuthStore } from '@/stores/auth';

const router = useRouter();
const toast = useToast();
const auth = useAuthStore();

const tenants = ref<TenantSummary[]>([]);
const total = ref(0);
const loading = ref(true);
const search = ref('');
const status = ref<'all' | 'active' | 'suspended'>('all');
const page = ref(1);
const pageSize = ref(20);
const plans = ref<string[]>([]);

const statusOptions = [
    { value: 'all', label: 'Tümü' },
    { value: 'active', label: 'Aktif' },
    { value: 'suspended', label: 'Askıda' }
];

const creating = ref(false);
const planTenant = ref<TenantSummary | null>(null);
const changingPlan = ref(false);

const { busy, toggleActive, enter } = useTenantActions(load);

onMounted(async () => {
    await Promise.all([load(), loadPlans()]);
});

async function loadPlans() {
    try {
        plans.value = await tenantApi.plans();
    } catch {
        plans.value = ['Basic', 'Standard', 'Enterprise'];
    }
}

async function load() {
    loading.value = true;
    try {
        const result = await tenantApi.list({
            search: search.value.trim() || undefined,
            isActive: status.value === 'all' ? undefined : status.value === 'active',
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

// Typing searches after a short pause; a new filter starts from the first page.
let searchTimer: ReturnType<typeof setTimeout> | undefined;
watch(search, () => {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(() => {
        page.value = 1;
        load();
    }, 300);
});

watch(status, () => {
    page.value = 1;
    load();
});

function onPage(event: DataTablePageEvent) {
    page.value = event.page + 1;
    pageSize.value = event.rows;
    load();
}

function openPlan(tenant: TenantSummary) {
    planTenant.value = tenant;
    changingPlan.value = true;
}

function openDetail(id: string) {
    router.push({ name: 'admin-tenant-detail', params: { id } });
}
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <div>
                <h2 class="text-2xl font-bold m-0">Kiracılar</h2>
                <p class="text-muted-color m-0 mt-1">Platformdaki tüm kiracılar. Bu ekranı yalnızca sistem yöneticileri görür.</p>
            </div>
            <Button label="Yeni Kiracı" icon="pi pi-plus" @click="creating = true" />
        </div>

        <div class="flex flex-wrap gap-3 mb-4">
            <IconField class="grow max-w-md">
                <InputIcon class="pi pi-search" />
                <InputText v-model="search" placeholder="Ad, alt alan adı ya da özel alan adı ara" class="w-full" aria-label="Kiracı ara" />
            </IconField>
            <SelectButton v-model="status" :options="statusOptions" optionLabel="label" optionValue="value" :allowEmpty="false" aria-label="Durum" />
        </div>

        <DataTable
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
                <div class="text-center text-muted-color py-6">{{ search || status !== 'all' ? 'Aramaya uyan kiracı yok.' : 'Henüz kiracı yok.' }}</div>
            </template>
            <Column header="Kiracı">
                <template #body="{ data }">
                    <div class="font-medium">{{ data.name }}</div>
                    <div class="text-sm text-muted-color">{{ data.subdomain }}<span v-if="data.customDomain"> · {{ data.customDomain }}</span></div>
                </template>
            </Column>
            <Column header="Plan">
                <template #body="{ data }">{{ planLabel(data.plan) }}</template>
            </Column>
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="data.isActive ? 'Aktif' : 'Askıda'" :severity="data.isActive ? 'success' : 'danger'" />
                </template>
            </Column>
            <Column header="Kullanıcı" class="text-right">
                <template #body="{ data }">{{ data.userCount }} / {{ userLimitLabel(data.userLimit) }}</template>
            </Column>
            <Column header="Firma" class="text-right">
                <template #body="{ data }">{{ data.companyCount }}</template>
            </Column>
            <Column header="Oluşturulma">
                <template #body="{ data }">{{ formatDate(data.createdAt) }}</template>
            </Column>
            <Column style="width: 9rem; min-width: 9rem">
                <template #body="{ data }">
                    <div class="flex justify-end gap-1 flex-nowrap" @click.stop>
                        <Button v-tooltip.top="'Kiracıya gir'" icon="pi pi-sign-in" text rounded aria-label="Kiracıya gir"
                            :loading="busy === data.id" :class="{ 'p-button-outlined': auth.currentTenantId === data.id }" @click="enter(data)" />
                        <Button v-tooltip.top="'Planı değiştir'" icon="pi pi-sliders-h" text rounded severity="secondary" aria-label="Planı değiştir"
                            @click="openPlan(data)" />
                        <Button v-if="data.isActive" v-tooltip.top="'Askıya al'" icon="pi pi-ban" text rounded severity="danger" aria-label="Askıya al"
                            :disabled="busy === data.id" @click="toggleActive(data)" />
                        <Button v-else v-tooltip.top="'Yeniden etkinleştir'" icon="pi pi-replay" text rounded severity="success" aria-label="Yeniden etkinleştir"
                            :disabled="busy === data.id" @click="toggleActive(data)" />
                    </div>
                </template>
            </Column>
        </DataTable>

        <CreateTenantDialog v-model:visible="creating" :plans="plans" @created="(id) => openDetail(id)" />
        <ChangePlanDialog v-model:visible="changingPlan" :plans="plans" :tenant="planTenant" @changed="load" />
    </div>
</template>
