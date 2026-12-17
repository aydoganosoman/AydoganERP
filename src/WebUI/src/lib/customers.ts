export interface TaxInfo {
    taxNumber: string | null;
    taxOffice: string | null;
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
}

export interface CustomerBankAccount {
    id?: string | null;
    iban: string;
    bankName: string;
    currencyType: number;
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
}

export interface Customer extends CustomerSummary {
    name: string | null;
    surName: string | null;
    address: Address;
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

export function labelOf(options: { value: number; label: string }[], value: number): string {
    return options.find((o) => o.value === value)?.label ?? String(value);
}

export function statusOf(value: number) {
    return customerStatuses.find((s) => s.value === value) ?? { value, label: String(value), severity: 'info' };
}
