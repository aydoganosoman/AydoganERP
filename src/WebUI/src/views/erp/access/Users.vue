<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useConfirm } from 'primevue/useconfirm';
import { useToast } from 'primevue/usetoast';
import AssignmentEditor from '@/components/access/AssignmentEditor.vue';
import {
    accessApi,
    userStatusLabel,
    type CompanyOption,
    type CreatedInvitation,
    type Invitation,
    type LoginHistoryItem,
    type Role,
    type RoleAssignment,
    type TenantUser
} from '@/lib/access';
import { apiErrorMessage } from '@/lib/errors';
import { formatDate, invitationLink, isEmail } from '@/lib/tenants';
import { useAuthStore } from '@/stores/auth';
import AppDataTable, { type AppTableColumn } from '@/components/list/AppDataTable.vue';

const userColumns: AppTableColumn[] = [
    { key: 'email', defaultLabel: 'E-posta', locked: true, field: 'email' },
    { key: 'assignments', defaultLabel: 'Roller', filterValue: (r) => (r.assignments ?? []).map((a: any) => a.roleName).join(' ') },
    {
        key: 'lastLogin',
        defaultLabel: 'Son Giriş',
        format: (r) => (r.lastLoginAt ? formatDateTime(r.lastLoginAt) : 'Henüz giriş yok'),
        filterValue: (r) => [r.lastLoginIp, r.lastLoginDevice].filter(Boolean).join(' ')
    },
    { key: 'status', defaultLabel: 'Durum', filterValue: (r) => String(userStatusLabel(r.status)) }
];

const formatDateTime = (value?: string | null) =>
    value
        ? new Date(value).toLocaleString('tr-TR', {
              dateStyle: 'short',
              timeStyle: 'short'
          })
        : '—';

const failureReasonLabel = (reason?: string | null) => {
    if (reason === 'InvalidCredentials') return 'Hatalı parola';
    if (reason === 'UserNotFound') return 'Kullanıcı bulunamadı';
    return reason || 'Başarısız';
};

const invitationColumns: AppTableColumn[] = [
    { key: 'email', defaultLabel: 'E-posta', locked: true, field: 'email' },
    { key: 'assignments', defaultLabel: 'Roller' },
    { key: 'expiresAt', defaultLabel: 'Geçerlilik', format: (r) => String(formatDate(r.expiresAt)) }
];

const toast = useToast();
const confirm = useConfirm();
const auth = useAuthStore();

const canManage = computed(() => auth.hasPermission('user.manage'));
const canInvite = computed(() => auth.hasPermission('user.invite'));
const canReadRoles = computed(() => auth.hasPermission('role.read'));

const users = ref<TenantUser[]>([]);
const invitations = ref<Invitation[]>([]);
const roles = ref<Role[]>([]);
const companies = ref<CompanyOption[]>([]);
const loading = ref(true);

onMounted(load);

async function load() {
    loading.value = true;
    try {
        const [u, i, r, c] = await Promise.all([
            accessApi.users(),
            accessApi.invitations(),
            canReadRoles.value ? accessApi.roles() : Promise.resolve([] as Role[]),
            accessApi.companies().catch(() => [] as CompanyOption[])
        ]);
        users.value = u;
        invitations.value = i;
        roles.value = r;
        companies.value = c;
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Kullanıcılar yüklenemedi', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        loading.value = false;
    }
}

const roleName = (id: string) => roles.value.find((r) => r.id === id)?.name ?? 'Bilinmeyen rol';
const companyName = (id: string | null) => (id ? (companies.value.find((c) => c.id === id)?.name ?? 'Bir firma') : 'Tüm firmalar');
const validAssignments = (list: RoleAssignment[]) => list.length > 0 && list.every((a) => a.roleId);

// ---- Roles of a user ----
const editing = ref<TenantUser | null>(null);
const editAssignments = ref<RoleAssignment[]>([]);
const editError = ref('');
const saving = ref(false);

function openRoles(user: TenantUser) {
    editing.value = user;
    editAssignments.value = user.assignments.map((a) => ({ roleId: a.roleId, companyId: a.companyId }));
    editError.value = '';
}

async function saveRoles() {
    if (!editing.value) return;
    saving.value = true;
    editError.value = '';
    try {
        await accessApi.setAssignments(editing.value.userId, editAssignments.value);
        toast.add({ severity: 'success', summary: `${editing.value.email} rolleri güncellendi.`, life: 3000 });
        editing.value = null;
        await load();
    } catch (e) {
        editError.value = apiErrorMessage(e, 'Roller kaydedilemedi.');
    } finally {
        saving.value = false;
    }
}

function toggleStatus(user: TenantUser) {
    const suspend = user.status === 'Active';
    const self = user.userId === auth.user?.userId;
    const run = async () => {
        try {
            await accessApi.setStatus(user.userId, suspend ? 'Suspended' : 'Active');
            toast.add({ severity: 'success', summary: `${user.email} ${suspend ? 'askıya alındı' : 'yeniden etkinleştirildi'}.`, life: 3000 });
            await load();
        } catch (e) {
            toast.add({ severity: 'error', summary: 'Durum değiştirilemedi', detail: apiErrorMessage(e), life: 6000 });
        }
    };
    if (!suspend) return run();
    confirm.require({
        header: self ? 'Kendi hesabınızı askıya alıyorsunuz' : 'Kullanıcıyı askıya al',
        message: self
            ? 'Bu kiracıya erişiminiz hemen kesilir ve geri almak için başka bir yönetici gerekir. Devam edilsin mi?'
            : `${user.email} bu kiracıya erişimini kaybeder. Devam edilsin mi?`,
        icon: 'pi pi-exclamation-triangle',
        rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
        acceptProps: { label: 'Askıya al', severity: 'danger' },
        accept: run
    });
}

// ---- Login history ----
const historyUser = ref<TenantUser | null>(null);
const historyItems = ref<LoginHistoryItem[]>([]);
const historyLoading = ref(false);
const historyError = ref('');

async function openHistory(user: TenantUser) {
    historyUser.value = user;
    historyItems.value = [];
    historyError.value = '';
    historyLoading.value = true;
    try {
        historyItems.value = await accessApi.userLoginHistory(user.userId, 50);
    } catch (e) {
        historyError.value = apiErrorMessage(e, 'Giriş geçmişi yüklenemedi.');
    } finally {
        historyLoading.value = false;
    }
}

// ---- Invitations ----
const inviteVisible = ref(false);
const inviteEmail = ref('');
const inviteAssignments = ref<RoleAssignment[]>([]);
const inviteError = ref('');
const inviting = ref(false);
const created = ref<CreatedInvitation | null>(null);
const copied = ref(false);

function openInvite() {
    inviteEmail.value = '';
    inviteAssignments.value = roles.value.length ? [{ roleId: roles.value.find((r) => r.name !== 'TenantAdmin')?.id ?? roles.value[0].id, companyId: null }] : [];
    inviteError.value = '';
    created.value = null;
    inviteVisible.value = true;
}

async function invite() {
    if (!isEmail(inviteEmail.value) || !validAssignments(inviteAssignments.value)) return;
    inviting.value = true;
    inviteError.value = '';
    try {
        created.value = await accessApi.invite(inviteEmail.value.trim(), inviteAssignments.value);
        await load();
    } catch (e) {
        inviteError.value = apiErrorMessage(e, 'Davet oluşturulamadı.');
    } finally {
        inviting.value = false;
    }
}

async function copyLink() {
    if (!created.value) return;
    await navigator.clipboard.writeText(invitationLink(created.value.token));
    copied.value = true;
    setTimeout(() => (copied.value = false), 2000);
}

function revoke(inv: Invitation) {
    confirm.require({
        header: 'Daveti iptal et',
        message: `${inv.email} için gönderilen bağlantı geçersiz olacak. Devam edilsin mi?`,
        icon: 'pi pi-exclamation-triangle',
        rejectProps: { label: 'Vazgeç', severity: 'secondary', outlined: true },
        acceptProps: { label: 'İptal et', severity: 'danger' },
        accept: async () => {
            try {
                await accessApi.revoke(inv.id);
                toast.add({ severity: 'success', summary: 'Davet iptal edildi.', life: 3000 });
                await load();
            } catch (e) {
                toast.add({ severity: 'error', summary: 'Davet iptal edilemedi', detail: apiErrorMessage(e), life: 6000 });
            }
        }
    });
}
</script>

<template>
    <div class="flex flex-col gap-4">
        <div class="card">
            <div class="flex justify-between items-center mb-4">
                <div>
                    <h2 class="text-2xl font-bold m-0">Kullanıcılar</h2>
                    <p class="text-muted-color m-0 mt-1">Kiracıya erişimi olan kişiler ve rolleri.</p>
                </div>
                <Button v-if="canInvite" label="Kullanıcı Davet Et" icon="pi pi-user-plus" :disabled="!roles.length" @click="openInvite" />
            </div>
            <AppDataTable table-key="access.users" :columns="userColumns" :value="users" :loading="loading" dataKey="userId" rowHover>
                <template #empty><div class="text-center text-muted-color py-6">Kullanıcı yok.</div></template>
                <template #cell-email="{ data }">
                    {{ data.email }}
                    <Tag v-if="data.userId === auth.user?.userId" value="Siz" severity="secondary" class="ml-2" />
                </template>
                <template #cell-assignments="{ data }">
                    <div class="flex flex-wrap gap-1">
                        <Tag v-for="a in data.assignments" :key="a.roleId + (a.companyId ?? '')" severity="info"
                            :value="`${a.roleName} · ${companyName(a.companyId)}`" />
                        <span v-if="!data.assignments.length" class="text-muted-color">Rol yok</span>
                    </div>
                </template>
                <template #cell-lastLogin="{ data }">
                    <div v-if="data.lastLoginAt" class="flex flex-col text-sm leading-snug">
                        <span>{{ formatDateTime(data.lastLoginAt) }}</span>
                        <span class="text-xs text-muted-color">
                            {{ [data.lastLoginIp, data.lastLoginDevice].filter(Boolean).join(' · ') || '—' }}
                        </span>
                    </div>
                    <span v-else class="text-muted-color text-sm">Henüz giriş yok</span>
                </template>
                <template #cell-status="{ data }">
                    <Tag :value="userStatusLabel(data.status)" :severity="data.status === 'Active' ? 'success' : 'danger'" />
                </template>
                <template #trailing-columns>
                    <Column style="width: 19rem; min-width: 19rem" bodyClass="text-right" :reorderableColumn="false">
                        <template #body="{ data }">
                            <div class="flex justify-end flex-nowrap">
                                <Button label="Giriş Geçmişi" icon="pi pi-history" text size="small" @click="openHistory(data)" />
                                <Button v-if="canManage" label="Roller" icon="pi pi-key" text size="small" :disabled="!canReadRoles" @click="openRoles(data)" />
                                <Button v-if="canManage" :label="data.status === 'Active' ? 'Askıya al' : 'Etkinleştir'" text size="small"
                                    :severity="data.status === 'Active' ? 'danger' : 'success'" @click="toggleStatus(data)" />
                            </div>
                        </template>
                    </Column>
                </template>
            </AppDataTable>
        </div>

        <div class="card">
            <h3 class="text-xl font-semibold mt-0 mb-1">Bekleyen davetler</h3>
            <p class="text-muted-color mt-0 mb-4">Henüz kabul edilmemiş davetler. Bağlantıyı kaybettiyseniz daveti iptal edip yeniden davet edin.</p>
            <AppDataTable table-key="access.invitations" :columns="invitationColumns" :value="invitations" :loading="loading" dataKey="id" default-density="small">
                <template #empty><div class="text-muted-color py-2">Bekleyen davet yok.</div></template>
                <template #cell-assignments="{ data }">
                    <div class="flex flex-wrap gap-1">
                        <Tag v-for="a in data.assignments" :key="a.roleId + (a.companyId ?? '')" severity="secondary"
                            :value="`${roleName(a.roleId)} · ${companyName(a.companyId)}`" />
                    </div>
                </template>
                <template #trailing-columns>
                    <Column v-if="canInvite" style="width: 8rem" bodyClass="text-right" :reorderableColumn="false">
                        <template #body="{ data }">
                            <Button label="İptal et" text size="small" severity="danger" @click="revoke(data)" />
                        </template>
                    </Column>
                </template>
            </AppDataTable>
        </div>

        <Dialog :visible="!!editing" :header="`Roller: ${editing?.email ?? ''}`" modal :style="{ width: '40rem' }" :breakpoints="{ '640px': '95vw' }"
            @update:visible="(v) => !v && (editing = null)">
            <div class="flex flex-col gap-4">
                <Message v-if="editError" severity="error">{{ editError }}</Message>
                <AssignmentEditor v-model="editAssignments" :roles="roles" :companies="companies" idPrefix="edit" />
                <Message v-if="!editAssignments.length" severity="warn">Rolü olmayan kullanıcı kiracıda hiçbir işlem yapamaz.</Message>
                <div class="flex justify-end gap-2">
                    <Button label="Vazgeç" severity="secondary" outlined @click="editing = null" />
                    <Button label="Kaydet" icon="pi pi-check" :loading="saving" :disabled="editAssignments.some((a) => !a.roleId)" @click="saveRoles" />
                </div>
            </div>
        </Dialog>

        <Dialog :visible="!!historyUser" :header="`Giriş Geçmişi: ${historyUser?.email ?? ''}`" modal :style="{ width: '54rem' }"
            :breakpoints="{ '768px': '95vw' }" @update:visible="(v) => !v && (historyUser = null)">
            <Message v-if="historyError" severity="error" class="mb-3">{{ historyError }}</Message>
            <DataTable :value="historyItems" :loading="historyLoading" dataKey="id" size="small" stripedRows>
                <template #empty><div class="text-center text-muted-color py-4">Giriş kaydı bulunamadı.</div></template>
                <Column header="Tarih" style="width: 12rem">
                    <template #body="{ data }">{{ formatDateTime(data.occurredAt) }}</template>
                </Column>
                <Column header="Durum" style="width: 10rem">
                    <template #body="{ data }">
                        <Tag :value="data.isSuccess ? 'Başarılı' : failureReasonLabel(data.failureReason)"
                            :severity="data.isSuccess ? 'success' : 'danger'" />
                    </template>
                </Column>
                <Column field="ipAddress" header="IP Adresi" style="width: 10rem">
                    <template #body="{ data }">{{ data.ipAddress || '—' }}</template>
                </Column>
                <Column header="Cihaz / Tarayıcı">
                    <template #body="{ data }">
                        <span :title="data.userAgent || undefined">{{ data.deviceName || '—' }}</span>
                    </template>
                </Column>
            </DataTable>
        </Dialog>

        <Dialog v-model:visible="inviteVisible" header="Kullanıcı Davet Et" modal :style="{ width: '40rem' }" :breakpoints="{ '640px': '95vw' }">
            <div v-if="created" class="flex flex-col gap-3">
                <Message severity="info">
                    <span class="font-medium">{{ created.email }}</span> için davet oluşturuldu. Sistem e-posta göndermez: bağlantıyı kopyalayıp kişiye iletin.
                </Message>
                <div class="flex gap-2">
                    <InputText :value="invitationLink(created.token)" readonly class="grow font-mono text-sm" aria-label="Davet bağlantısı"
                        @focus="($event.target as HTMLInputElement).select()" />
                    <Button :icon="copied ? 'pi pi-check' : 'pi pi-copy'" :label="copied ? 'Kopyalandı' : 'Kopyala'" severity="secondary" @click="copyLink" />
                </div>
                <small class="text-muted-color">Bağlantı yalnızca şimdi gösterilir ve {{ formatDate(created.expiresAt) }} tarihine kadar geçerlidir.</small>
                <div class="flex justify-end"><Button label="Tamam" @click="inviteVisible = false" /></div>
            </div>
            <form v-else class="flex flex-col gap-4" @submit.prevent="invite">
                <Message v-if="inviteError" severity="error">{{ inviteError }}</Message>
                <div class="flex flex-col gap-2">
                    <label for="inv-email" class="font-medium">E-posta</label>
                    <InputText id="inv-email" v-model="inviteEmail" type="email" maxlength="150" autofocus
                        :invalid="inviteEmail.length > 0 && !isEmail(inviteEmail)" />
                </div>
                <div class="flex flex-col gap-2">
                    <span class="font-medium">Roller</span>
                    <AssignmentEditor v-model="inviteAssignments" :roles="roles" :companies="companies" idPrefix="inv" />
                </div>
                <div class="flex justify-end gap-2">
                    <Button label="Vazgeç" severity="secondary" outlined type="button" @click="inviteVisible = false" />
                    <Button label="Davet oluştur" icon="pi pi-send" type="submit" :loading="inviting"
                        :disabled="!isEmail(inviteEmail) || !validAssignments(inviteAssignments)" />
                </div>
            </form>
        </Dialog>
    </div>
</template>
