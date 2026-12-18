<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter, type RouteLocationRaw } from 'vue-router';
import api from '@/lib/axios';
import { errorMessage, formatDateTime, formatMoney, incomingDespatchStatuses, incomingStatuses, statusWord, submissionStatuses, type Severity } from '@/lib/einvoice';
import { useAuthStore } from '@/stores/auth';
import { toIsoDay } from '@/lib/period';

interface CurrencyTotal {
    currency: string;
    count: number;
    total: number;
}

interface PeriodTotals {
    count: number;
    totalTry: number;
    byCurrency: CurrencyTotal[];
}

interface MonthlyCounts {
    month: number;
    salesInvoices: number;
    purchaseInvoices: number;
    outgoingDespatches: number;
}

type RecentKind = 'outgoingInvoice' | 'incomingInvoice' | 'outgoingDespatch' | 'incomingDespatch';

interface RecentDocument {
    id: string;
    kind: RecentKind;
    documentNumber: string | null;
    counterparty: string | null;
    date: string;
    status: number;
    submissionStatus: number | null;
    documentType: number | null;
}

/** GET /dashboard/summary; a section the user may not see is null (counters) or empty (lists). */
interface DashboardSummary {
    incomingInvoicesAwaitingAnswer: { count: number; expiringSoon: number } | null;
    incomingDespatchesAwaitingAnswer: number | null;
    failedSubmissions: number | null;
    draftInvoices: number | null;
    thisMonthSales: PeriodTotals | null;
    thisMonthPurchases: PeriodTotals | null;
    monthly: MonthlyCounts[];
    recent: RecentDocument[];
}

type Tone = 'neutral' | 'warn' | 'danger';

interface Counter {
    key: string;
    title: string;
    value: string;
    detail?: string;
    icon: string;
    tone: Tone;
    to: RouteLocationRaw;
}

const auth = useAuthStore();
const router = useRouter();

const summary = ref<DashboardSummary | null>(null);
const loading = ref(false);
const error = ref('');
const canSee = computed(() => auth.hasPermission('finance.read') || auth.hasPermission('einvoice.read'));

onMounted(async () => {
    if (!canSee.value) return;
    loading.value = true;
    try {
        const { data } = await api.get<DashboardSummary>('/dashboard/summary');
        summary.value = data;
    } catch (e) {
        error.value = errorMessage(e, 'Özet yüklenemedi.');
    } finally {
        loading.value = false;
    }
});

// --- Counters: each opens its list filtered to what it counts ------------------------------------------------
// The lists read their filters from these query parameters: status (numeric; the submissions list also takes several
// separated by commas), invoiceType (0 sale, 1 purchase) and period. Pending, failed and draft cards open with
// period=all, so the lists' default "son 1 ay" does not hide older records the counter includes. The month cards use
// the whole calendar month, as the summary counts it, and only issued invoices.
const counters = computed<Counter[]>(() => {
    const s = summary.value;
    if (!s) return [];
    const list: Counter[] = [];
    const pending = (n: number, tone: Tone): Tone => (n > 0 ? tone : 'neutral');

    if (s.incomingInvoicesAwaitingAnswer) {
        const { count, expiringSoon } = s.incomingInvoicesAwaitingAnswer;
        list.push({
            key: 'incoming-invoices',
            title: 'Yanıt bekleyen gelen fatura',
            value: String(count),
            detail: expiringSoon > 0 ? `${expiringSoon} tanesinin yanıt süresi dolmak üzere` : 'Yanıt süresi dolmak üzere olan yok',
            icon: 'pi pi-inbox',
            tone: expiringSoon > 0 ? 'danger' : pending(count, 'warn'),
            to: { name: 'einvoice-inbox', query: { status: '2', period: 'all' } }
        });
    }
    if (s.incomingDespatchesAwaitingAnswer != null) {
        list.push({
            key: 'incoming-despatches',
            title: 'Yanıt bekleyen gelen irsaliye',
            value: String(s.incomingDespatchesAwaitingAnswer),
            detail: 'Alındı yanıtı gönderilmemiş',
            icon: 'pi pi-truck',
            tone: pending(s.incomingDespatchesAwaitingAnswer, 'warn'),
            to: { name: 'einvoice-despatch-inbox', query: { status: '1', period: 'all' } }
        });
    }
    if (s.failedSubmissions != null) {
        list.push({
            key: 'failed-submissions',
            title: 'Hataya düşen gönderim',
            value: String(s.failedSubmissions),
            detail: 'Hatalı ya da alıcının reddettiği',
            icon: 'pi pi-exclamation-triangle',
            tone: pending(s.failedSubmissions, 'danger'),
            to: { name: 'einvoice-submissions', query: { status: '5,6', period: 'all' } }
        });
    }
    if (s.draftInvoices != null) {
        list.push({
            key: 'draft-invoices',
            title: 'Kesilmeyi bekleyen taslak fatura',
            value: String(s.draftInvoices),
            detail: 'Satış faturası taslakları',
            icon: 'pi pi-file-edit',
            tone: pending(s.draftInvoices, 'warn'),
            to: { name: 'invoices', query: { invoiceType: '0', status: '0', period: 'all' } }
        });
    }
    if (s.thisMonthSales) {
        list.push({
            key: 'sales',
            title: 'Bu ay kesilen satış',
            value: formatMoney(s.thisMonthSales.totalTry),
            detail: periodDetail(s.thisMonthSales),
            icon: 'pi pi-arrow-up-right',
            tone: 'neutral',
            to: { name: 'invoices', query: { invoiceType: '0', status: '1', ...thisCalendarMonth() } }
        });
    }
    if (s.thisMonthPurchases) {
        list.push({
            key: 'purchases',
            title: 'Bu ay alış',
            value: formatMoney(s.thisMonthPurchases.totalTry),
            detail: periodDetail(s.thisMonthPurchases),
            icon: 'pi pi-arrow-down-left',
            tone: 'neutral',
            to: { name: 'invoices', query: { invoiceType: '1', status: '1', ...thisCalendarMonth() } }
        });
    }
    return list;
});

/** The whole current month as a custom period: the summary counts invoices dated later this month too. */
function thisCalendarMonth() {
    const today = new Date();
    return {
        period: 'custom',
        from: toIsoDay(new Date(today.getFullYear(), today.getMonth(), 1)),
        to: toIsoDay(new Date(today.getFullYear(), today.getMonth() + 1, 0))
    };
}

/** "3 fatura" and, when other currencies are in it, their own totals; the headline is the TRY equivalent. */
function periodDetail(t: PeriodTotals) {
    const foreign = t.byCurrency.filter((c) => c.currency !== 'TRY').map((c) => formatMoney(c.total, c.currency));
    return foreign.length ? `${t.count} fatura · ${foreign.join(' + ')} dahil (TL karşılığı)` : `${t.count} fatura`;
}

const toneStyle: Record<Tone, Record<string, string>> = {
    neutral: { '--tone': 'var(--p-text-muted-color)', '--tone-bg': 'var(--p-content-hover-background)' },
    warn: { '--tone': 'var(--p-yellow-500)', '--tone-bg': 'color-mix(in srgb, var(--p-yellow-500) 15%, transparent)' },
    danger: { '--tone': 'var(--p-red-500)', '--tone-bg': 'color-mix(in srgb, var(--p-red-500) 15%, transparent)' }
};

// --- Recent documents ------------------------------------------------------------------------------------------
const recentTab = ref('outgoing');
const outgoing = computed(() => (summary.value?.recent ?? []).filter((d) => d.kind.startsWith('outgoing')).slice(0, 10));
const incoming = computed(() => (summary.value?.recent ?? []).filter((d) => d.kind.startsWith('incoming')).slice(0, 10));

const kindInfo: Record<RecentKind, { label: string; icon: string }> = {
    outgoingInvoice: { label: 'Giden fatura', icon: 'pi pi-file-export' },
    outgoingDespatch: { label: 'Giden irsaliye', icon: 'pi pi-truck' },
    incomingInvoice: { label: 'Gelen fatura', icon: 'pi pi-file-import' },
    incomingDespatch: { label: 'Gelen irsaliye', icon: 'pi pi-box' }
};

const invoiceStatuses: Record<number, { label: string; severity: Severity }> = {
    0: { label: 'Taslak', severity: 'warn' },
    1: { label: 'Kesildi', severity: 'success' },
    2: { label: 'İptal', severity: 'danger' }
};
const despatchStatuses: Record<number, { label: string; severity: Severity }> = {
    0: { label: 'Taslak', severity: 'warn' },
    1: { label: 'Kesildi', severity: 'success' }
};

function statusTags(d: RecentDocument) {
    const table = { outgoingInvoice: invoiceStatuses, outgoingDespatch: despatchStatuses, incomingInvoice: incomingStatuses, incomingDespatch: incomingDespatchStatuses }[d.kind];
    const tags = [statusWord(table, d.status)];
    if (d.submissionStatus != null) tags.push(statusWord(submissionStatuses, d.submissionStatus));
    return tags;
}

function openDocument(d: RecentDocument) {
    if (d.kind === 'outgoingInvoice') router.push({ name: 'invoice-detail', params: { id: d.id } });
    else if (d.kind === 'outgoingDespatch') router.push({ name: 'despatch-detail', params: { id: d.id } });
    else if (d.kind === 'incomingInvoice') router.push({ name: 'einvoice-inbox' });
    else router.push({ name: 'einvoice-despatch-inbox' });
}

// --- Monthly document counts -------------------------------------------------------------------------------------
const monthNames = ['Oca', 'Şub', 'Mar', 'Nis', 'May', 'Haz', 'Tem', 'Ağu', 'Eyl', 'Eki', 'Kas', 'Ara'];

const chartData = computed(() => {
    const monthly = summary.value?.monthly ?? [];
    const css = getComputedStyle(document.documentElement);
    const color = (name: string) => css.getPropertyValue(name).trim();
    return {
        labels: monthly.map((m) => monthNames[m.month - 1]),
        datasets: [
            { label: 'Satış faturası', data: monthly.map((m) => m.salesInvoices), backgroundColor: color('--p-primary-500'), borderRadius: 4 },
            { label: 'Alış faturası', data: monthly.map((m) => m.purchaseInvoices), backgroundColor: color('--p-surface-400'), borderRadius: 4 },
            { label: 'Giden irsaliye', data: monthly.map((m) => m.outgoingDespatches), backgroundColor: color('--p-orange-400'), borderRadius: 4 }
        ]
    };
});

const chartOptions = computed(() => {
    const css = getComputedStyle(document.documentElement);
    const text = css.getPropertyValue('--p-text-muted-color').trim();
    const grid = css.getPropertyValue('--p-content-border-color').trim();
    return {
        maintainAspectRatio: false,
        plugins: { legend: { labels: { color: text } } },
        scales: {
            x: { ticks: { color: text }, grid: { display: false } },
            y: { beginAtZero: true, ticks: { color: text, precision: 0 }, grid: { color: grid } }
        }
    };
});

const hasMonthly = computed(() => (summary.value?.monthly.length ?? 0) > 0);
const year = new Date().getFullYear();
</script>

<template>
    <div class="flex flex-col gap-6">
        <div>
            <h2 class="text-2xl font-bold m-0">Hoş geldiniz, {{ auth.user?.email }}</h2>
            <p v-if="auth.currentCompanyName" class="text-muted-color m-0 mt-1">{{ auth.currentCompanyName }}</p>
        </div>

        <Message v-if="!canSee" severity="info">Özet bilgileri görmek için fatura ya da e-belge görüntüleme yetkiniz olmalı.</Message>
        <Message v-if="error" severity="error">{{ error }}</Message>

        <div v-if="loading" class="grid grid-cols-12 gap-6">
            <div v-for="i in 6" :key="i" class="col-span-12 md:col-span-6 xl:col-span-4">
                <Skeleton height="7.5rem" />
            </div>
        </div>

        <div v-else-if="counters.length" class="grid grid-cols-12 gap-6">
            <div v-for="c in counters" :key="c.key" class="col-span-12 md:col-span-6 xl:col-span-4">
                <RouterLink :to="c.to" class="card mb-0 h-full block counter" :style="toneStyle[c.tone]">
                    <div class="flex justify-between gap-4">
                        <div class="min-w-0">
                            <span class="block text-muted-color font-medium mb-3">{{ c.title }}</span>
                            <div class="text-color font-semibold text-2xl">{{ c.value }}</div>
                            <div v-if="c.detail" class="text-sm text-muted-color mt-2 truncate">{{ c.detail }}</div>
                        </div>
                        <div class="counter-icon flex items-center justify-center rounded-border shrink-0">
                            <i :class="c.icon" class="!text-xl"></i>
                        </div>
                    </div>
                </RouterLink>
            </div>
        </div>

        <div v-if="summary" class="grid grid-cols-12 gap-6">
            <div class="col-span-12 xl:col-span-6">
                <div class="card mb-0 h-full">
                    <div class="flex justify-between items-center mb-2">
                        <h3 class="text-xl font-semibold m-0">Son belgeler</h3>
                    </div>
                    <Tabs v-model:value="recentTab">
                        <TabList>
                            <Tab value="outgoing">Giden</Tab>
                            <Tab value="incoming">Gelen</Tab>
                        </TabList>
                        <TabPanels class="!px-0">
                            <TabPanel v-for="tab in ['outgoing', 'incoming']" :key="tab" :value="tab">
                                <Timeline v-if="(tab === 'outgoing' ? outgoing : incoming).length" :value="tab === 'outgoing' ? outgoing : incoming" class="recent-timeline">
                                    <template #marker="{ item }">
                                        <span class="flex items-center justify-center rounded-full recent-marker">
                                            <i :class="kindInfo[item.kind as RecentKind].icon" class="!text-sm"></i>
                                        </span>
                                    </template>
                                    <template #content="{ item }">
                                        <button type="button" class="recent-item w-full text-left mb-4" @click="openDocument(item)">
                                            <div class="flex justify-between gap-2">
                                                <span class="font-medium truncate">{{ item.documentNumber || 'Numarasız taslak' }}</span>
                                                <span class="text-sm text-muted-color whitespace-nowrap">{{ formatDateTime(item.date) }}</span>
                                            </div>
                                            <div class="text-sm text-muted-color truncate">{{ kindInfo[item.kind as RecentKind].label }} · {{ item.counterparty || '-' }}</div>
                                            <div class="flex gap-1 mt-1">
                                                <Tag v-for="t in statusTags(item)" :key="t.label" :value="t.label" :severity="t.severity" class="!text-xs" />
                                            </div>
                                        </button>
                                    </template>
                                </Timeline>
                                <p v-else class="text-muted-color m-0 py-4">
                                    {{ tab === 'outgoing' ? 'Henüz giden belge yok.' : 'Henüz gelen belge yok.' }}
                                </p>
                            </TabPanel>
                        </TabPanels>
                    </Tabs>
                </div>
            </div>

            <div v-if="hasMonthly" class="col-span-12 xl:col-span-6">
                <div class="card mb-0 h-full">
                    <h3 class="text-xl font-semibold m-0 mb-4">{{ year }} aylık belge adedi</h3>
                    <Chart type="bar" :data="chartData" :options="chartOptions" class="h-80" />
                </div>
            </div>
        </div>
    </div>
</template>

<style scoped>
.counter {
    color: inherit;
    text-decoration: none;
    border-left: 4px solid var(--tone);
    transition: box-shadow 0.15s;
}

.counter:hover {
    box-shadow: 0 2px 8px color-mix(in srgb, var(--tone) 25%, transparent);
}

.counter-icon {
    width: 2.75rem;
    height: 2.75rem;
    color: var(--tone);
    background: var(--tone-bg);
}

.recent-marker {
    width: 2rem;
    height: 2rem;
    color: var(--p-primary-color);
    background: var(--p-content-hover-background);
}

.recent-item {
    background: none;
    border: 0;
    padding: 0.25rem 0.5rem;
    border-radius: var(--p-content-border-radius);
    cursor: pointer;
    color: inherit;
    font: inherit;
}

.recent-item:hover {
    background: var(--p-content-hover-background);
}

:deep(.recent-timeline .p-timeline-event-opposite) {
    display: none;
}
</style>
