import { computed, ref } from 'vue';
import api from '@/lib/axios';

export interface UnitCode {
    code: string;
    name: string;
}

/** The GİB (UN/ECE Rec 20) code for "adet"; documents and product cards default to it. */
export const DEFAULT_UNIT_CODE = 'C62';

let request: Promise<UnitCode[]> | null = null;
const units = ref<UnitCode[]>([]);

/** The list changes only with a release, so it is fetched once per page load and shared. */
function loadUnitCodes(): Promise<UnitCode[]> {
    request ??= api
        .get<UnitCode[]>('/system-reference/unit-codes')
        .then((r) => (units.value = r.data))
        .catch((e) => {
            request = null;
            throw e;
        });
    return request;
}

/** Unit codes for Select options and for showing a code's name, e.g. on product cards and invoice lines. */
export function useUnitCodes() {
    const loading = ref(units.value.length === 0);
    loadUnitCodes()
        .catch(() => undefined)
        .finally(() => (loading.value = false));

    const options = computed(() => units.value.map((u) => ({ value: u.code, label: `${u.name} (${u.code})` })));

    function unitName(code: string | null | undefined): string {
        if (!code) return '-';
        return units.value.find((u) => u.code === code)?.name ?? code;
    }

    return { units, options, loading, unitName, reload: loadUnitCodes };
}
