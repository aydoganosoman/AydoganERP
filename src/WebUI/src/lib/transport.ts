import api from '@/lib/axios';

/** A saved driver (GET /finance/drivers); picked on a despatch to fill its driver fields. */
export interface Driver {
    id: string;
    firstName: string;
    lastName: string;
    idNumber: string;
    phone: string | null;
    isActive: boolean;
}

/** 1 = araç (çekici), 2 = dorse. */
export type VehicleKind = 1 | 2;

export interface Vehicle {
    id: string;
    plateNumber: string;
    kind: VehicleKind;
    isActive: boolean;
}

export const vehicleKinds = [
    { value: 1, label: 'Araç' },
    { value: 2, label: 'Dorse' }
];

export async function listDrivers(activeOnly = false): Promise<Driver[]> {
    const { data } = await api.get<Driver[]>('/finance/drivers', { params: { activeOnly } });
    return data;
}

export async function listVehicles(activeOnly = false): Promise<Vehicle[]> {
    const { data } = await api.get<Vehicle[]>('/finance/vehicles', { params: { activeOnly } });
    return data;
}

/** As the server keeps it: upper case, without spaces or dashes. */
export function normalizePlate(value: string): string {
    return value.replace(/[\s-]/g, '').toLocaleUpperCase('en-US');
}

/** T.C. Kimlik No: 11 digits, not starting with 0, with its two check digits. */
export function isValidTckn(value: string): boolean {
    if (!/^[1-9]\d{10}$/.test(value)) return false;
    const d = [...value].map(Number);
    const odd = d[0] + d[2] + d[4] + d[6] + d[8];
    const even = d[1] + d[3] + d[5] + d[7];
    const tenth = (((odd * 7 - even) % 10) + 10) % 10;
    const eleventh = d.slice(0, 10).reduce((s, n) => s + n, 0) % 10;
    return d[9] === tenth && d[10] === eleventh;
}
