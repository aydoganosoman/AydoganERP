<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import { useAuthStore } from '@/stores/auth';
import ListToolbar from '@/components/list/ListToolbar.vue';
import PeriodFilter from '@/components/list/PeriodFilter.vue';
import { currentPageReportTemplate, paginatorTemplate, rowsPerPageOptions, useServerList } from '@/composables/useServerList';
import { defaultPeriod, type Period } from '@/lib/period';
import { downloadPost, errorMessage, formatDate } from '@/lib/einvoice';

// Despatch advices (sevk irsaliyeleri), newest first; issued ones can go out as e-İrsaliye.
const router = useRouter();
const toast = useToast();
const auth = useAuthStore();
const canReadEDocuments = computed(() => auth.hasPermission('einvoice.read'));

const statusOptions = [
    { label: 'Taslak', value: 0 },
    { label: 'Kesildi', value: 1 }
];

type DespatchFilters = { period: Period; search: string; status: number | null };
const list = useServerList<any, DespatchFilters>({
    url: '/finance/despatches',
    filters: () => ({ period: defaultPeriod(), search: '', status: null }),
    onError: (error) => toast.add({ severity: 'error', summary: 'İrsaliyeler okunamadı', detail: errorMessage(error), life: 5000 })
});
const { rows, total, loading, first, pageSize, filters, selection } = list;
const busy = ref<string | null>(null);

onMounted(list.load);

function goToDetail(event: { data: any; originalEvent: Event }) {
    if ((event.originalEvent.target as HTMLElement | null)?.closest('button, a, .p-checkbox, [data-pc-section="rowcheckbox"]')) return;
    router.push({ name: 'despatch-detail', params: { id: event.data.id } });
}

// Only despatches sent as e-İrsaliye have a PDF; the zip lists the others in a text file.
async function bulkPdf() {
    const ids = selection.value.filter((r) => r.status === 1).map((r) => r.id);
    if (!ids.length) {
        toast.add({ severity: 'warn', summary: 'PDF yok', detail: 'Yalnızca kesilip gönderilmiş irsaliyelerin PDF’i indirilebilir.', life: 5000 });
        return;
    }
    busy.value = 'bulk:pdf';
    try {
        await downloadPost('/einvoice/documents/bulk-pdf', { ids }, 'irsaliyeler.zip');
    } catch (error) {
        toast.add({ severity: 'error', summary: 'PDF’ler indirilemedi', detail: errorMessage(error), life: 6000 });
    } finally {
        busy.value = null;
    }
}
</script>

<template>
    <div class="card">
        <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
            <h2 class="text-2xl font-bold">İrsaliyeler</h2>
            <Button label="Yeni İrsaliye" icon="pi pi-plus" @click="router.push({ name: 'despatch-new' })" />
        </div>

        <ListToolbar :selectedCount="selection.length" :loading="loading" @filter="list.apply" @clear="list.clear" @clear-selection="selection = []">
            <template #quick>
                <PeriodFilter v-model="filters.period" @change="list.apply" />
                <IconField>
                    <InputIcon class="pi pi-search" />
                    <InputText v-model="filters.search" placeholder="Belge no, alıcı, VKN" maxlength="100" class="w-64" aria-label="Ara" />
                </IconField>
                <Select v-model="filters.status" :options="statusOptions" optionLabel="label" optionValue="value" placeholder="Tüm durumlar" showClear
                    class="w-40" aria-label="Durum" @change="list.apply" />
            </template>
            <template #bulk>
                <Button v-if="canReadEDocuments" label="PDF indir" icon="pi pi-file-pdf" size="small" outlined :loading="busy === 'bulk:pdf'" @click="bulkPdf" />
            </template>
        </ListToolbar>

        <DataTable v-model:selection="selection" :value="rows" :loading="loading" lazy paginator :rows="pageSize" :first="first" :totalRecords="total"
            :rowsPerPageOptions="rowsPerPageOptions" :paginatorTemplate="paginatorTemplate" :currentPageReportTemplate="currentPageReportTemplate"
            dataKey="id" rowHover class="cursor-pointer" @page="list.onPage" @row-click="goToDetail">
            <template #empty>
                <div class="text-center text-muted-color py-6">Bu ölçütlere uyan irsaliye yok.</div>
            </template>
            <Column selectionMode="multiple" headerStyle="width: 3rem" />
            <Column header="Belge No">
                <template #body="{ data }">{{ data.documentNumber ?? 'Taslak' }}</template>
            </Column>
            <Column field="customerName" header="Alıcı" />
            <Column header="İrsaliye Tarihi">
                <template #body="{ data }">{{ formatDate(data.despatchDate) }}</template>
            </Column>
            <Column header="Sevk Tarihi">
                <template #body="{ data }">{{ formatDate(data.shipmentDate) }}</template>
            </Column>
            <Column field="taxNumber" header="VKN / TCKN" />
            <Column header="Durum">
                <template #body="{ data }">
                    <Tag :value="data.status === 1 ? 'Kesildi' : 'Taslak'" :severity="data.status === 1 ? 'success' : 'warn'" />
                </template>
            </Column>
        </DataTable>
    </div>
</template>
