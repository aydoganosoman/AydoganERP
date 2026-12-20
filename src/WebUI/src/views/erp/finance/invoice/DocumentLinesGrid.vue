<script setup lang="ts">
import { computed, reactive, ref, watch } from 'vue';
import type { AutoCompleteCompleteEvent, AutoCompleteOptionSelectEvent } from 'primevue/autocomplete';
import api from '@/lib/axios';
import { lookupProduct, type ProductLookup } from '@/lib/products';
import { DEFAULT_UNIT_CODE, useUnitCodes } from '@/lib/useUnitCodes';
import { useVatExemptionCodes, useWithholdingCodes } from '@/lib/useTaxCodes';
import { computeInvoiceTotals, newLine, priceExcludingVat, type EditableLine, type LineAmounts } from '@/lib/invoiceTotals';

const lines = defineModel<EditableLine[]>({ required: true });
const props = withDefaults(
    defineProps<{
        disabled?: boolean;
        /** Line amounts to show; computed here when not given (a draft is computed live, a saved one by the server). */
        amounts?: LineAmounts[] | null;
        /** Show the price, discount and VAT columns; a despatch advice lists goods only. */
        priced?: boolean;
        /** A purchase invoice: lines take the card's purchase price and VAT, not the sales ones. */
        incoming?: boolean;
        /** Allow withholding (tevkifat) on lines; only a withholding invoice has it. */
        withholding?: boolean;
        /** An export invoice: lines carry a GTİP number and are exempt from VAT. */
        exported?: boolean;
        /** Without the priced columns, still offer an optional unit price (a despatch may print one). */
        optionalPrice?: boolean;
        /** A received invoice: its lines are the seller's, so picking a product only links it. */
        linkOnly?: boolean;
        /** Values a new line opens with, e.g. the company's default VAT rate and unit. */
        lineDefaults?: Partial<EditableLine> | null;
    }>(),
    { disabled: false, amounts: null, priced: true, incoming: false, withholding: false, exported: false, optionalPrice: false, linkOnly: false, lineDefaults: null }
);

const { options: unitOptions, unitName } = useUnitCodes();
const { optionsFor: exemptionOptionsFor, nameOf: exemptionName } = useVatExemptionCodes();
const { optionsFor: withholdingOptionsFor, rateOf: withholdingRateOf } = useWithholdingCodes();

/** Picking an exemption fills its reason with GİB's wording unless one was typed; picking a withholding code brings its rate. */
function pickExemption(line: EditableLine, code: string | null) {
    line.vatExemptionCode = code ?? '';
    if (code && !line.vatExemptionReason) line.vatExemptionReason = exemptionName(code);
}

function pickWithholding(line: EditableLine, code: string | null) {
    line.withholdingCode = code ?? '';
    line.withholdingRate = code ? withholdingRateOf(code) : null;
}

function addLine() {
    lines.value.push({ ...newLine(), ...props.lineDefaults });
}

function copyLine(index: number) {
    lines.value.splice(index + 1, 0, { ...lines.value[index] });
}

function removeLine(index: number) {
    lines.value.splice(index, 1);
}

const shown = computed<LineAmounts[]>(() => props.amounts ?? computeInvoiceTotals(lines.value).lines);
const money = (v: number | undefined) => (v ?? 0).toLocaleString('tr-TR', { minimumFractionDigits: 2, maximumFractionDigits: 2 });

// --- Product search: picking one fills the line; free text is kept as the description. ---
const suggestions = ref<ProductLookup[]>([]);

async function searchProducts(event: AutoCompleteCompleteEvent) {
    try {
        const { data } = await api.get<ProductLookup[]>('/products/lookup', { params: { q: event.query.trim() || undefined } });
        suggestions.value = data;
    } catch {
        suggestions.value = [];
    }
}

function pickProduct(line: EditableLine, event: AutoCompleteOptionSelectEvent) {
    applyProduct(line, event.value as ProductLookup);
}

// --- A product line sells in the units of its card: they are what the unit picker offers, and each has its own price. ---
const lookups = ref<Record<string, ProductLookup>>({});

function remember(p: ProductLookup) {
    lookups.value[p.id] = p;
}

// A draft opened from the server has product lines without a lookup yet: fetch each product once, by its code.
const fetching = new Set<string>();
watch(
    () => lines.value.map((l) => l.productId),
    (ids) => {
        for (const id of new Set(ids)) {
            if (!id || lookups.value[id] || fetching.has(id)) continue;
            const line = lines.value.find((l) => l.productId === id);
            fetching.add(id);
            // A received invoice's line carries the seller's code, which finds nothing here.
            if (props.linkOnly) {
                void lookupProduct(id)
                    .then((p) => p && remember(p))
                    .finally(() => fetching.delete(id));
                continue;
            }
            api.get<ProductLookup[]>('/products/lookup', { params: { q: line?.productCode || undefined } })
                .then(({ data }) => data.forEach(remember))
                .catch(() => undefined)
                .finally(() => fetching.delete(id));
        }
    },
    { immediate: true }
);

/** The price a product line opens with in a unit, without VAT, as the document's direction takes it from the card. */
function cardPrice(p: ProductLookup, unitCode: string): number {
    const unit = p.units.find((u) => u.unitCode === unitCode);
    const price = props.incoming ? (unit?.purchasePrice ?? p.purchasePrice) : (unit?.salesPrice ?? p.salesPrice);
    const vatRate = props.incoming ? p.purchaseVatRate : p.salesVatRate;
    return p.priceIncludesVat ? priceExcludingVat(price, vatRate) : price;
}

/** What a line's unit picker offers: the card's units for a product line, the GİB list for free text. */
function unitOptionsOf(line: EditableLine) {
    const p = line.productId ? lookups.value[line.productId] : undefined;
    if (!p) return unitOptions.value;
    const options = p.units.map((u) => ({
        value: u.unitCode,
        label: `${unitName(u.unitCode)} (${u.unitCode})${u.multiplier !== 1 ? ` · 1 = ${u.multiplier} ${p.units[0].unitCode}` : ''}`
    }));
    // A saved line may carry a unit the card no longer has: keep it visible rather than blank.
    if (line.unitCode && !options.some((o) => o.value === line.unitCode)) {
        options.push({ value: line.unitCode, label: `${unitName(line.unitCode)} (${line.unitCode})` });
    }
    return options;
}

const priceNote = ref('');

/** A new unit brings its price from the card, unless the price was typed over the previous unit's. */
function changeUnit(line: EditableLine, previousUnit: string) {
    priceNote.value = '';
    const p = line.productId ? lookups.value[line.productId] : undefined;
    if (props.linkOnly || !props.priced || !p || !p.units.some((u) => u.unitCode === line.unitCode)) return;
    if (Math.abs(line.unitPrice - cardPrice(p, previousUnit)) < 0.005) {
        line.unitPrice = cardPrice(p, line.unitCode);
    } else {
        priceNote.value = `${line.description}: fiyat elle girildiği için birim değişince korundu.`;
    }
}

function applyProduct(line: EditableLine, p: ProductLookup) {
    remember(p);
    line.productId = p.id;
    if (props.linkOnly) return;
    line.productCode = p.sku;
    line.description = p.name;
    line.unitCode = p.unitCode || DEFAULT_UNIT_CODE;
    // A goods-only document (despatch) takes no price from the card; the invoice it is billed on does.
    if (!props.priced) return;
    const vatRate = props.incoming ? p.purchaseVatRate : p.salesVatRate;
    const price = props.incoming ? p.purchasePrice : p.salesPrice;
    line.vatRate = vatRate;
    line.unitPrice = p.priceIncludesVat ? priceExcludingVat(price, vatRate) : price;
    line.vatExemptionCode = vatRate === 0 ? (p.vatExemptionCode ?? '') : '';
    // Whatever the card says, goods sold abroad carry no VAT.
    if (props.exported) {
        line.vatRate = 0;
        line.vatExemptionCode = props.lineDefaults?.vatExemptionCode ?? '';
        line.vatExemptionReason = props.lineDefaults?.vatExemptionReason ?? '';
    }
    if (props.withholding && p.withholdingCode) {
        line.withholdingCode = p.withholdingCode;
    }
}

// --- Barcode scan: a scanner types the code and presses Enter. The line gets the product in the barcode's unit,
// and scanning the same barcode again adds one to that line's quantity. ---
const scanCode = ref('');
const scanMessage = ref('');

// The box stays enabled so it keeps the focus; codes read while one is being looked up wait their turn.
let scans = Promise.resolve();

function scan() {
    const code = scanCode.value.trim();
    if (!code) return;
    scanCode.value = '';
    scans = scans.then(() => addScanned(code));
}

async function addScanned(code: string) {
    scanMessage.value = '';
    try {
        const { data } = await api.get<ProductLookup>('/products/scan', { params: { code } });
        const same = lines.value.find((l) => l.productId === data.id && (l.unitCode || DEFAULT_UNIT_CODE) === (data.unitCode || DEFAULT_UNIT_CODE));
        if (same) {
            same.quantity = (same.quantity ?? 0) + 1;
        } else {
            // Use the empty line the form opens with, if it is still untouched.
            const last = lines.value[lines.value.length - 1];
            if (!last || last.productId || last.description) {
                addLine();
            }
            const line = lines.value[lines.value.length - 1];
            line.quantity = 1;
            applyProduct(line, data);
        }
        scanMessage.value = `${data.name} (${data.unitCode})`;
    } catch (e: any) {
        scanMessage.value = e?.response?.status === 404 ? `'${code}' barkodlu ürün bulunamadı.` : 'Barkod okunamadı.';
    }
}

// A received invoice keeps the seller's wording, so its product is searched for in a box of its own.
const typed = reactive(new Map<EditableLine, string>());

function linkProduct(line: EditableLine, value: string | ProductLookup | null) {
    if (value && typeof value === 'object') {
        remember(value);
        line.productId = value.id;
        typed.delete(line);
    } else {
        line.productId = null;
        typed.set(line, value ?? '');
    }
}

// The AutoComplete edits the description; typing over a picked product unlinks it.
function setDescription(line: EditableLine, value: string | ProductLookup | null) {
    if (value && typeof value === 'object') return;
    if (!props.linkOnly && line.productId && value !== line.description) {
        line.productId = null;
    }
    line.description = value ?? '';
}

// --- Line details dialog: exemption, withholding, note and code. ---
const detailIndex = ref<number | null>(null);
const detail = ref<EditableLine | null>(null);

function openDetail(index: number) {
    detailIndex.value = index;
    detail.value = { ...lines.value[index] };
}

function saveDetail() {
    if (detailIndex.value !== null && detail.value) {
        const d = detail.value;
        const previousUnit = lines.value[detailIndex.value].unitCode;
        if (!d.withholdingCode) d.withholdingRate = null;
        lines.value[detailIndex.value] = d;
        if (d.unitCode !== previousUnit) changeUnit(lines.value[detailIndex.value], previousUnit);
    }
    detailIndex.value = null;
}

const hasDetails = (l: EditableLine) => !!(l.vatExemptionCode || l.withholdingCode || l.note);

defineExpose({ addLine });
</script>

<template>
    <div class="flex flex-col gap-2">
        <DataTable :value="lines" size="small" class="document-lines">
            <template #empty><span class="text-muted-color">Kalem yok.</span></template>
            <Column header="Sıra" style="width: 3rem">
                <template #body="{ index }">{{ index + 1 }}</template>
            </Column>
            <Column style="width: 7.5rem">
                <template #body="{ index, data }">
                    <div class="flex">
                        <Button icon="pi pi-pencil" text rounded size="small" :severity="hasDetails(data) ? 'info' : 'secondary'"
                            v-tooltip.top="'Kalem ayrıntıları'" @click="openDetail(index)" />
                        <Button v-if="!disabled" icon="pi pi-copy" text rounded size="small" severity="secondary" v-tooltip.top="'Kopyala'"
                            @click="copyLine(index)" />
                        <Button v-if="!disabled" icon="pi pi-trash" text rounded size="small" severity="danger" v-tooltip.top="'Sil'"
                            @click="removeLine(index)" />
                    </div>
                </template>
            </Column>
            <Column header="Mal / Hizmet" style="min-width: 16rem">
                <template #body="{ data }">
                    <template v-if="linkOnly">
                        <div>{{ data.description }}</div>
                        <small v-if="data.productCode" class="text-muted-color block mb-1">Satıcı kodu {{ data.productCode }}</small>
                        <AutoComplete :modelValue="data.productId ? lookups[data.productId] : typed.get(data)" @update:modelValue="linkProduct(data, $event)"
                            :suggestions="suggestions" optionLabel="name" :delay="250" dropdown forceSelection :disabled="disabled" fluid
                            placeholder="Bizdeki ürünü seçin" :aria-label="`${data.description} için ürün`" @complete="searchProducts">
                            <template #option="{ option }">
                                <div class="flex justify-between gap-3 w-full">
                                    <span>{{ option.name }}</span>
                                    <span class="text-sm text-muted-color">{{ option.sku }}</span>
                                </div>
                            </template>
                        </AutoComplete>
                    </template>
                    <AutoComplete v-else :modelValue="data.description" @update:modelValue="setDescription(data, $event)" :suggestions="suggestions" optionLabel="name" :delay="250"
                        :disabled="disabled" placeholder="Ürün arayın ya da yazın" fluid :class="!data.description ? 'field-required' : ''"
                        @complete="searchProducts" @option-select="pickProduct(data, $event)">
                        <template #option="{ option }">
                            <div class="flex justify-between gap-3 w-full">
                                <span>{{ option.name }}</span>
                                <span class="text-sm text-muted-color">{{ option.sku }}<template v-if="priced"> · {{ money(incoming ? option.purchasePrice : option.salesPrice) }}</template></span>
                            </div>
                        </template>
                    </AutoComplete>
                    <small v-if="!linkOnly && data.productCode" class="text-muted-color">{{ data.productCode }}</small>
                </template>
            </Column>
            <Column header="Miktar" style="min-width: 6rem">
                <template #body="{ data }">
                    <InputNumber v-model="data.quantity" :minFractionDigits="0" :maxFractionDigits="4" :disabled="disabled" fluid
                        class="field-required" locale="tr-TR" />
                </template>
            </Column>
            <Column header="Birim" style="min-width: 10rem">
                <template #body="{ data }">
                    <Select :modelValue="data.unitCode" @update:modelValue="(v: string) => { const prev = data.unitCode; data.unitCode = v; changeUnit(data, prev); }"
                        :options="unitOptionsOf(data)" optionLabel="label" optionValue="value" filter :disabled="disabled" fluid />
                </template>
            </Column>
            <Column v-if="!priced && optionalPrice" header="Birim Fiyat (isteğe bağlı)" style="min-width: 11rem">
                <template #body="{ data }">
                    <InputNumber v-model="data.unitPrice" :minFractionDigits="2" :maxFractionDigits="4" :disabled="disabled" fluid locale="tr-TR" />
                </template>
            </Column>
            <Column v-if="exported" header="GTİP No" style="min-width: 10rem">
                <template #body="{ data }">
                    <InputText v-model="data.customsCode" :disabled="disabled" maxlength="20" placeholder="12 hane" fluid
                        :class="!data.customsCode ? 'field-required' : ''" />
                </template>
            </Column>
            <template v-if="priced">
                <Column header="Birim Fiyat" style="min-width: 9rem">
                    <template #body="{ data }">
                        <InputNumber v-model="data.unitPrice" :minFractionDigits="2" :maxFractionDigits="4" :disabled="disabled" fluid locale="tr-TR" />
                    </template>
                </Column>
                <Column header="İsk. %" style="min-width: 5.5rem">
                    <template #body="{ data }">
                        <InputNumber v-model="data.discountRate" :min="0" :max="100" :maxFractionDigits="2" :disabled="disabled" fluid locale="tr-TR" />
                    </template>
                </Column>
                <Column header="KDV %" style="min-width: 5.5rem">
                    <template #body="{ data }">
                        <InputNumber v-model="data.vatRate" :min="0" :max="100" :maxFractionDigits="2" :disabled="disabled" fluid locale="tr-TR"
                            :class="data.vatRate === 0 && !data.vatExemptionCode ? 'field-required' : ''" />
                    </template>
                </Column>
                <Column header="KDV Tutarı" style="width: 8rem" bodyClass="text-right">
                    <template #body="{ index }">{{ money(shown[index]?.vat) }}</template>
                </Column>
                <Column header="Satır Toplamı" style="width: 9rem" bodyClass="text-right font-semibold">
                    <template #body="{ index }">{{ money((shown[index]?.gross ?? 0) - (shown[index]?.discount ?? 0)) }}</template>
                </Column>
            </template>
        </DataTable>
        <div v-if="!disabled" class="flex flex-wrap items-center gap-3">
            <Button label="Kalem Ekle" icon="pi pi-plus" size="small" outlined @click="addLine" />
            <InputGroup class="w-80">
                <InputGroupAddon><i class="pi pi-barcode"></i></InputGroupAddon>
                <InputText v-model="scanCode" placeholder="Barkod okutun, Enter" maxlength="100" @keydown.enter.prevent="scan" />
            </InputGroup>
            <small v-if="scanMessage" class="text-muted-color">{{ scanMessage }}</small>
            <small v-if="priceNote" class="block text-muted-color">{{ priceNote }}</small>
        </div>

        <Dialog :visible="detailIndex !== null" header="Kalem Ayrıntıları" modal :style="{ width: '36rem' }" @update:visible="detailIndex = null">
            <div v-if="detail" class="grid grid-cols-2 gap-4">
                <div class="flex flex-col gap-1">
                    <label class="font-semibold">Ürün Kodu</label>
                    <InputText v-model="detail.productCode" :disabled="disabled" />
                </div>
                <div class="flex flex-col gap-1">
                    <label class="font-semibold">Birim</label>
                    <Select v-model="detail.unitCode" :options="unitOptionsOf(detail)" optionLabel="label" optionValue="value" filter :disabled="disabled" fluid />
                </div>
                <div class="flex flex-col gap-1 col-span-2">
                    <label class="font-semibold">Açıklama</label>
                    <InputText v-model="detail.description" :disabled="disabled" class="field-required" />
                </div>
                <template v-if="priced">
                    <div class="flex flex-col gap-1">
                        <label class="font-semibold">KDV İstisna Kodu</label>
                        <Select :modelValue="detail.vatExemptionCode || null" @update:modelValue="pickExemption(detail, $event)"
                            :options="exemptionOptionsFor(detail.vatExemptionCode)" overlayClass="wrap-options" optionLabel="label" optionValue="value" filter showClear
                            :disabled="disabled || detail.vatRate !== 0" :class="detail.vatRate === 0 ? 'field-required' : ''"
                            placeholder="Seçin (ör. 301)" fluid />
                        <small class="text-muted-color">Yalnızca KDV oranı 0 olan kalemde.</small>
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="font-semibold">İstisna Açıklaması</label>
                        <InputText v-model="detail.vatExemptionReason" :disabled="disabled || detail.vatRate !== 0" maxlength="250" />
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="font-semibold">Tevkifat Kodu</label>
                        <Select :modelValue="detail.withholdingCode || null" @update:modelValue="pickWithholding(detail, $event)"
                            :options="withholdingOptionsFor(detail.withholdingCode)" overlayClass="wrap-options" optionLabel="label" optionValue="value" filter showClear
                            :disabled="disabled || !withholding" placeholder="Seçin (ör. 602)" fluid />
                        <small v-if="!withholding" class="text-muted-color">Yalnızca tevkifatlı faturada.</small>
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="font-semibold">Tevkifat Oranı (%)</label>
                        <InputNumber v-model="detail.withholdingRate" :min="0" :max="100" :disabled="disabled || !detail.withholdingCode" fluid
                            :class="detail.withholdingCode ? 'field-required' : ''" />
                    </div>
                </template>
                <div class="flex flex-col gap-1 col-span-2">
                    <label class="font-semibold">Kalem Notu</label>
                    <Textarea v-model="detail.note" rows="2" maxlength="500" :disabled="disabled" />
                </div>
            </div>
            <template #footer>
                <Button label="Vazgeç" text severity="secondary" @click="detailIndex = null" />
                <Button v-if="!disabled" label="Uygula" icon="pi pi-check" @click="saveDetail" />
            </template>
        </Dialog>
    </div>
</template>
