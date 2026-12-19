/** Product labels as a printable HTML page, sized in millimetres. */

export interface LabelItem {
    key: string;
    name: string;
    sku: string;
    barcode: { value: string; symbology: number } | null;
    /** The price the shopper pays, VAT included. */
    price: number;
    currency: string;
}

export type LabelKind = 'barcode' | 'shelf';

/** A thermal printer takes one label per page; a sheet holds rows and columns of them on A4. */
export interface LabelSize {
    value: string;
    label: string;
    width: number;
    height: number;
    sheet?: { columns: number; rows: number };
}

export const labelSizes: LabelSize[] = [
    { value: '40x25', label: 'Termal 40 × 25 mm', width: 40, height: 25 },
    { value: '50x30', label: 'Termal 50 × 30 mm', width: 50, height: 30 },
    { value: '60x40', label: 'Termal 60 × 40 mm', width: 60, height: 40 },
    { value: 'a4-3x8', label: 'A4 etiket kâğıdı 3 × 8 (70 × 37 mm)', width: 70, height: 37, sheet: { columns: 3, rows: 8 } }
];

/** Below this height (mm) a shelf label has room for the name and price only. */
export const MIN_SHELF_HEIGHT_FOR_CODE = 30;

export function priceWithVat(price: number, vatRate: number, included: boolean) {
    return included ? price : Math.round(price * (100 + vatRate)) / 100;
}

const escapeHtml = (text: string) => text.replace(/[&<>"]/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c]!);

function money(value: number, currency: string) {
    return new Intl.NumberFormat('tr-TR', { style: 'currency', currency }).format(value);
}

/** The page to print: each item repeated as often as asked. `svgs` holds the drawn barcode of each value. */
export function labelPage(items: LabelItem[], quantities: Record<string, number>, kind: LabelKind, size: LabelSize, svgs: Record<string, string>) {
    const labels = items.flatMap((item) => {
        const svg = item.barcode ? svgs[item.barcode.value] : undefined;
        // A barcode label without a barcode says nothing; a shelf label still has its name and price.
        if (kind === 'barcode' && !svg) return [];
        const price = kind === 'shelf' ? `<div class="price">${escapeHtml(money(item.price, item.currency))}</div><div class="vat">KDV dahil · ${escapeHtml(item.sku)}</div>` : '';
        const html = `<div class="label ${kind}"><div class="name">${escapeHtml(item.name)}</div>${price}${svg && (kind === 'barcode' || size.height >= MIN_SHELF_HEIGHT_FOR_CODE) ? `<div class="code">${svg}</div>` : ''}</div>`;
        return Array<string>(Math.max(0, Math.floor(quantities[item.key] ?? 0))).fill(html);
    });

    const { width, height, sheet } = size;
    const perPage = sheet ? sheet.columns * sheet.rows : 1;
    const pages: string[] = [];
    for (let i = 0; i < labels.length; i += perPage) pages.push(`<div class="page">${labels.slice(i, i + perPage).join('')}</div>`);

    const page = sheet ? { width: 210, height: 297 } : { width, height };
    const grid = sheet ? `display:grid;grid-template-columns:repeat(${sheet.columns},${width}mm);grid-auto-rows:${height}mm;align-content:start;justify-content:center;` : '';
    const nameSize = Math.min(3.2, height * 0.11);

    return `<!doctype html><html lang="tr"><head><meta charset="utf-8"><title>Etiket</title><style>
@page { size: ${page.width}mm ${page.height}mm; margin: 0; }
* { box-sizing: border-box; margin: 0; padding: 0; }
html, body { background: #fff; color: #000; font-family: Arial, sans-serif; }
.page { width: ${page.width}mm; height: ${page.height - 0.2}mm; overflow: hidden; break-after: page; ${grid} }
.page:last-child { break-after: auto; }
.label { width: ${width}mm; height: ${height}mm; padding: 1.5mm; overflow: hidden; display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 0.5mm; text-align: center; }
.name { font-size: ${nameSize}mm; line-height: 1.15; max-height: 2.3em; overflow: hidden; flex: none; }
.price { font-size: ${height * 0.22}mm; font-weight: bold; line-height: 1; flex: none; }
.vat { font-size: ${nameSize * 0.75}mm; flex: none; }
.code { flex: 1; min-height: 0; width: 100%; display: flex; justify-content: center; }
.code svg { width: 100%; height: 100%; }
@media screen { body { background: #d4d4d4; } .page { background: #fff; margin: 2mm auto; outline: 1px solid #888; } }
</style></head><body>${pages.join('')}</body></html>`;
}
