import type { CustomerLookup } from '@/lib/customers';

/** The counterparty as printed on an invoice or despatch advice (Finance's InvoiceParty). */
export interface DocumentParty {
    taxNumber: string;
    name: string;
    taxOffice: string;
    country: string;
    city: string;
    district: string;
    addressLine: string;
    email: string;
    phone: string;
    pkAlias: string;
}

export function emptyParty(): DocumentParty {
    return { taxNumber: '', name: '', taxOffice: '', country: 'Türkiye', city: '', district: '', addressLine: '', email: '', phone: '', pkAlias: '' };
}

/** The address of a customer card as one line, as documents print it. */
export function customerAddressLine(c: CustomerLookup): string {
    if (c.addressLine) return c.addressLine;
    const parts = [c.neighborhood, c.street, c.buildingNumber ? `No: ${c.buildingNumber}` : null, c.doorNumber ? `D: ${c.doorNumber}` : null];
    return parts.filter(Boolean).join(' ');
}
