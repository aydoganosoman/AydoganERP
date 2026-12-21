<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useToast } from 'primevue/usetoast';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const outboxColumns: AppTableColumn[] = [
    { key: 'source', defaultLabel: 'Kaynak', width: '7rem', field: 'source' },
    { key: 'eventType', defaultLabel: 'Event', locked: true, filterValue: (r) => `${shortEventName(r.eventType)} ${r.eventType ?? ''} ${r.id ?? ''}` },
    { key: 'error', defaultLabel: 'Hata', field: 'error' },
    { key: 'retryCount', defaultLabel: 'Deneme', width: '6rem', align: 'center', field: 'retryCount' },
    { key: 'failedOn', defaultLabel: 'Başarısızlık Zamanı', width: '11rem', format: (r) => String(formatDateTime(r.failedOn)) }
];
import {
    formatDateTime,
    formatJsonPayload,
    outboxAdminApi,
    shortEventName,
    type DeadLetterOutboxItem,
    type OutboxSummaryResponse
} from '@/lib/outboxAdmin';

const toast = useToast();

const summary = ref<OutboxSummaryResponse>({
    totalPending: 0,
    totalFailed: 0,
    sources: []
});
const deadLetters = ref<DeadLetterOutboxItem[]>([]);
const selectedSource = ref<string>('all');
const loading = ref(true);
const requeuingId = ref<string | null>(null);
const inspected = ref<DeadLetterOutboxItem | null>(null);
const detailVisible = ref(false);

const sourceOptions = computed(() => {
    const dynamic = summary.value.sources.map((s) => ({
        value: s.source,
        label: `${s.source} (${s.failedCount})`
    }));
    return [{ value: 'all', label: `Tümü (${summary.value.totalFailed})` }, ...dynamic];
});

onMounted(load);

watch(selectedSource, () => {
    loadDeadLetters();
});

async function load() {
    loading.value = true;
    try {
        const [summaryData, deadLetterData] = await Promise.all([
            outboxAdminApi.summary(),
            outboxAdminApi.deadLetters(selectedSource.value === 'all' ? undefined : selectedSource.value)
        ]);
        summary.value = summaryData;
        deadLetters.value = deadLetterData;
    } catch {
        toast.add({
            severity: 'error',
            summary: 'Outbox verileri yüklenemedi',
            detail: 'Yalnızca sistem yöneticileri bu ekrana erişebilir.',
            life: 5000
        });
    } finally {
        loading.value = false;
    }
}

async function loadDeadLetters() {
    loading.value = true;
    try {
        deadLetters.value = await outboxAdminApi.deadLetters(
            selectedSource.value === 'all' ? undefined : selectedSource.value
        );
    } catch {
        toast.add({
            severity: 'error',
            summary: 'Dead-letter listesi alınamadı',
            life: 5000
        });
    } finally {
        loading.value = false;
    }
}

function inspectItem(item: DeadLetterOutboxItem) {
    inspected.value = item;
    detailVisible.value = true;
}

async function requeue(item: DeadLetterOutboxItem) {
    requeuingId.value = item.id;
    try {
        await outboxAdminApi.requeue(item.source, item.id);
        toast.add({
            severity: 'success',
            summary: 'Yeniden kuyruğa alındı',
            detail: `${shortEventName(item.eventType)} tekrar işlenmek üzere kuyruğa alındı.`,
            life: 4000
        });
        detailVisible.value = false;
        await load();
    } catch {
        toast.add({
            severity: 'error',
            summary: 'Yeniden kuyruğa alınamadı',
            detail: 'Mesaj zaten işlenmiş veya bulunamadı.',
            life: 5000
        });
    } finally {
        requeuingId.value = null;
    }
}
</script>

<template>
    <div class="flex flex-col gap-4">
        <div class="card mb-0">
            <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
                <div>
                    <h2 class="text-2xl font-bold m-0">Outbox &amp; Dead-Letter İzleme</h2>
                    <p class="text-muted-color m-0 mt-1">
                        Modüller arası kuyruk durumu ve maksimum deneme sonrası başarısız olan mesajlar.
                    </p>
                </div>
                <Button label="Yenile" icon="pi pi-refresh" severity="secondary" :loading="loading" @click="load" />
            </div>

            <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-4">
                <div class="surface-ground border border-surface rounded-lg p-4">
                    <div class="text-sm text-muted-color">Toplam Bekleyen</div>
                    <div class="text-3xl font-bold mt-1">{{ summary.totalPending }}</div>
                </div>
                <div class="surface-ground border border-surface rounded-lg p-4">
                    <div class="text-sm text-muted-color">Toplam Dead-Letter</div>
                    <div class="text-3xl font-bold mt-1" :class="summary.totalFailed > 0 ? 'text-red-500' : 'text-green-600'">
                        {{ summary.totalFailed }}
                    </div>
                </div>
                <div
                    v-for="src in summary.sources"
                    :key="src.source"
                    class="surface-ground border border-surface rounded-lg p-4"
                >
                    <div class="flex items-center justify-between">
                        <span class="text-sm font-semibold uppercase">{{ src.source }}</span>
                        <Tag
                            :value="src.failedCount > 0 ? `${src.failedCount} Hata` : 'Sağlıklı'"
                            :severity="src.failedCount > 0 ? 'danger' : 'success'"
                        />
                    </div>
                    <div class="text-sm text-muted-color mt-2">
                        Bekleyen: <span class="font-semibold text-color">{{ src.pendingCount }}</span>
                    </div>
                </div>
            </div>
        </div>

        <div class="card mb-0">
            <div class="flex flex-wrap justify-between items-center gap-3 mb-4">
                <h3 class="text-lg font-semibold m-0">Dead-Letter Mesajları</h3>
                <SelectButton
                    v-model="selectedSource"
                    :options="sourceOptions"
                    optionLabel="label"
                    optionValue="value"
                    :allowEmpty="false"
                    aria-label="Outbox kaynağı"
                />
            </div>

            <AppDataTable
                table-key="admin.outbox"
                :columns="outboxColumns"
                :value="deadLetters"
                :loading="loading"
                dataKey="id"
                paginator
                :rows="20"
                :rowsPerPageOptions="[10, 20, 50]"
                rowHover
            >
                <template #empty>
                    <div class="text-center text-muted-color py-8">
                        <i class="pi pi-check-circle text-3xl text-green-500 mb-2 block" />
                        Dead-letter kuyruğunda bekleyen başarısız mesaj yok.
                    </div>
                </template>
                <template #cell-source="{ data }">
                    <Tag :value="data.source" severity="secondary" class="uppercase" />
                </template>
                <template #cell-eventType="{ data }">
                    <div class="font-medium" v-tooltip.top="data.eventType">{{ shortEventName(data.eventType) }}</div>
                    <div class="text-xs text-muted-color font-mono">{{ data.id }}</div>
                </template>
                <template #cell-error="{ data }">
                    <div class="text-sm text-red-600 line-clamp-2 max-w-md">{{ data.error || '—' }}</div>
                </template>
                <template #cell-retryCount="{ data }">
                    <Tag :value="String(data.retryCount)" severity="danger" />
                </template>
                <template #trailing-columns>
                    <Column style="width: 8rem" :reorderableColumn="false">
                        <template #body="{ data }">
                            <div class="flex justify-end gap-1 flex-nowrap">
                                <Button
                                    v-tooltip.top="'Detay / Payload'"
                                    icon="pi pi-eye"
                                    text
                                    rounded
                                    severity="secondary"
                                    aria-label="Detay"
                                    @click="inspectItem(data)"
                                />
                                <Button
                                    v-tooltip.top="'Yeniden kuyruğa al'"
                                    icon="pi pi-replay"
                                    text
                                    rounded
                                    severity="warn"
                                    aria-label="Yeniden kuyruğa al"
                                    :loading="requeuingId === data.id"
                                    @click="requeue(data)"
                                />
                            </div>
                        </template>
                    </Column>
                </template>
            </AppDataTable>
        </div>

        <Dialog v-model:visible="detailVisible" modal header="Dead-Letter Mesaj Detayı" :style="{ width: '48rem', maxWidth: '95vw' }">
            <div v-if="inspected" class="flex flex-col gap-3">
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-3 text-sm">
                    <div>
                        <div class="text-muted-color">Kaynak</div>
                        <div class="font-semibold uppercase">{{ inspected.source }}</div>
                    </div>
                    <div>
                        <div class="text-muted-color">Message Id</div>
                        <div class="font-mono text-xs">{{ inspected.id }}</div>
                    </div>
                    <div>
                        <div class="text-muted-color">Oluşma Zamanı</div>
                        <div>{{ formatDateTime(inspected.occurredOn) }}</div>
                    </div>
                    <div>
                        <div class="text-muted-color">Başarısızlık Zamanı</div>
                        <div>{{ formatDateTime(inspected.failedOn) }}</div>
                    </div>
                </div>

                <div>
                    <div class="text-sm text-muted-color mb-1">Event Tipi</div>
                    <div class="font-mono text-xs surface-ground p-2 rounded border border-surface break-all">
                        {{ inspected.eventType }}
                    </div>
                </div>

                <div>
                    <div class="text-sm text-muted-color mb-1">Hata Mesajı</div>
                    <pre class="text-xs text-red-600 surface-ground p-3 rounded border border-surface whitespace-pre-wrap m-0">{{ inspected.error || '—' }}</pre>
                </div>

                <div>
                    <div class="text-sm text-muted-color mb-1">Payload (JSON)</div>
                    <pre class="text-xs font-mono surface-ground p-3 rounded border border-surface overflow-auto max-h-72 m-0">{{ formatJsonPayload(inspected.payload) }}</pre>
                </div>
            </div>

            <template #footer>
                <Button label="Kapat" severity="secondary" text @click="detailVisible = false" />
                <Button
                    v-if="inspected"
                    label="Yeniden Kuyruğa Al"
                    icon="pi pi-replay"
                    severity="warn"
                    :loading="requeuingId === inspected.id"
                    @click="requeue(inspected)"
                />
            </template>
        </Dialog>
    </div>
</template>
