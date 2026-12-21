<script setup lang="ts">
import { onMounted } from 'vue';
import { useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import ListToolbar from '@/components/list/ListToolbar.vue';
import ColumnSettingsButton from '@/components/list/ColumnSettingsButton.vue';
import { currentPageReportTemplate, paginatorTemplate, rowsPerPageOptions, useServerList } from '@/composables/useServerList';
import { useTableColumns, type TableColumnDef } from '@/composables/useTableColumns';
import { apiErrorMessage } from '@/lib/errors';
import { customerStatuses, customerTypes, labelOf, partyTypes, statusOf, type CustomerSummary } from '@/lib/customers';
import { useAuthStore } from '@/stores/auth';

const router = useRouter();
const toast = useToast();
const auth = useAuthStore();

const ALL = 'all';
const statusFilters = [{ value: ALL, label: 'Tümü' }, ...customerStatuses.map((s) => ({ value: String(s.value), label: s.label }))];

type CustomerFilters = { q: string; type: number | null; status: string };
const list = useServerList<CustomerSummary, CustomerFilters>({
    url: '/customers',
    filters: () => ({ q: '', type: null, status: '0' }),
    toParams: (f) => ({ q: f.q.trim() || undefined, type: f.type ?? undefined, status: f.status === ALL ? undefined : f.status }),
    onError: (error) => toast.add({ severity: 'error', summary: 'Müşteriler yüklenemedi', detail: apiErrorMessage(error), life: 6000 })
});
const { rows: customers, total, loading, first, pageSize, filters } = list;
const filtered = () => !!filters.q || filters.type !== null || filters.status !== '0';

const defaultColumns: TableColumnDef[] = [
    { key: 'code', defaultLabel: 'Kod' },
    { key: 'customerName', defaultLabel: 'Ad / Unvan', locked: true },
    { key: 'type', defaultLabel: 'Tür' },
    { key: 'taxNumber', defaultLabel: 'VKN / TCKN' },
    { key: 'phone', defaultLabel: 'Telefon' },
    { key: 'email', defaultLabel: 'E-posta' },
    { key: 'cityName', defaultLabel: 'Şehir' },
    { key: 'status', defaultLabel: 'Durum' }
];
const { columns, visibleColumns, saving: savingColumns, hasCustomizations, saveColumns, resetColumns } = useTableColumns('customers.list', defaultColumns);

onMounted(list.load);
</script>

<template>
    <div class="card">
        <div class="flex justify-between items-center mb-4">
            <h2 class="text-2xl font-bold m-0">Müşteriler</h2>
            <Button v-if="auth.hasPermission('customer.create')" label="Yeni Müşteri" icon="pi pi-plus" @click="router.push({ name: 'customer-new' })" />
        </div>
        <ListToolbar :loading="loading" @filter="list.apply" @clear="list.clear">
            <template #quick>
                <IconField class="grow sm:grow-0 sm:w-80">
                    <InputIcon class="pi pi-search" />
                    <InputText v-model="filters.q" placeholder="Unvan, kod ya da VKN ara" aria-label="Ara" maxlength="100" fluid />
                </IconField>
                <Select v-model="filters.type" :options="customerTypes" optionLabel="label" optionValue="value" showClear placeholder="Tüm türler" aria-label="Tür"
                    class="w-56" @change="list.apply" />
                <Select v-model="filters.status" :options="statusFilters" optionLabel="label" optionValue="value" aria-label="Durum" class="w-40" @change="list.apply" />
            </template>
            <template #actions>
                <ColumnSettingsButton :columns="columns" :saving="savingColumns" :hasCustomizations="hasCustomizations" @save="saveColumns" @reset="resetColumns" />
            </template>
        </ListToolbar>
        <DataTable
            :value="customers"
            :loading="loading"
            lazy
            paginator
            :rows="pageSize"
            :rowsPerPageOptions="rowsPerPageOptions"
            :totalRecords="total"
            :first="first"
            dataKey="id"
            rowHover
            class="cursor-pointer"
            :currentPageReportTemplate="currentPageReportTemplate"
            :paginatorTemplate="paginatorTemplate"
            @page="list.onPage"
            @row-click="(e) => router.push({ name: 'customer-detail', params: { id: e.data.id } })"
        >
            <template #empty>
                <div class="text-center text-muted-color py-6">{{ filtered() ? 'Bu ölçütlere uyan müşteri yok.' : 'Henüz müşteri yok.' }}</div>
            </template>
            <Column v-for="col in visibleColumns" :key="col.key" :header="col.label" :style="col.key === 'code' ? 'width: 9rem' : undefined">
                <template #body="{ data }">
                    <template v-if="col.key === 'code'">{{ data.code }}</template>
                    <template v-else-if="col.key === 'customerName'">
                        <div class="font-medium">{{ data.customerName }}</div>
                        <div class="text-sm text-muted-color">{{ labelOf(partyTypes, data.partyType) }}</div>
                    </template>
                    <template v-else-if="col.key === 'type'">{{ labelOf(customerTypes, data.type) }}</template>
                    <template v-else-if="col.key === 'taxNumber'">{{ data.taxInfo?.taxNumber || '-' }}</template>
                    <template v-else-if="col.key === 'phone'">{{ data.contact?.phone || '-' }}</template>
                    <template v-else-if="col.key === 'email'">{{ data.contact?.email || '-' }}</template>
                    <template v-else-if="col.key === 'cityName'">{{ data.cityName || '-' }}</template>
                    <template v-else-if="col.key === 'status'">
                        <Tag :value="statusOf(data.status).label" :severity="statusOf(data.status).severity" />
                    </template>
                </template>
            </Column>
        </DataTable>
    </div>
</template>
