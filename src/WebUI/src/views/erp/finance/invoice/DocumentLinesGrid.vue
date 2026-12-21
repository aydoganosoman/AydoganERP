<script setup lang="ts">
import { computed, nextTick, reactive, ref, watch } from 'vue';
import type { AutoCompleteCompleteEvent, AutoCompleteOptionSelectEvent } from 'primevue/autocomplete';
import api from '@/lib/axios';
import { lookupProduct, type ProductLookup } from '@/lib/products';
import { DEFAULT_UNIT_CODE, useUnitCodes } from '@/lib/useUnitCodes';
import { useVatExemptionCodes, useWithholdingCodes } from '@/lib/useTaxCodes';
import {
    computeInvoiceTotals,
    DiscountType,
    effectiveDiscountRate,
    formatDiscounts,
    newLine,
    parseDiscountsExpression,
    priceExcludingVat,
    round2,
    type EditableLine,
    type LineAmounts,
    type LineDiscount
} from '@/lib/invoiceTotals';
import ColumnSettingsButton from '@/components/list/ColumnSettingsButton.vue';
import { useTableColumns, type TableColumnDef } from '@/composables/useTableColumns';
import ProductPickerDialog from './ProductPickerDialog.vue';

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
    const src = lines.value[index];
    lines.value.splice(index + 1, 0, {
        ...src,
        discounts: (src.discounts ?? []).map((d) => ({ ...d }))
    });
}

function removeLine(index: number) {
    lines.value.splice(index, 1);
}

const defaultColumns = computed<TableColumnDef[]>(() => {
    const cols: TableColumnDef[] = [
        { key: 'productCode', defaultLabel: 'Stok Kodu', defaultVisible: true },
        { key: 'barcode', defaultLabel: 'Barkod', defaultVisible: true },
        { key: 'description', defaultLabel: 'Mal / Hizmet', defaultVisible: true, locked: true },
        { key: 'quantity', defaultLabel: 'Miktar', defaultVisible: true, locked: true },
        { key: 'unitCode', defaultLabel: 'Birim', defaultVisible: true }
    ];
    if (!props.priced && props.optionalPrice) {
        cols.push({ key: 'optionalPrice', defaultLabel: 'Birim Fiyat', defaultVisible: true });
    }
    if (props.exported) {
        cols.push({ key: 'customsCode', defaultLabel: 'GTİP No', defaultVisible: true, locked: true });
    }
    if (props.priced) {
        cols.push(
            { key: 'unitPrice', defaultLabel: 'Birim Fiyat', defaultVisible: true },
            { key: 'discount', defaultLabel: 'İskonto', defaultVisible: true },
            { key: 'vatRate', defaultLabel: 'KDV %', defaultVisible: true },
            { key: 'vatAmount', defaultLabel: 'KDV Tutarı', defaultVisible: true },
            { key: 'lineTotal', defaultLabel: 'Satır Toplamı', defaultVisible: true }
        );
    }
    return cols;
});

const { columns, visibleColumns, isVisible, saving: savingColumns, hasCustomizations, saveColumns, resetColumns } = useTableColumns(
    props.priced ? 'finance.invoice-lines' : 'finance.despatch-lines',
    defaultColumns
);

const columnStyleMap: Record<string, string> = {
    productCode: 'min-width: 8rem; width: 9rem',
    barcode: 'min-width: 10rem; width: 11rem',
    description: 'min-width: 16rem',
    quantity: 'min-width: 6rem',
    unitCode: 'min-width: 10rem',
    optionalPrice: 'min-width: 11rem',
    customsCode: 'min-width: 10rem',
    unitPrice: 'min-width: 9rem',
    discount: 'min-width: 9.5rem',
    vatRate: 'min-width: 5.5rem',
    vatAmount: 'width: 8rem',
    lineTotal: 'width: 9rem'
};

function columnBodyClass(key: string): string | undefined {
    if (key === 'vatAmount') return 'text-right';
    if (key === 'lineTotal') return 'text-right font-semibold';
    return undefined;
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
    line.barcode = p.barcode ?? p.barcodes?.[0]?.value ?? '';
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
            if (!same.barcode) same.barcode = data.barcode ?? code;
        } else {
            // Use the empty line the form opens with, if it is still untouched.
            const last = lines.value[lines.value.length - 1];
            if (!last || last.productId || last.description) {
                addLine();
            }
            const line = lines.value[lines.value.length - 1];
            line.quantity = 1;
            applyProduct(line, data);
            line.barcode = data.barcode ?? code;
        }
        scanMessage.value = `${data.name} (${data.unitCode})`;
    } catch (e: any) {
        scanMessage.value = e?.response?.status === 404 ? `'${code}' barkodlu ürün bulunamadı.` : 'Barkod okunamadı.';
    }
}

function barcodeOptionsOf(line: EditableLine) {
    const p = line.productId ? lookups.value[line.productId] : undefined;
    if (!p) return [];
    return (p.barcodes ?? []).map((b) => ({
        value: b.value,
        label: `${b.value} (${unitName(b.unitCode)})`,
        unitCode: b.unitCode
    }));
}

function changeBarcode(line: EditableLine, value: string | null) {
    const next = value ?? '';
    line.barcode = next;
    const match = barcodeOptionsOf(line).find((o) => o.value === next);
    if (match && match.unitCode && match.unitCode !== line.unitCode) {
        const prevUnit = line.unitCode;
        line.unitCode = match.unitCode;
        changeUnit(line, prevUnit);
    }
}

// --- Multi-discount (cascading percentage / amount steps) ---
const editingDiscountLine = ref<EditableLine | null>(null);
const editingDiscountText = ref('');

function applyDiscounts(line: EditableLine, steps: LineDiscount[]) {
    const clean = steps
        .filter((s) => Number.isFinite(s.value) && s.value > 0)
        .map((s) => ({
            type: s.type,
            value: s.type === DiscountType.Percentage ? Math.min(100, s.value) : s.value
        }));
    line.discounts = clean;
    const gross = round2((line.quantity ?? 0) * (line.unitPrice ?? 0));
    const amt = computeInvoiceTotals([{ ...line, discounts: clean, discountRate: 0 }]).lines[0]?.discount ?? 0;
    line.discountRate = effectiveDiscountRate(gross, amt, clean);
}

function startDiscountEdit(line: EditableLine) {
    editingDiscountLine.value = line;
    editingDiscountText.value = formatDiscounts(line.discounts, line.discountRate);
}

function onDiscountTextInput(line: EditableLine, value: string | undefined) {
    const text = value ?? '';
    editingDiscountText.value = text;
    applyDiscounts(line, parseDiscountsExpression(text));
}

function commitDiscountEdit(line: EditableLine) {
    if (editingDiscountLine.value === line) {
        applyDiscounts(line, parseDiscountsExpression(editingDiscountText.value));
        editingDiscountLine.value = null;
    }
}

const discountPopover = ref();
const popoverLine = ref<EditableLine | null>(null);
const popoverSteps = ref<LineDiscount[]>([]);
const discountTypeOptions = [
    { label: '%', value: DiscountType.Percentage },
    { label: '₺', value: DiscountType.Amount }
];

async function openDiscountPopover(event: Event, line: EditableLine) {
    const switching = popoverLine.value !== null && popoverLine.value !== line;
    popoverLine.value = line;
    const current =
        line.discounts && line.discounts.length > 0
            ? line.discounts.map((d) => ({ ...d }))
            : line.discountRate > 0
              ? [{ type: DiscountType.Percentage, value: line.discountRate }]
              : [];
    popoverSteps.value = current.length ? current : [{ type: DiscountType.Percentage, value: 0 }];
    if (switching) {
        discountPopover.value?.hide();
        await nextTick();
        discountPopover.value?.show(event);
    } else {
        discountPopover.value?.toggle(event);
    }
}

function syncPopoverDiscounts() {
    if (!popoverLine.value) return;
    applyDiscounts(popoverLine.value, popoverSteps.value);
    if (editingDiscountLine.value === popoverLine.value) {
        editingDiscountText.value = formatDiscounts(popoverLine.value.discounts, popoverLine.value.discountRate);
    }
}

function addDiscountStep() {
    popoverSteps.value.push({ type: DiscountType.Percentage, value: 0 });
}

function removeDiscountStep(idx: number) {
    popoverSteps.value.splice(idx, 1);
    syncPopoverDiscounts();
}

function clearDiscountSteps() {
    popoverSteps.value = [];
    syncPopoverDiscounts();
}

// --- Product picker dialog ---
const pickerOpen = ref(false);

function addPickedProducts(picked: ProductLookup[]) {
    for (const p of picked) {
        const last = lines.value[lines.value.length - 1];
        if (!last || last.productId || last.description) {
            addLine();
        }
        const line = lines.value[lines.value.length - 1];
        applyProduct(line, p);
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
    const src = lines.value[index];
    detail.value = {
        ...src,
        discounts: (src.discounts ?? []).map((d) => ({ ...d }))
    };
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
        <div class="flex flex-wrap items-center justify-between gap-2">
            <div class="flex flex-wrap items-center gap-2">
                <Button
                    v-if="!disabled && !linkOnly"
                    label="Stok Listesinden Ekle"
                    icon="pi pi-search"
                    size="small"
                    outlined
                    @click="pickerOpen = true"
                />
            </div>
            <ColumnSettingsButton
                :columns="columns"
                :saving="savingColumns"
                :hasCustomizations="hasCustomizations"
                @save="saveColumns"
                @reset="resetColumns"
            />
        </div>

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
            <Column
                v-for="col in visibleColumns"
                :key="col.key"
                :header="col.label"
                :style="columnStyleMap[col.key]"
                :bodyClass="columnBodyClass(col.key)"
            >
                <template #body="{ index, data }">
                    <template v-if="col.key === 'productCode'">
                        <InputText v-model="data.productCode" :disabled="disabled || linkOnly" maxlength="50" fluid />
                    </template>

                    <template v-else-if="col.key === 'barcode'">
                        <Select
                            v-if="!disabled && !linkOnly && data.productId && (lookups[data.productId]?.barcodes?.length ?? 0) > 1"
                            :modelValue="data.barcode"
                            :options="barcodeOptionsOf(data)"
                            optionLabel="label"
                            optionValue="value"
                            editable
                            showClear
                            fluid
                            @update:modelValue="changeBarcode(data, $event)"
                        />
                        <InputText v-else v-model="data.barcode" :disabled="disabled || linkOnly" maxlength="100" fluid />
                    </template>

                    <template v-else-if="col.key === 'description'">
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
                        <template v-else>
                            <AutoComplete :modelValue="data.description" @update:modelValue="setDescription(data, $event)" :suggestions="suggestions" optionLabel="name" :delay="250"
                                :disabled="disabled" placeholder="Ürün arayın ya da yazın" fluid :class="!data.description ? 'field-required' : ''"
                                @complete="searchProducts" @option-select="pickProduct(data, $event)">
                                <template #option="{ option }">
                                    <div class="flex justify-between gap-3 w-full">
                                        <span>{{ option.name }}</span>
                                        <span class="text-sm text-muted-color">{{ option.sku }}<template v-if="priced"> · {{ money(incoming ? option.purchasePrice : option.salesPrice) }}</template></span>
                                    </div>
                                </template>
                            </AutoComplete>
                            <small v-if="data.productCode && !isVisible('productCode')" class="text-muted-color">{{ data.productCode }}</small>
                        </template>
                    </template>

                    <template v-else-if="col.key === 'quantity'">
                        <InputNumber v-model="data.quantity" :minFractionDigits="0" :maxFractionDigits="4" :disabled="disabled" fluid
                            class="field-required" locale="tr-TR" />
                    </template>

                    <template v-else-if="col.key === 'unitCode'">
                        <Select :modelValue="data.unitCode" @update:modelValue="(v: string) => { const prev = data.unitCode; data.unitCode = v; changeUnit(data, prev); }"
                            :options="unitOptionsOf(data)" optionLabel="label" optionValue="value" filter :disabled="disabled" fluid />
                    </template>

                    <template v-else-if="col.key === 'optionalPrice'">
                        <InputNumber v-model="data.unitPrice" :minFractionDigits="2" :maxFractionDigits="4" :disabled="disabled" fluid locale="tr-TR" />
                    </template>

                    <template v-else-if="col.key === 'customsCode'">
                        <InputText v-model="data.customsCode" :disabled="disabled" maxlength="20" placeholder="12 hane" fluid
                            :class="!data.customsCode ? 'field-required' : ''" />
                    </template>

                    <template v-else-if="col.key === 'unitPrice'">
                        <InputNumber v-model="data.unitPrice" :minFractionDigits="2" :maxFractionDigits="4" :disabled="disabled" fluid locale="tr-TR" />
                    </template>

                    <template v-else-if="col.key === 'discount'">
                        <div class="flex flex-col gap-0.5">
                            <InputGroup v-if="!disabled">
                                <InputText
                                    :modelValue="editingDiscountLine === data ? editingDiscountText : formatDiscounts(data.discounts, data.discountRate)"
                                    placeholder="Örn. 5+3 veya 50₺"
                                    fluid
                                    @focus="startDiscountEdit(data)"
                                    @update:modelValue="onDiscountTextInput(data, $event)"
                                    @blur="commitDiscountEdit(data)"
                                    @keydown.enter.prevent="($event.target as HTMLInputElement)?.blur()"
                                />
                                <Button
                                    icon="pi pi-sliders-h"
                                    severity="secondary"
                                    outlined
                                    v-tooltip.top="'İskonto adımları (% / Tutar)'"
                                    aria-label="İskonto adımları"
                                    @click="openDiscountPopover($event, data)"
                                />
                            </InputGroup>
                            <InputText
                                v-else
                                :modelValue="formatDiscounts(data.discounts, data.discountRate)"
                                disabled
                                fluid
                            />
                            <small v-if="(shown[index]?.discount ?? 0) > 0" class="text-muted-color">-{{ money(shown[index].discount) }}</small>
                        </div>
                    </template>

                    <template v-else-if="col.key === 'vatRate'">
                        <InputNumber v-model="data.vatRate" :min="0" :max="100" :maxFractionDigits="2" :disabled="disabled" fluid locale="tr-TR"
                            :class="data.vatRate === 0 && !data.vatExemptionCode ? 'field-required' : ''" />
                    </template>

                    <template v-else-if="col.key === 'vatAmount'">
                        {{ money(shown[index]?.vat) }}
                    </template>

                    <template v-else-if="col.key === 'lineTotal'">
                        {{ money((shown[index]?.gross ?? 0) - (shown[index]?.discount ?? 0)) }}
                    </template>
                </template>
            </Column>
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
                    <InputText v-model="detail.productCode" :disabled="disabled || linkOnly" maxlength="50" />
                </div>
                <div class="flex flex-col gap-1">
                    <label class="font-semibold">Barkod</label>
                    <InputText v-model="detail.barcode" :disabled="disabled || linkOnly" maxlength="100" />
                </div>
                <div class="flex flex-col gap-1 col-span-2">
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

        <Popover ref="discountPopover">
            <div class="flex flex-col gap-3 w-80">
                <div>
                    <div class="font-semibold text-sm">İskonto Adımları</div>
                    <small class="text-muted-color">Adımlar sırayla kalan tutar üzerinden düşülür.</small>
                </div>

                <div v-if="popoverSteps.length === 0" class="text-sm text-muted-color py-1">İskonto adımı yok.</div>

                <div v-for="(step, idx) in popoverSteps" :key="idx" class="flex items-center gap-2">
                    <span class="text-xs text-muted-color w-4">{{ idx + 1 }}.</span>
                    <SelectButton
                        :modelValue="step.type"
                        :options="discountTypeOptions"
                        optionLabel="label"
                        optionValue="value"
                        :allowEmpty="false"
                        size="small"
                        @update:modelValue="(v: 0 | 1) => { step.type = v; if (v === 0 && step.value > 100) step.value = 100; syncPopoverDiscounts(); }"
                    />
                    <InputNumber
                        :modelValue="step.value"
                        :min="0"
                        :max="step.type === 0 ? 100 : undefined"
                        :maxFractionDigits="2"
                        locale="tr-TR"
                        size="small"
                        fluid
                        @update:modelValue="(v: number | null) => { step.value = v ?? 0; syncPopoverDiscounts(); }"
                    />
                    <Button icon="pi pi-trash" text rounded size="small" severity="danger" aria-label="Adımı sil" @click="removeDiscountStep(idx)" />
                </div>

                <div class="flex items-center justify-between gap-2 pt-1 border-t border-surface">
                    <Button label="Adım Ekle" icon="pi pi-plus" size="small" outlined @click="addDiscountStep" />
                    <Button v-if="popoverSteps.length > 0" label="Temizle" size="small" text severity="secondary" @click="clearDiscountSteps" />
                </div>
            </div>
        </Popover>

        <ProductPickerDialog v-model:visible="pickerOpen" :incoming="incoming" :priced="priced" @select="addPickedProducts" />
    </div>
</template>
