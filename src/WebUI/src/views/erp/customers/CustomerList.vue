<script setup lang="ts">
import { onMounted, ref, watch } from 'vue';
import { useRouter } from 'vue-router';
import type { DataTablePageEvent } from 'primevue/datatable';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { customerStatuses, customerTypes, labelOf, partyTypes, statusOf, type CustomerSummary } from '@/lib/customers';
import { useAuthStore } from '@/stores/auth';

const router = useRouter();
const toast = useToast();
const auth = useAuthStore();

const ALL = 'all';
const statusFilters = [{ value: ALL, label: 'Tümü' }, ...customerStatuses.map((s) => ({ value: String(s.value), label: s.label }))];

const customers = ref<CustomerSummary[]>([]);
const total = ref(0);
const page = ref(1);
const pageSize = ref(20);
const loading = ref(true);
const search = ref('');
const type = ref<number | null>(null);
const status = ref<string>('0');

onMounted(load);

async function load() {
    loading.value = true;
    try {
        const params = {
            page: page.value,
            pageSize: pageSize.value,
            q: search.value.trim() || undefined,
            type: type.value ?? undefined,
            status: status.value === ALL ? undefined : status.value
        };
        const { data } = await api.get('/customers', { params });
        customers.value = data.items;
        total.value = data.totalCount;
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Müşteriler yüklenemedi', detail: apiErrorMessage(error), life: 6000 });
    } finally {
        loading.value = false;
    }
}

function reload() {
    page.value = 1;
    load();
}

let searchTimer: ReturnType<typeof setTimeout> | undefined;
watch(search, () => {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(reload, 300);
});
watch([type, status], reload);

function onPage(event: DataTablePageEvent) {
    page.value = event.page + 1;
    pageSize.value = event.rows;
    load();
}
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold m-0">Müşteriler</h2>
            <Button v-if="auth.hasPermission('customer.create')" label="Yeni Müşteri" icon="pi pi-plus" @click="router.push({ name: 'customer-new' })" />
        </div>
        <div class="flex flex-wrap gap-3 mb-4">
            <IconField class="grow sm:grow-0 sm:w-80">
                <InputIcon class="pi pi-search" />
                <InputText v-model="search" placeholder="Unvan, kod ya da VKN ara" aria-label="Ara" maxlength="100" fluid />
            </IconField>
            <Select v-model="type" :options="customerTypes" optionLabel="label" optionValue="value" showClear placeholder="Tüm türler" aria-label="Tür" class="w-56" />
            <Select v-model="status" :options="statusFilters" optionLabel="label" optionValue="value" aria-label="Durum" class="w-40" />
        </div>
        <DataTable
            :value="customers"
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
            currentPageReportTemplate="{totalRecords} kayıttan {first}-{last}"
            paginatorTemplate="FirstPageLink PrevPageLink PageLinks NextPageLink LastPageLink RowsPerPageDropdown CurrentPageReport"
            @page="onPage"
            @row-click="(e) => router.push({ name: 'customer-detail', params: { id: e.data.id } })"
        >
            <template #empty>
                <div class="text-center text-muted-color py-6">{{ search || type !== null || status !== ALL ? 'Bu ölçütlere uyan müşteri yok.' : 'Henüz müşteri yok.' }}</div>
            </template>
            <Column field="code" header="Kod" style="width: 9rem" />
            <Column header="Ad / Unvan">
                <template #body="{ data }">
                    <div class="font-medium">{{ data.customerName }}</div>
                    <div class="text-sm text-muted-color">{{ labelOf(partyTypes, data.partyType) }}</div>
                </template>
            </Column>
            <Column header="Tür">
                <template #body="{ data }">{{ labelOf(customerTypes, data.type) }}</template>
            </Column>
            <Column header="VKN / TCKN">
                <template #body="{ data }">{{ data.taxInfo?.taxNumber || '-' }}</template>
            </Column>
            <Column header="Telefon">
                <template #body="{ data }">{{ data.contact?.phone || '-' }}</template>
            </Column>
            <Column header="E-posta">
                <template #body="{ data }">{{ data.contact?.email || '-' }}</template>
            </Column>
            <Column header="Şehir">
                <template #body="{ data }">{{ data.cityName || '-' }}</template>
            </Column>
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="statusOf(data.status).label" :severity="statusOf(data.status).severity" />
                </template>
            </Column>
        </DataTable>
    </div>
</template>
