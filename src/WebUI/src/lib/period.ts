// Period presets of list screens. Days are calendar days in the user's time zone, sent as yyyy-MM-dd; the server
// reads them as Turkish days and includes both ends.

export type PeriodPreset = 'today' | 'last7' | 'last30' | 'thisMonth' | 'lastMonth' | 'last90' | 'thisYear' | 'all' | 'custom';

export interface Period {
    preset: PeriodPreset;
    /** yyyy-MM-dd; used when preset is 'custom'. */
    from?: string | null;
    to?: string | null;
}

export const periodPresets: { value: PeriodPreset; label: string }[] = [
    { value: 'today', label: 'Bugün' },
    { value: 'last7', label: 'Son 7 gün' },
    { value: 'last30', label: 'Son 1 ay' },
    { value: 'thisMonth', label: 'Bu ay' },
    { value: 'lastMonth', label: 'Geçen ay' },
    { value: 'last90', label: 'Son 3 ay' },
    { value: 'thisYear', label: 'Bu yıl' },
    { value: 'all', label: 'Tümü' },
    { value: 'custom', label: 'Özel aralık' }
];

export const defaultPeriod = (): Period => ({ preset: 'last30' });

export function isPeriodPreset(value: unknown): value is PeriodPreset {
    return typeof value === 'string' && periodPresets.some((p) => p.value === value);
}

export function toIsoDay(date: Date): string {
    const pad = (n: number) => String(n).padStart(2, '0');
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
}

export function fromIsoDay(value: string | null | undefined): Date | null {
    const match = value ? /^(\d{4})-(\d{2})-(\d{2})$/.exec(value) : null;
    return match ? new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3])) : null;
}

/** The days a period covers; an open end is left out. */
export function periodRange(period: Period, today = new Date()): { from?: string; to?: string } {
    const day = new Date(today.getFullYear(), today.getMonth(), today.getDate());
    const minus = (days: number) => new Date(day.getFullYear(), day.getMonth(), day.getDate() - days);
    switch (period.preset) {
        case 'today':
            return { from: toIsoDay(day), to: toIsoDay(day) };
        case 'last7':
            return { from: toIsoDay(minus(6)), to: toIsoDay(day) };
        case 'last30':
            return { from: toIsoDay(new Date(day.getFullYear(), day.getMonth() - 1, day.getDate())), to: toIsoDay(day) };
        case 'thisMonth':
            return { from: toIsoDay(new Date(day.getFullYear(), day.getMonth(), 1)), to: toIsoDay(day) };
        case 'lastMonth':
            return {
                from: toIsoDay(new Date(day.getFullYear(), day.getMonth() - 1, 1)),
                to: toIsoDay(new Date(day.getFullYear(), day.getMonth(), 0))
            };
        case 'last90':
            return { from: toIsoDay(new Date(day.getFullYear(), day.getMonth() - 3, day.getDate())), to: toIsoDay(day) };
        case 'thisYear':
            return { from: toIsoDay(new Date(day.getFullYear(), 0, 1)), to: toIsoDay(day) };
        case 'custom':
            return { from: period.from || undefined, to: period.to || undefined };
        default:
            return {};
    }
}

/** How the period reads on screen, e.g. "Son 1 ay" or "01.12.2026 – 17.12.2026". */
export function periodLabel(period: Period): string {
    if (period.preset !== 'custom') return periodPresets.find((p) => p.value === period.preset)?.label ?? '';
    const show = (v?: string | null) => (fromIsoDay(v) ? fromIsoDay(v)!.toLocaleDateString('tr-TR') : '…');
    return `${show(period.from)} – ${show(period.to)}`;
}
