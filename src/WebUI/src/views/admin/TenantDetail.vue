<script setup lang="ts">
import { computed, onMounted, ref, watch } from 'vue';
import { useRoute, useRouter } from 'vue-router';
import ChangePlanDialog from '@/components/admin/ChangePlanDialog.vue';
import ChangeUserLimitDialog from '@/components/admin/ChangeUserLimitDialog.vue';
import GrantAdminDialog from '@/components/admin/GrantAdminDialog.vue';
import {
    companyStatusLabel,
    formatDate,
    memberStatusLabel,
    planLabel,
    userLimitLabel,
    tenantApi,
    tenantErrorMessage,
    type TenantDetail
} from '@/lib/tenants';
import { useTenantActions } from '@/lib/useTenantActions';

const route = useRoute();
const router = useRouter();

const tenant = ref<TenantDetail | null>(null);
const loading = ref(true);
const error = ref('');
const plans = ref<string[]>([]);
const changingPlan = ref(false);
const changingLimit = ref(false);
const grantingAdmin = ref(false);
const grantEmail = ref<string | undefined>();

function openGrant(email?: string) {
    grantEmail.value = email;
    grantingAdmin.value = true;
}

const { busy, toggleActive, enter } = useTenantActions(load);

const companyNames = computed(() => new Map((tenant.value?.companies ?? []).map((c) => [c.id, c.name])));

onMounted(async () => {
    await load();
    plans.value = await tenantApi.plans().catch(() => ['Basic', 'Standard', 'Enterprise']);
});

watch(() => route.params.id, () => route.name === 'admin-tenant-detail' && load());

async function load() {
    loading.value = true;
    error.value = '';
    try {
        tenant.value = await tenantApi.get(String(route.params.id));
    } catch (e) {
        tenant.value = null;
        error.value = tenantErrorMessage(e, 'Kiracı yüklenemedi.');
    } finally {
        loading.value = false;
    }
}

function roleText(role: { roleName: string; companyId: string | null }) {
    if (!role.companyId) return `${role.roleName} (tüm firmalar)`;
    return `${role.roleName} (${companyNames.value.get(role.companyId) ?? 'firma'})`;
}
</script>

<template>
    <div class="flex flex-col gap-4">
        <div>
            <Button label="Kiracılar" icon="pi pi-arrow-left" text size="small" class="-ml-2" @click="router.push({ name: 'admin-tenants' })" />
        </div>

        <div v-if="loading && !tenant" class="card flex justify-center py-12">
            <ProgressSpinner style="width: 3rem; height: 3rem" aria-label="Yükleniyor" />
        </div>

        <Message v-else-if="error" severity="error">{{ error }}</Message>

        <template v-else-if="tenant">
            <div class="card">
                <div class="flex flex-wrap justify-between items-start gap-4">
                    <div>
                        <div class="flex items-center gap-3">
                            <h2 class="text-2xl font-bold m-0">{{ tenant.name }}</h2>
                            <Tag :value="tenant.isActive ? 'Aktif' : 'Askıda'" :severity="tenant.isActive ? 'success' : 'danger'" />
                        </div>
                        <p class="text-muted-color m-0 mt-1">{{ tenant.subdomain }}<span v-if="tenant.customDomain"> · {{ tenant.customDomain }}</span></p>
                    </div>
                    <div class="flex flex-wrap gap-2">
                        <Button label="Kiracıya gir" icon="pi pi-sign-in" :loading="busy === tenant.id" @click="enter(tenant)" />
                        <Button label="Planı değiştir" icon="pi pi-sliders-h" severity="secondary" outlined @click="changingPlan = true" />
                        <Button v-if="tenant.isActive" label="Askıya al" icon="pi pi-ban" severity="danger" outlined :disabled="busy === tenant.id"
                            @click="toggleActive(tenant)" />
                        <Button v-else label="Yeniden etkinleştir" icon="pi pi-replay" severity="success" outlined :disabled="busy === tenant.id"
                            @click="toggleActive(tenant)" />
                    </div>
                </div>

                <Message v-if="!tenant.isActive" severity="warn" class="mt-4">
                    Bu kiracı askıda. Kullanıcıları giriş yapamaz ve açık oturumları çalışmaz; siz girmeye devam edebilirsiniz.
                </Message>

                <dl class="grid grid-cols-2 md:grid-cols-4 gap-4 mt-6 mb-0">
                    <div>
                        <dt class="text-sm text-muted-color">Plan</dt>
                        <dd class="m-0 font-medium">{{ planLabel(tenant.plan) }}</dd>
                    </div>
                    <div>
                        <dt class="text-sm text-muted-color">Oluşturulma</dt>
                        <dd class="m-0 font-medium">{{ formatDate(tenant.createdAt) }}</dd>
                    </div>
                    <div>
                        <dt class="text-sm text-muted-color">Kullanıcı</dt>
                        <dd class="m-0 font-medium">
                            {{ tenant.users.length }} / {{ userLimitLabel(tenant.userLimit) }}
                            <Button icon="pi pi-pencil" text rounded size="small" severity="secondary" aria-label="Kullanıcı sınırını değiştir"
                                @click="changingLimit = true" />
                        </dd>
                    </div>
                    <div>
                        <dt class="text-sm text-muted-color">Firma</dt>
                        <dd class="m-0 font-medium">{{ tenant.companies.length }}</dd>
                    </div>
                </dl>
            </div>

            <div class="card">
                <div class="flex justify-between items-center mb-3">
                    <h3 class="text-lg font-semibold m-0">Kullanıcılar</h3>
                    <Button label="Yönetici ekle" icon="pi pi-user-plus" size="small" outlined @click="openGrant()" />
                </div>
                <DataTable :value="tenant.users" dataKey="userId" size="small">
                    <template #empty><div class="text-muted-color py-3">Bu kiracının henüz kullanıcısı yok.</div></template>
                    <Column field="email" header="E-posta" />
                    <Column header="Durum">
                        <template #body="{ data }">
                            <Tag :value="memberStatusLabel(data.status)" :severity="data.status === 'Active' ? 'success' : 'secondary'" />
                        </template>
                    </Column>
                    <Column header="Roller">
                        <template #body="{ data }">
                            <div class="flex flex-wrap gap-1">
                                <Chip v-for="role in data.roles" :key="role.roleName + (role.companyId ?? '')" :label="roleText(role)" class="text-sm" />
                                <span v-if="data.roles.length === 0" class="text-muted-color">Rol yok</span>
                            </div>
                        </template>
                    </Column>
                </DataTable>
            </div>

            <div v-if="tenant.pendingInvitations.length" class="card">
                <h3 class="text-lg font-semibold mt-0 mb-1">Bekleyen davetler</h3>
                <p class="text-muted-color mt-0 mb-3 text-sm">Kabul edilmemiş davetler. Bağlantı kaybolduysa yenisini oluşturun; eskisi geçersiz olur.</p>
                <DataTable :value="tenant.pendingInvitations" dataKey="id" size="small">
                    <Column field="email" header="E-posta" />
                    <Column header="Rol">
                        <template #body="{ data }">{{ data.roleNames.join(', ') || '-' }}</template>
                    </Column>
                    <Column header="Son geçerlilik">
                        <template #body="{ data }">{{ formatDate(data.expiresAt) }}</template>
                    </Column>
                    <Column style="width: 12rem" bodyClass="text-right">
                        <template #body="{ data }">
                            <Button v-if="data.roleNames.includes('TenantAdmin')" label="Yeni bağlantı" icon="pi pi-link" size="small" text
                                @click="openGrant(data.email)" />
                        </template>
                    </Column>
                </DataTable>
            </div>

            <div class="card">
                <h3 class="text-lg font-semibold mt-0 mb-3">Firmalar</h3>
                <DataTable :value="tenant.companies" dataKey="id" size="small">
                    <template #empty><div class="text-center text-muted-color py-6">Bu kiracının henüz firması yok.</div></template>
                    <Column header="Firma">
                        <template #body="{ data }">
                            {{ data.name }}
                            <Tag v-if="data.isDefault" value="Varsayılan" severity="info" class="ml-2" />
                        </template>
                    </Column>
                    <Column header="Vergi No">
                        <template #body="{ data }">{{ data.taxNumber || '-' }}</template>
                    </Column>
                    <Column header="Durum">
                        <template #body="{ data }">
                            <Tag :value="companyStatusLabel(data.status)" :severity="data.status === 0 ? 'success' : 'secondary'" />
                        </template>
                    </Column>
                </DataTable>
            </div>

            <ChangePlanDialog v-model:visible="changingPlan" :plans="plans" :tenant="tenant" @changed="load" />
            <ChangeUserLimitDialog v-model:visible="changingLimit" :tenant="tenant" @changed="load" />
            <GrantAdminDialog v-model:visible="grantingAdmin" :tenant="tenant" :email="grantEmail" @granted="load" />
        </template>
    </div>
</template>
