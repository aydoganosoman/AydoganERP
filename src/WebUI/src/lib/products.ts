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
    units: ProductUnitLookup[];
}

export const productTypes = [
    { value: 0, label: 'Fiziksel ürün' },
    { value: 1, label: 'Hizmet' }
];
