import api from '@/lib/axios';

/** Barcode kinds the card can hold; the numbers are the API's BarcodeSymbology. */
export const barcodeSymbologies = [
    { value: 0, label: 'Diğer / elle girilen', api: null },
    { value: 1, label: 'EAN-13', api: 'Ean13' },
    { value: 2, label: 'EAN-8', api: 'Ean8' },
    { value: 3, label: 'UPC-A', api: 'UpcA' },
    { value: 4, label: 'Code 128', api: 'Code128' },
    { value: 5, label: 'Code 39', api: 'Code39' },
    { value: 6, label: 'ITF-14', api: 'Itf14' },
    { value: 7, label: 'QR Kod', api: 'QrCode' },
    { value: 8, label: 'Data Matrix', api: 'DataMatrix' }
];

// The numeric kinds a barcode's length points at.
const kindsByLength: Record<number, number> = { 8: 2, 12: 3, 13: 1, 14: 6 };

/**
 * A value left as "Diğer" is not validated. When it looks like a GS1 number, says which kind it would be and whether its
 * check digit holds; null for any other value.
 */
export function gs1Hint(value: string): { symbology: number; label: string; valid: boolean } | null {
    const digits = value.trim();
    const symbology = /^\d+$/.test(digits) ? kindsByLength[digits.length] : undefined;
    if (symbology === undefined) return null;
    // Weights 3, 1, 3, 1... from the digit left of the check digit.
    const sum = [...digits.slice(0, -1)].reverse().reduce((total, d, i) => total + Number(d) * (i % 2 === 0 ? 3 : 1), 0);
    const label = barcodeSymbologies.find((s) => s.value === symbology)!.label;
    return { symbology, label, valid: (10 - (sum % 10)) % 10 === Number(digits.at(-1)) };
}

/** A further unit of a product; the base unit is the card's own unitCode and prices. */
export interface ProductUnit {
    id: string;
    unitCode: string;
    /** How many base units one of this unit holds. */
    multiplier: number;
    salesPrice: number;
    purchasePrice: number;
}

/** A barcode of the base unit (unitId null) or of a further unit. */
export interface ProductBarcode {
    id: string;
    unitId: string | null;
    value: string;
    symbology: number;
    isPrimary: boolean;
}

export interface Product {
    id: string;
    name: string;
    name2: string | null;
    sku: string;
    description: string | null;
    barcode: string | null;
    unitCode: string;
    productType: number;
    categoryId: string | null;
    brand: string | null;
    gtip: string | null;
    purchasePrice: number;
    salesPrice: number;
    currency: number;
    priceIncludesVat: boolean;
    purchaseVatRate: number;
    salesVatRate: number;
    vatExemptionCode: string | null;
    withholdingCode: string | null;
    trackSerial: boolean;
    trackLot: boolean;
    stockQuantity: number;
    isActive: boolean;
    units: ProductUnit[];
    barcodes: ProductBarcode[];
}

/** One row of GET /products/lookup, for invoice and despatch line pickers. */
/** One unit a product is sold in, as a line's unit picker offers it; the base unit has multiplier 1. */
export interface ProductUnitLookup {
    unitCode: string;
    multiplier: number;
    salesPrice: number;
    purchasePrice: number;
}

/** One barcode of a product in lookup results, resolved to its unit code. */
export interface ProductBarcodeLookup {
    value: string;
    unitCode: string;
    isPrimary: boolean;
}

export interface ProductLookup {
    id: string;
    sku: string;
    name: string;
    barcode: string | null;
    unitCode: string;
    salesPrice: number;
    priceIncludesVat: boolean;
    salesVatRate: number;
    purchasePrice: number;
    purchaseVatRate: number;
    vatExemptionCode: string | null;
    withholdingCode: string | null;
    currency: number;
    stockQuantity: number;
    units: ProductUnitLookup[];
    barcodes: ProductBarcodeLookup[];
}

/** Converts a full Product (from GET /products or POST /products) into a ProductLookup. */
export function productToLookup(p: Product): ProductLookup {
    const extraUnits = p.units ?? [];
    const unitCodeById = new Map(extraUnits.map((u) => [u.id, u.unitCode]));
    return {
        id: p.id,
        sku: p.sku,
        name: p.name,
        barcode: p.barcode,
        unitCode: p.unitCode,
        salesPrice: p.salesPrice,
        priceIncludesVat: p.priceIncludesVat,
        salesVatRate: p.salesVatRate,
        purchasePrice: p.purchasePrice,
        purchaseVatRate: p.purchaseVatRate,
        vatExemptionCode: p.vatExemptionCode,
        withholdingCode: p.withholdingCode,
        currency: p.currency,
        stockQuantity: p.stockQuantity,
        units: [
            { unitCode: p.unitCode, multiplier: 1, salesPrice: p.salesPrice, purchasePrice: p.purchasePrice },
            ...extraUnits.map((u) => ({
                unitCode: u.unitCode,
                multiplier: u.multiplier,
                salesPrice: u.salesPrice,
                purchasePrice: u.purchasePrice
            }))
        ],
        barcodes: (p.barcodes ?? []).map((b) => ({
            value: b.value,
            unitCode: b.unitId === null ? p.unitCode : (unitCodeById.get(b.unitId) ?? p.unitCode),
            isPrimary: b.isPrimary
        }))
    };
}

export const productTypes = [
    { value: 0, label: 'Fiziksel ürün' },
    { value: 1, label: 'Hizmet' }
];

/** The lookup row of one product, for a line that already names it; null when it is gone. */
export async function lookupProduct(id: string): Promise<ProductLookup | null> {
    try {
        const { data: product } = await api.get<{ sku: string }>(`/products/${id}`);
        const { data } = await api.get<ProductLookup[]>('/products/lookup', { params: { q: product.sku } });
        return data.find((p) => p.id === id) ?? null;
    } catch {
        return null;
    }
}
