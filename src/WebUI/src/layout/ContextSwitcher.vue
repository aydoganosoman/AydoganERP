<script setup lang="ts">
import { computed, onMounted, ref } from 'vue';
import { useRouter } from 'vue-router';
import { useToast } from 'primevue/usetoast';
import { apiErrorMessage } from '@/lib/errors';
import { useAuthStore } from '@/stores/auth';

const auth = useAuthStore();
const router = useRouter();
const toast = useToast();
const panel = ref();
const switching = ref<string | null>(null);

const companies = computed(() => [...auth.companies].sort((a, b) => Number(b.isDefault) - Number(a.isDefault) || a.name.localeCompare(b.name, 'tr')));
const tenants = computed(() => [...auth.tenantMemberships].sort((a, b) => a.tenantName.localeCompare(b.tenantName, 'tr')));
// The switcher only earns its place when there is somewhere else to go.
const hasChoices = computed(() => companies.value.length > 1 || tenants.value.length > 1 || auth.isGlobalSuperAdmin);

// A stale list only costs a missing entry, so failures stay quiet.
const refresh = () => auth.refreshMemberships().catch(() => undefined);
onMounted(refresh);

function toggle(event: Event) {
    if (!hasChoices.value) return;
    panel.value.toggle(event);
    refresh();
}

async function go(tenantId: string, companyId?: string) {
    const key = companyId ?? tenantId;
    switching.value = key;
    try {
        await auth.exchangeToken(tenantId, companyId);
        panel.value.hide();
        // Reload so every screen and cache starts over in the new tenant or company.
        window.location.assign(router.resolve({ name: 'dashboard' }).href);
    } catch (e) {
        toast.add({ severity: 'error', summary: 'Geçiş yapılamadı', detail: apiErrorMessage(e), life: 6000 });
    } finally {
        switching.value = null;
    }
}

function openAdmin() {
    panel.value.hide();
    router.push({ name: 'admin-tenants' });
}
</script>

<template>
    <button v-if="auth.currentCompanyName" type="button" class="context-switcher" :class="{ 'cursor-default': !hasChoices }"
        :aria-label="hasChoices ? 'Firma veya kiracı değiştir' : undefined" :aria-haspopup="hasChoices ? 'true' : undefined" @click="toggle">
        <i class="pi pi-building"></i>
        <span class="flex flex-col items-start leading-tight">
            <span class="font-medium text-color">{{ auth.currentCompanyName }}</span>
            <span v-if="auth.currentTenantName" class="text-xs">{{ auth.currentTenantName }}</span>
        </span>
        <i v-if="hasChoices" class="pi pi-chevron-down text-xs"></i>
    </button>

    <Popover ref="panel">
        <div class="flex flex-col gap-3 w-72 max-h-[70vh] overflow-auto">
            <section v-if="companies.length > 1">
                <div class="text-xs font-semibold uppercase text-muted-color mb-1 px-2">Firma</div>
                <button v-for="c in companies" :key="c.id" type="button" class="switch-item" :disabled="!!switching || c.id === auth.currentCompanyId"
                    @click="go(auth.currentTenantId!, c.id)">
                    <span class="grow text-left">{{ c.name }}</span>
                    <i v-if="switching === c.id" class="pi pi-spin pi-spinner"></i>
                    <i v-else-if="c.id === auth.currentCompanyId" class="pi pi-check text-primary"></i>
                </button>
            </section>

            <section v-if="tenants.length > 1 || (auth.isGlobalSuperAdmin && tenants.length)">
                <div class="text-xs font-semibold uppercase text-muted-color mb-1 px-2">Kiracı</div>
                <button v-for="t in tenants" :key="t.tenantId" type="button" class="switch-item"
                    :disabled="!!switching || !t.isActive || t.tenantId === auth.currentTenantId" @click="go(t.tenantId)">
                    <span class="grow text-left">
                        {{ t.tenantName }}
                        <span v-if="!t.isActive" class="block text-xs text-muted-color">Askıya alınmış</span>
                    </span>
                    <i v-if="switching === t.tenantId" class="pi pi-spin pi-spinner"></i>
                    <i v-else-if="t.tenantId === auth.currentTenantId" class="pi pi-check text-primary"></i>
                </button>
            </section>

            <section v-if="auth.isGlobalSuperAdmin" class="border-t border-surface pt-2">
                <button type="button" class="switch-item" @click="openAdmin">
                    <i class="pi pi-shield"></i>
                    <span class="grow text-left">Kiracı Yönetimi</span>
                </button>
            </section>
        </div>
    </Popover>
</template>

<style scoped>
.context-switcher {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    padding: 0.25rem 0.75rem;
    border-radius: var(--content-border-radius);
    color: var(--text-color-secondary);
    font-size: 0.875rem;
    background: transparent;
    border: none;
    cursor: pointer;
}
.context-switcher:not(.cursor-default):hover {
    background: var(--surface-hover);
}
.cursor-default {
    cursor: default;
}
.switch-item {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    width: 100%;
    padding: 0.5rem;
    border-radius: var(--content-border-radius);
    background: transparent;
    border: none;
    color: var(--text-color);
    cursor: pointer;
}
.switch-item:hover:not(:disabled) {
    background: var(--surface-hover);
}
.switch-item:disabled {
    cursor: default;
}
.switch-item:disabled:not(:has(.pi-check)) {
    opacity: 0.6;
}
</style>
