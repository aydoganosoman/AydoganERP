import { ref } from 'vue';
import api from '@/lib/axios';

export interface VatExemptionCode {
    code: string;
    name: string;
    group: string;
}

export interface WithholdingCode {
    code: string;
    name: string;
    /** The share of the VAT the buyer withholds, in percent: 4/10 is 40. */
    ratePercent: number;
}

export interface CodeOption {
    value: string;
    label: string;
}

let exemptionRequest: Promise<VatExemptionCode[]> | null = null;
let withholdingRequest: Promise<WithholdingCode[]> | null = null;
const exemptions = ref<VatExemptionCode[]>([]);
const withholdings = ref<WithholdingCode[]>([]);

/** What a line without VAT is exempt under: GİB's partial and full exemption lists. */
const VAT_EXEMPTION_KINDS = 'Kismi,Tam';

function loadExemptions() {
    exemptionRequest ??= api
        .get<VatExemptionCode[]>('/system-reference/vat-exemption-codes', { params: { kind: VAT_EXEMPTION_KINDS } })
        .then((r) => (exemptions.value = r.data))
        .catch((e) => {
            exemptionRequest = null;
            throw e;
        });
    return exemptionRequest;
}

function loadWithholdings() {
    withholdingRequest ??= api
        .get<WithholdingCode[]>('/system-reference/withholding-codes')
        .then((r) => (withholdings.value = r.data))
        .catch((e) => {
            withholdingRequest = null;
            throw e;
        });
    return withholdingRequest;
}

/** A code already on a document or product that is no longer in the list stays selectable, so it is not lost silently. */
function withCurrent(options: CodeOption[], current: string | null | undefined): CodeOption[] {
    return current && !options.some((o) => o.value === current) ? [{ value: current, label: current }, ...options] : options;
}

/** GİB's VAT exemption codes for Select options; the lists change only with a release, so they are fetched once per page load. */
export function useVatExemptionCodes() {
    loadExemptions().catch(() => undefined);
    const optionsFor = (current?: string | null) =>
        withCurrent(
            exemptions.value.map((c) => ({ value: c.code, label: `${c.code} - ${c.name}` })),
            current
        );
    const nameOf = (code: string | null | undefined) => exemptions.value.find((c) => c.code === code)?.name ?? '';
    return { exemptions, optionsFor, nameOf };
}

/** GİB's withholding codes for Select options, with the rate each one withholds. */
export function useWithholdingCodes() {
    loadWithholdings().catch(() => undefined);
    const optionsFor = (current?: string | null) =>
        withCurrent(
            withholdings.value.map((c) => ({ value: c.code, label: `${c.code} - ${c.name} (${c.ratePercent / 10}/10)` })),
            current
        );
    const rateOf = (code: string | null | undefined) => withholdings.value.find((c) => c.code === code)?.ratePercent ?? null;
    return { withholdings, optionsFor, rateOf };
}
