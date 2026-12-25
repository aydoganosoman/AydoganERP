import { computed, ref } from 'vue';
import api from '@/lib/axios';

export interface Currency {
    code: string;
    name: string;
    symbol: string;
}

/** ISO 4217 code for Turkish Lira; documents, product cards, and settings default to it. */
export const DEFAULT_CURRENCY = 'TRY';

const FALLBACK_CURRENCIES: Currency[] = [
    { code: 'TRY', name: 'Türk Lirası', symbol: '₺' },
    { code: 'USD', name: 'ABD Doları', symbol: '$' },
    { code: 'EUR', name: 'Euro', symbol: '€' },
    { code: 'GBP', name: 'İngiliz Sterlini', symbol: '£' },
    { code: 'CHF', name: 'İsviçre Frangı', symbol: 'CHF' }
];

let request: Promise<Currency[]> | null = null;
const currencies = ref<Currency[]>([...FALLBACK_CURRENCIES]);
const loaded = ref(false);

/** The list changes only with a release or reference update, so it is fetched once per page load and shared. */
export function loadCurrencies(): Promise<Currency[]> {
    request ??= api
        .get<Currency[]>('/system-reference/currencies')
        .then((r) => {
            if (r.data.length > 0) currencies.value = r.data;
            loaded.value = true;
            return currencies.value;
        })
        .catch((e) => {
            request = null;
            throw e;
        });
    return request;
}

export function currencySymbol(code: string | null | undefined): string {
    if (!code) return '₺';
    const normalized = code.trim().toUpperCase();
    return currencies.value.find((c) => c.code === normalized)?.symbol ?? normalized;
}

export function currencyLabel(code: string | null | undefined): string {
    if (!code) return `${DEFAULT_CURRENCY} (₺)`;
    const normalized = code.trim().toUpperCase();
    const match = currencies.value.find((c) => c.code === normalized);
    return match ? `${match.code} (${match.symbol})` : normalized;
}

export function formatCurrency(amount: number, code: string | null | undefined = DEFAULT_CURRENCY): string {
    const normalized = (code || DEFAULT_CURRENCY).trim().toUpperCase();
    try {
        return new Intl.NumberFormat('tr-TR', { style: 'currency', currency: normalized }).format(amount);
    } catch {
        const formatted = amount.toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
        return `${formatted} ${currencySymbol(normalized)}`;
    }
}

/** ISO 4217 currencies for Select options and formatting across invoices, products, bank accounts, and billing. */
export function useCurrencies() {
    const loading = ref(!loaded.value);
    loadCurrencies()
        .catch(() => undefined)
        .finally(() => (loading.value = false));

    const options = computed(() =>
        currencies.value.map((c) => ({ value: c.code, label: `${c.code} (${c.symbol}) - ${c.name}` }))
    );

    const shortOptions = computed(() =>
        currencies.value.map((c) => ({ value: c.code, label: `${c.code} (${c.symbol})` }))
    );

    function currencyName(code: string | null | undefined): string {
        if (!code) return '-';
        const normalized = code.trim().toUpperCase();
        return currencies.value.find((c) => c.code === normalized)?.name ?? normalized;
    }

    return {
        currencies,
        options,
        shortOptions,
        loading,
        currencyName,
        currencySymbol,
        currencyLabel,
        formatCurrency,
        reload: loadCurrencies
    };
}
