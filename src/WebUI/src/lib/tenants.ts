import api from '@/lib/axios';

export interface TenantSummary {
    id: string;
    name: string;
    subdomain: string;
    customDomain: string | null;
    plan: string;
    isActive: boolean;
    createdAt: string;
    userCount: number;
    companyCount: number;
}

export interface TenantMemberRole {
    roleName: string;
    companyId: string | null;
}

export interface TenantMember {
    userId: string;
    email: string;
    status: string;
    roles: TenantMemberRole[];
}

export interface TenantCompany {
    id: string;
    name: string;
    isDefault: boolean;
    status: number;
    taxNumber: string | null;
}

export interface TenantDetail extends Omit<TenantSummary, 'userCount' | 'companyCount'> {
    companies: TenantCompany[];
    users: TenantMember[];
}

export interface PagedResult<T> {
    items: T[];
    page: number;
    pageSize: number;
    totalCount: number;
}

export interface TenantQuery {
    search?: string;
    isActive?: boolean;
    page: number;
    pageSize: number;
}

export interface NewTenant {
    name: string;
    subdomain: string;
    customDomain: string | null;
    plan: string;
}

export const tenantApi = {
    list: (query: TenantQuery) => api.get<PagedResult<TenantSummary>>('/tenants', { params: query }).then((r) => r.data),
    get: (id: string) => api.get<TenantDetail>(`/tenants/${id}`).then((r) => r.data),
    plans: () => api.get<string[]>('/tenants/plans').then((r) => r.data),
    create: (tenant: NewTenant) => api.post<{ id: string }>('/tenants', tenant).then((r) => r.data),
    suspend: (id: string) => api.post(`/tenants/${id}/suspend`),
    reactivate: (id: string) => api.post(`/tenants/${id}/reactivate`),
    changePlan: (id: string, plan: string) => api.put<{ plan: string }>(`/tenants/${id}/plan`, { plan }).then((r) => r.data)
};

const planLabels: Record<string, string> = { Basic: 'Temel', Standard: 'Standart', Enterprise: 'Kurumsal' };

export function planLabel(plan: string): string {
    return planLabels[plan] ?? plan;
}

export function planOptions(plans: string[]) {
    return plans.map((value) => ({ value, label: planLabel(value) }));
}

const memberStatusLabels: Record<string, string> = { Active: 'Aktif', Suspended: 'Askıda', Invited: 'Davet edildi' };

export function memberStatusLabel(status: string): string {
    return memberStatusLabels[status] ?? status;
}

const companyStatusLabels: Record<number, string> = { 0: 'Aktif', 1: 'Askıda' };

export function companyStatusLabel(status: number): string {
    return companyStatusLabels[status] ?? String(status);
}

export function formatDate(value: string): string {
    return value ? new Date(value).toLocaleDateString('tr-TR', { day: '2-digit', month: '2-digit', year: 'numeric' }) : '-';
}

/** The server's answer in words a person can act on; some endpoints answer with a plain string. */
export function tenantErrorMessage(error: any, fallback = 'İşlem tamamlanamadı.'): string {
    const status = error?.response?.status;
    const body = error?.response?.data;
    if (typeof body === 'string' && body) return body;
    if (body?.errors) {
        const messages = Object.values(body.errors as Record<string, string[]>).flat();
        if (messages.length) return messages.join(' ');
    }
    if (body?.code === 'tenant_suspended') return body.title;
    if (body?.detail) return body.detail;
    if (status === 403) return 'Bu işlem için yetkiniz yok.';
    if (status === 404) return 'Kiracı bulunamadı.';
    return body?.title ?? fallback;
}
