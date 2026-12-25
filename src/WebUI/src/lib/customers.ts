import api from '@/lib/axios';

export interface TaxInfo {
    taxNumber: string | null;
    taxOffice: string | null;
    /** GİB tax office code; null when the office was typed by hand. */
    taxOfficeCode?: string | null;
}

export interface ContactInfo {
    email: string | null;
    phone: string | null;
    fax?: string | null;
    website?: string | null;
}

export interface Address {
    cityId: string | null;
    districtId: string | null;
    line: string | null;
    neighborhood?: string | null;
    street?: string | null;
    buildingNumber?: string | null;
    doorNumber?: string | null;
    postalCode?: string | null;
}

export interface CustomerSummary {
    id: string;
    code: string;
    customerName: string;
    type: number;
    partyType: number;
    status: number;
    taxInfo: TaxInfo;
    contact: ContactInfo;
    cityId?: string | null;
    cityName?: string | null;
}

export interface CustomerBankAccount {
    id?: string | null;
    iban: string;
    bankName: string;
    currencyType: string;
    sortOrder: number;
}

export interface CustomerBranch {
    id?: string | null;
    name: string;
    contact: ContactInfo;
    address: Address;
}

export interface CustomerContact {
    id?: string | null;
    name: string;
    surname: string;
    title: string | null;
    gsm: string | null;
    email: string | null;
}

export interface CustomerNumber {
    id?: string | null;
    numberType: number;
    description: string;
}

export interface CustomerNote {
    id?: string | null;
    date: string;
    note: string;
    /** E-mail of the user who wrote the note; null on older notes and on notes not saved yet. */
    createdBy?: string | null;
    createdAt?: string | null;
}

/** 1 = e-Fatura, 2 = e-İrsaliye. */
export type EInvoiceDocumentKind = 1 | 2;

export interface CustomerEInvoiceAlias {
    id?: string | null;
    alias: string;
    documentKind: EInvoiceDocumentKind;
    isDefault: boolean;
}

export interface Customer extends CustomerSummary {
    name: string | null;
    surName: string | null;
    address: Address;
    salesDueDays: number | null;
    purchaseDueDays: number | null;
    categoryId1: string | null;
    categoryId2: string | null;
    categoryId3: string | null;
    eInvoiceAliases: CustomerEInvoiceAlias[];
    bankAccounts: CustomerBankAccount[];
    branches: CustomerBranch[];
    contacts: CustomerContact[];
    numbers: CustomerNumber[];
    notes: CustomerNote[];
}

export const customerTypes = [
    { value: 0, label: 'Müşteri' },
    { value: 1, label: 'Tedarikçi' },
    { value: 2, label: 'Müşteri ve tedarikçi' }
];

export const partyTypes = [
    { value: 2, label: 'Tüzel kişi' },
    { value: 1, label: 'Gerçek kişi' }
];

export const customerStatuses = [
    { value: 0, label: 'Aktif', severity: 'success' },
    { value: 1, label: 'Pasif', severity: 'secondary' },
    { value: 2, label: 'Bloke', severity: 'danger' }
];

export const numberTypes = [
    { value: 1, label: 'TAPDK' },
    { value: 2, label: 'MERSİS' },
    { value: 3, label: 'EPDK' },
    { value: 4, label: 'Müşteri no' }
];

export const documentKinds = [
    { value: 1, label: 'e-Fatura' },
    { value: 2, label: 'e-İrsaliye' }
];

export interface CustomerLookupAlias {
    alias: string;
    documentKind: EInvoiceDocumentKind;
    isDefault: boolean;
}

export interface CustomerLookupBranch {
    id: string;
    name: string;
    addressLine: string | null;
    neighborhood: string | null;
    street: string | null;
    buildingNumber: string | null;
    doorNumber: string | null;
    postalCode: string | null;
    cityId: string | null;
    cityName: string | null;
    districtId: string | null;
    districtName: string | null;
    email: string | null;
    phone: string | null;
}

/** GET /customers/lookup: what invoice and despatch forms fill from a customer card. */
export interface CustomerLookup {
    id: string;
    code: string;
    name: string;
    firstName: string | null;
    familyName: string | null;
    type: number;
    partyType: number;
    status: number;
    taxNumber: string | null;
    taxOffice: string | null;
    taxOfficeCode: string | null;
    addressLine: string | null;
    neighborhood: string | null;
    street: string | null;
    buildingNumber: string | null;
    doorNumber: string | null;
    postalCode: string | null;
    cityId: string | null;
    cityName: string | null;
    districtId: string | null;
    districtName: string | null;
    country: string;
    email: string | null;
    phone: string | null;
    salesDueDays: number | null;
    purchaseDueDays: number | null;
    aliases: CustomerLookupAlias[];
    branches: CustomerLookupBranch[];
}

/** Active customers matching title, code or tax number (at most 20); with an id, that customer whatever its status. */
export async function lookupCustomers(params: { q?: string; id?: string; type?: number }): Promise<CustomerLookup[]> {
    const { data } = await api.get<CustomerLookup[]>('/customers/lookup', { params });
    return data;
}

/** The default alias of a kind, else its first one. */
export function defaultAlias(aliases: CustomerLookupAlias[], kind: EInvoiceDocumentKind): string | null {
    const ofKind = aliases.filter((a) => a.documentKind === kind);
    return (ofKind.find((a) => a.isDefault) ?? ofKind[0])?.alias ?? null;
}

export function labelOf(options: { value: number; label: string }[], value: number): string {
    return options.find((o) => o.value === value)?.label ?? String(value);
}

export function statusOf(value: number) {
    return customerStatuses.find((s) => s.value === value) ?? { value, label: String(value), severity: 'info' };
}
