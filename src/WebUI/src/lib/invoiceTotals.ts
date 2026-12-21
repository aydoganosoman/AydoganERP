/**
 * Invoice amounts as Finance's Invoice and InvoiceLine compute them, so a draft shows on screen what the server will
 * store: every amount is rounded on the line, the invoice-level discount is shared out over the lines in proportion to
 * what each comes to after its own discount (the cent left over goes to the largest line), and each line's VAT is
 * taken on what is left. Totals are sums of the lines.
 */

import { DEFAULT_UNIT_CODE } from '@/lib/useUnitCodes';

export const DiscountType = { Percentage: 0, Amount: 1 } as const;
export type DiscountTypeValue = (typeof DiscountType)[keyof typeof DiscountType];
export interface LineDiscount {
    type: DiscountTypeValue;
    value: number;
}

/** One editable invoice line, as the Finance line input takes it. */
export interface EditableLine {
    productId: string | null;
    productCode: string;
    barcode: string;
    description: string;
    unitCode: string;
    quantity: number;
    unitPrice: number;
    discountRate: number;
    discounts: LineDiscount[];
    vatRate: number;
    vatExemptionCode: string;
    vatExemptionReason: string;
    withholdingCode: string;
    withholdingRate: number | null;
    note: string;
    /** The GTİP number; only an export invoice declares it. */
    customsCode?: string;
}

export function newLine(): EditableLine {
    return {
        productId: null,
        productCode: '',
        barcode: '',
        description: '',
        unitCode: DEFAULT_UNIT_CODE,
        quantity: 1,
        unitPrice: 0,
        discountRate: 0,
        discounts: [],
        vatRate: 20,
        vatExemptionCode: '',
        vatExemptionReason: '',
        withholdingCode: '',
        withholdingRate: null,
        note: '',
        customsCode: ''
    };
}

export interface TotalsLine {
    quantity: number | null;
    unitPrice: number | null;
    discountRate?: number | null;
    discounts?: LineDiscount[] | null;
    vatRate: number | null;
    withholdingCode?: string | null;
    withholdingRate?: number | null;
}

export interface LineAmounts {
    gross: number;
    discount: number;
    invoiceDiscountShare: number;
    net: number;
    vat: number;
    withholding: number;
    total: number;
}

export interface VatGroup {
    rate: number;
    base: number;
    vat: number;
}

export interface InvoiceTotals {
    lines: LineAmounts[];
    subTotal: number;
    lineDiscountTotal: number;
    invoiceDiscount: number;
    discountTotal: number;
    vatTotal: number;
    vatGroups: VatGroup[];
    withholdingTotal: number;
    total: number;
    rounding: number;
    payableTotal: number;
}

export interface InvoiceDiscount {
    /** A rate of the lines' discounted total; when set the amount is computed from it. */
    rate?: number | null;
    amount?: number | null;
    rounding?: number | null;
}

/** Two decimals, halves away from zero, as Math.Round(value, 2, MidpointRounding.AwayFromZero). */
export function round2(value: number): number {
    const sign = value < 0 ? -1 : 1;
    // Binary floats put 2.675 just under the half; eight decimals bring it back to what the decimal is.
    return (sign * Math.round(Number((Math.abs(value) * 100).toFixed(8)))) / 100;
}

function lineBase(line: TotalsLine) {
    const gross = round2((line.quantity ?? 0) * (line.unitPrice ?? 0));
    const steps: LineDiscount[] =
        line.discounts && line.discounts.length > 0
            ? line.discounts
            : line.discountRate && line.discountRate > 0
              ? [{ type: DiscountType.Percentage, value: line.discountRate }]
              : [];

    let remaining = gross;
    let totalDiscount = 0;
    for (const step of steps) {
        const stepAmt = step.type === DiscountType.Percentage ? round2((remaining * step.value) / 100) : round2(step.value);
        totalDiscount = round2(totalDiscount + stepAmt);
        remaining = round2(remaining - stepAmt);
    }

    const discount = Math.max(0, Math.min(totalDiscount, gross));
    return { gross, discount, discounted: round2(gross - discount) };
}

export function formatDiscounts(discounts: LineDiscount[] | undefined, fallbackRate?: number): string {
    const steps =
        discounts && discounts.length > 0
            ? discounts.filter((d) => d.value > 0)
            : fallbackRate && fallbackRate > 0
              ? [{ type: DiscountType.Percentage, value: fallbackRate }]
              : [];
    if (steps.length === 0) return '';
    const hasAmount = steps.some((s) => s.type === DiscountType.Amount);
    return steps.map((s) => (s.type === DiscountType.Amount ? `${s.value}₺` : hasAmount ? `${s.value}%` : `${s.value}`)).join('+');
}

export function parseDiscountsExpression(input: string): LineDiscount[] {
    if (!input) return [];
    const result: LineDiscount[] = [];
    for (const raw of input.split('+')) {
        const token = raw.trim().replace(/,/g, '.');
        if (!token) continue;

        const isAmount = /(?:₺|tl)$/i.test(token);
        const numPart = (isAmount ? token.replace(/(?:₺|tl)$/i, '') : token.replace(/%$/, '')).trim();
        if (!/^(?:\d+(?:\.\d*)?|\.\d+)$/.test(numPart)) continue;

        const num = Number(numPart);
        if (!Number.isFinite(num) || num <= 0) continue;

        if (isAmount) {
            result.push({ type: DiscountType.Amount, value: num });
        } else {
            result.push({ type: DiscountType.Percentage, value: Math.min(100, num) });
        }
    }
    return result;
}

export function effectiveDiscountRate(gross: number, discount: number, discounts?: LineDiscount[]): number {
    if (discounts && discounts.length === 1 && discounts[0].type === DiscountType.Percentage) {
        return discounts[0].value;
    }
    return gross > 0 ? round2((discount / gross) * 100) : 0;
}

function lineAmounts(line: TotalsLine, share: number): LineAmounts {
    const { gross, discount } = lineBase(line);
    const net = round2(gross - discount - share);
    const vat = round2((net * (line.vatRate ?? 0)) / 100);
    const withholding = line.withholdingCode && line.withholdingRate ? round2((vat * line.withholdingRate) / 100) : 0;
    return { gross, discount, invoiceDiscountShare: share, net, vat, withholding, total: round2(net + vat) };
}

export function computeInvoiceTotals(lines: TotalsLine[], discount: InvoiceDiscount = {}): InvoiceTotals {
    const bases = lines.map(lineBase);
    const base = round2(bases.reduce((s, b) => s + b.discounted, 0));
    let invoiceDiscount = discount.rate && discount.rate > 0 ? round2((base * discount.rate) / 100) : round2(discount.amount ?? 0);
    // The server refuses more; here it is capped so the screen stays readable while typing.
    invoiceDiscount = Math.max(0, Math.min(invoiceDiscount, base));

    const shares = bases.map(() => 0);
    if (invoiceDiscount > 0 && base > 0) {
        let largest = 0;
        bases.forEach((b, i) => {
            if (b.discounted > bases[largest].discounted) largest = i;
        });
        let shared = 0;
        bases.forEach((b, i) => {
            if (i === largest) return;
            shares[i] = round2((invoiceDiscount * b.discounted) / base);
            shared = round2(shared + shares[i]);
        });
        shares[largest] = round2(invoiceDiscount - shared);
    }

    const amounts = lines.map((l, i) => lineAmounts(l, shares[i]));
    const sum = (pick: (a: LineAmounts) => number) => round2(amounts.reduce((s, a) => s + pick(a), 0));

    const groups = new Map<number, VatGroup>();
    lines.forEach((l, i) => {
        const rate = l.vatRate ?? 0;
        const group = groups.get(rate) ?? { rate, base: 0, vat: 0 };
        group.base = round2(group.base + amounts[i].net);
        group.vat = round2(group.vat + amounts[i].vat);
        groups.set(rate, group);
    });

    const total = sum((a) => a.total);
    const withholdingTotal = sum((a) => a.withholding);
    const rounding = round2(discount.rounding ?? 0);
    return {
        lines: amounts,
        subTotal: sum((a) => a.gross),
        lineDiscountTotal: sum((a) => a.discount),
        invoiceDiscount: lines.length ? sum((a) => a.invoiceDiscountShare) : 0,
        discountTotal: sum((a) => a.discount + a.invoiceDiscountShare),
        vatTotal: sum((a) => a.vat),
        vatGroups: [...groups.values()].sort((a, b) => b.rate - a.rate),
        withholdingTotal,
        total,
        rounding,
        payableTotal: round2(total - withholdingTotal + rounding)
    };
}

/** A price that includes VAT, as the net price an invoice line takes. */
export function priceExcludingVat(price: number, vatRate: number): number {
    return Math.round((price / (1 + vatRate / 100)) * 10000) / 10000;
}

/** GİB payment means codes (UN/EDIFACT 4461) offered on invoices. */
export const paymentMeansOptions = [
    { value: '1', label: 'Belirtilmemiş (1)' },
    { value: '10', label: 'Nakit (10)' },
    { value: '20', label: 'Çek (20)' },
    { value: '42', label: 'Havale / EFT (42)' },
    { value: '48', label: 'Kredi kartı / banka kartı (48)' },
    { value: '49', label: 'Otomatik ödeme (49)' },
    { value: '60', label: 'Senet (60)' },
    { value: '97', label: 'Hesaptan mahsup (97)' },
    { value: 'ZZZ', label: 'Diğer (ZZZ)' }
];

/** The totals of a saved invoice as the server computed them, shaped like computeInvoiceTotals' result. */
export function totalsFromServer(invoice: any): InvoiceTotals {
    const lines: LineAmounts[] = (invoice.lines ?? []).map((l: any) => ({
        gross: l.grossAmount,
        discount: l.discountAmount,
        invoiceDiscountShare: l.invoiceDiscountShare ?? 0,
        net: l.netAmount,
        vat: l.vatAmount,
        withholding: l.withholdingAmount,
        total: l.lineTotal
    }));
    const groups = new Map<number, VatGroup>();
    (invoice.lines ?? []).forEach((l: any) => {
        const group = groups.get(l.vatRate) ?? { rate: l.vatRate, base: 0, vat: 0 };
        group.base = round2(group.base + l.netAmount);
        group.vat = round2(group.vat + l.vatAmount);
        groups.set(l.vatRate, group);
    });
    const invoiceDiscount = invoice.invoiceDiscountAmount ?? 0;
    return {
        lines,
        subTotal: invoice.subTotal,
        lineDiscountTotal: round2(invoice.discountTotal - (lines.length ? invoiceDiscount : 0)),
        invoiceDiscount: lines.length ? invoiceDiscount : 0,
        discountTotal: invoice.discountTotal,
        vatTotal: invoice.vatTotal,
        vatGroups: [...groups.values()].sort((a, b) => b.rate - a.rate),
        withholdingTotal: invoice.withholdingTotal,
        total: invoice.total,
        rounding: invoice.roundingAmount ?? 0,
        payableTotal: invoice.payableTotal
    };
}
