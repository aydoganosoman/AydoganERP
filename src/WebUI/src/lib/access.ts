import api from '@/lib/axios';

export interface RoleAssignment {
    roleId: string;
    companyId: string | null;
}

export interface UserAssignment extends RoleAssignment {
    roleName: string;
}

export interface TenantUser {
    userId: string;
    email: string;
    status: string;
    assignments: UserAssignment[];
    lastLoginAt?: string | null;
    lastLoginIp?: string | null;
    lastLoginDevice?: string | null;
}

export interface LoginHistoryItem {
    id: string;
    userId: string | null;
    email: string;
    isSuccess: boolean;
    failureReason: string | null;
    occurredAt: string;
    ipAddress: string | null;
    deviceName: string | null;
    userAgent: string | null;
}

export interface Invitation {
    id: string;
    email: string;
    expiresAt: string;
    assignments: RoleAssignment[];
}

export interface CreatedInvitation {
    id: string;
    email: string;
    expiresAt: string;
    token: string;
}

export interface Role {
    id: string;
    name: string;
    isSystem: boolean;
    permissions: string[];
}

export interface Permission {
    code: string;
    description: string;
}

export interface CompanyOption {
    id: string;
    name: string;
}

export const TENANT_ADMIN = 'TenantAdmin';

export const accessApi = {
    users: () => api.get<TenantUser[]>('/users').then((r) => r.data),
    userLoginHistory: (userId: string, limit = 50) =>
        api.get<LoginHistoryItem[]>(`/users/${userId}/login-history`, { params: { limit } }).then((r) => r.data),
    setAssignments: (userId: string, assignments: RoleAssignment[]) => api.put(`/users/${userId}/assignments`, { assignments }),
    setStatus: (userId: string, status: 'Active' | 'Suspended') => api.patch(`/users/${userId}/status`, { status }),
    invitations: () => api.get<Invitation[]>('/invitations').then((r) => r.data),
    invite: (email: string, assignments: RoleAssignment[]) => api.post<CreatedInvitation>('/invitations', { email, assignments }).then((r) => r.data),
    revoke: (id: string) => api.delete(`/invitations/${id}`),
    roles: () => api.get<Role[]>('/roles').then((r) => r.data),
    createRole: (name: string, permissions: string[]) => api.post<Role>('/roles', { name, permissions }).then((r) => r.data),
    updateRole: (id: string, name: string, permissions: string[]) => api.put<Role>(`/roles/${id}`, { name, permissions }).then((r) => r.data),
    deleteRole: (id: string) => api.delete(`/roles/${id}`),
    permissions: () => api.get<Permission[]>('/permissions').then((r) => r.data),
    companies: () => api.get<CompanyOption[]>('/companies').then((r) => r.data.map((c) => ({ id: c.id, name: c.name })))
};

const permissionLabels: Record<string, string> = {
    'product.create': 'Ürün ekleme',
    'product.read': 'Ürünleri görme',
    'product.update': 'Ürün düzenleme',
    'product.delete': 'Ürün silme',
    'user.invite': 'Kullanıcı davet etme',
    'user.read': 'Kullanıcıları ve davetleri görme',
    'user.manage': 'Kullanıcı rollerini ve durumunu değiştirme',
    'role.read': 'Rolleri ve izinleri görme',
    'role.manage': 'Rol yönetimi',
    'tenant.edit': 'Kiracı bilgilerini düzenleme',
    'customer.create': 'Müşteri ekleme',
    'customer.read': 'Müşterileri görme',
    'customer.update': 'Müşteri düzenleme',
    'company.create': 'Firma ekleme',
    'company.read': 'Firmaları görme',
    'company.update': 'Firma ayarlarını düzenleme',
    'einvoice.settings.manage': 'E-fatura hesabını yönetme',
    'einvoice.read': 'E-belge durumlarını ve PDF’leri görme',
    'einvoice.send': 'E-belge gönderme',
    'einvoice.answer': 'Gelen ticari faturaları yanıtlama',
    'finance.read': 'Faturaları görme',
    'finance.create': 'Fatura oluşturma',
    'finance.update': 'Fatura düzenleme, kesme ve iptal',
    'shared.categories.read': 'Kategorileri görme',
    'shared.categories.write': 'Kategori yönetimi',
    'shared.folders.read': 'Klasörleri görme',
    'shared.folders.write': 'Klasör yönetimi',
    'shared.groups.read': 'Grupları görme',
    'shared.groups.write': 'Grup yönetimi',
    'shared.tags.read': 'Etiketleri görme',
    'shared.tags.write': 'Etiket yönetimi'
};

const groupLabels: Record<string, string> = {
    product: 'Stok',
    customer: 'Müşteriler',
    company: 'Firma',
    finance: 'Finans',
    einvoice: 'E-Belge',
    shared: 'Referans veriler',
    user: 'Kullanıcılar',
    role: 'Roller',
    tenant: 'Kiracı'
};

export function permissionLabel(code: string, description?: string): string {
    return permissionLabels[code] ?? description ?? code;
}

/** Groups permissions by the first segment of their code, in a stable order. */
export function groupPermissions(permissions: Permission[]) {
    const order = Object.keys(groupLabels);
    const groups = new Map<string, Permission[]>();
    for (const p of permissions) {
        const key = p.code.split('.')[0];
        groups.set(key, [...(groups.get(key) ?? []), p]);
    }
    return [...groups.entries()]
        .sort(([a], [b]) => (order.indexOf(a) + 1 || 99) - (order.indexOf(b) + 1 || 99))
        .map(([key, items]) => ({ key, label: groupLabels[key] ?? key, items }));
}

export function userStatusLabel(status: string) {
    return status === 'Active' ? 'Aktif' : status === 'Suspended' ? 'Askıda' : status;
}
