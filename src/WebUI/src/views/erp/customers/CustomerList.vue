<script setup lang="ts">
import { onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import type { DataTablePageEvent } from 'primevue/datatable';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { apiErrorMessage } from '@/lib/errors';
import { customerTypes, labelOf, partyTypes, statusOf, type CustomerSummary } from '@/lib/customers';
import { useAuthStore } from '@/stores/auth';

const router = useRouter();
const toast = useToast();
const auth = useAuthStore();

const customers = ref<CustomerSummary[]>([]);
const total = ref(0);
const page = ref(1);
const pageSize = ref(20);
const loading = ref(true);

onMounted(load);

async function load() {
    loading.value = true;
    try {
        const { data } = await api.get('/customers', { params: { page: page.value, pageSize: pageSize.value } });
        customers.value = data.items;
        total.value = data.totalCount;
    } catch (error) {
        toast.add({ severity: 'error', summary: 'Müşteriler yüklenemedi', detail: apiErrorMessage(error), life: 6000 });
    } finally {
        loading.value = false;
    }
}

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
            <template #empty><div class="text-center text-muted-color py-6">Henüz müşteri yok.</div></template>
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
            <Column header="Vergi No">
                <template #body="{ data }">{{ data.taxInfo?.taxNumber || '-' }}</template>
            </Column>
            <Column header="Telefon">
                <template #body="{ data }">{{ data.contact?.phone || '-' }}</template>
            </Column>
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="statusOf(data.status).label" :severity="statusOf(data.status).severity" />
                </template>
            </Column>
        </DataTable>
    </div>
</template>
