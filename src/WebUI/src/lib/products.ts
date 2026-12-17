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
}

/** One row of GET /products/lookup, for invoice and despatch line pickers. */
export interface ProductLookup {
    id: string;
    sku: string;
    name: string;
    barcode: string | null;
    unitCode: string;
    salesPrice: number;
    priceIncludesVat: boolean;
    salesVatRate: number;
    vatExemptionCode: string | null;
    withholdingCode: string | null;
    currency: number;
}

export const productTypes = [
    { value: 0, label: 'Fiziksel ürün' },
    { value: 1, label: 'Hizmet' }
];
