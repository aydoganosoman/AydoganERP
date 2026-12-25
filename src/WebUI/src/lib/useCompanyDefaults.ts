import { ref } from 'vue';
import api from '@/lib/axios';
import { DEFAULT_CURRENCY } from '@/lib/useCurrencies';
import { DEFAULT_UNIT_CODE } from '@/lib/useUnitCodes';
import { useAuthStore } from '@/stores/auth';

/** What new invoices, despatches and product cards of the current company open with. */
export interface CompanyDefaults {
    defaultVatRate: number;
    defaultPriceIncludesVat: boolean;
    /** GİB (UN/ECE Rec 20) unit code, e.g. C62. */
    defaultUnitCode: string;
    /** ISO 4217 currency code, e.g. TRY, USD, EUR. */
    defaultCurrency: string;
    /** 1 Temel, 2 Ticari; used for new e-invoices. */
    defaultInvoiceScenario: number;
    /** Due days of a sale when the customer card has none. */
    defaultSalesDueDays: number | null;
    /** Issuing or cancelling an invoice or despatch moves stock. */
    stockFollowsDocuments: boolean;
    ean13Prefix: string | null;
}

/** The server's defaults for a company that has not set its own. */
export const STANDARD_COMPANY_DEFAULTS: Readonly<CompanyDefaults> = Object.freeze({
    defaultVatRate: 20,
    defaultPriceIncludesVat: false,
    defaultUnitCode: DEFAULT_UNIT_CODE,
    defaultCurrency: DEFAULT_CURRENCY,
    defaultInvoiceScenario: 1,
    defaultSalesDueDays: null,
    stockFollowsDocuments: true,
    ean13Prefix: null
});

export const defaultScenarioOptions = [
    { label: 'Temel Fatura', value: 1 },
    { label: 'Ticari Fatura', value: 2 }
];

/** Permissions that may read the defaults; without one of them the standard defaults are used. */
const READERS = ['company.read', 'finance.read', 'finance.create', 'finance.update', 'product.create', 'product.update'];

// One request per company and page load; saving the settings replaces the cached value.
const cache = new Map<string, Promise<CompanyDefaults>>();

const standard = (): CompanyDefaults => ({ ...STANDARD_COMPANY_DEFAULTS });

export function loadCompanyDefaults(): Promise<CompanyDefaults> {
    const auth = useAuthStore();
    const key = auth.currentCompanyId ?? '';
    if (!READERS.some((p) => auth.hasPermission(p))) return Promise.resolve(standard());

    let request = cache.get(key);
    if (!request) {
        request = api
            .get<CompanyDefaults>('/company-settings/defaults')
            .then((r) => ({ ...standard(), ...r.data }))
            .catch(() => {
                cache.delete(key);
                return standard();
            });
        cache.set(key, request);
    }
    return request;
}

/** Keeps the cache in step after the defaults are saved on the company settings page. */
export function rememberCompanyDefaults(defaults: CompanyDefaults) {
    const auth = useAuthStore();
    cache.set(auth.currentCompanyId ?? '', Promise.resolve({ ...defaults }));
}

/**
 * The current company's defaults: `defaults` holds the standard ones until the server answers, and `ready`
 * resolves with the loaded ones, so a new record can be filled once they are known.
 */
export function useCompanyDefaults() {
    const defaults = ref<CompanyDefaults>(standard());
    const loading = ref(true);
    const ready = loadCompanyDefaults().then((d) => {
        defaults.value = d;
        loading.value = false;
        return d;
    });
    return { defaults, loading, ready };
}
