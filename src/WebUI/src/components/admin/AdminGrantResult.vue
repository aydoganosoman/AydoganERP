<script setup lang="ts">
import { computed, ref } from 'vue';
import { formatDate, invitationLink, type TenantAdminGrant } from '@/lib/tenants';

const props = withDefaults(defineProps<{ grant: TenantAdminGrant; emailDispatched?: boolean }>(), {
    emailDispatched: false
});

const link = computed(() => (props.grant.invitationToken ? invitationLink(props.grant.invitationToken) : ''));
const copied = ref(false);

async function copy() {
    await navigator.clipboard.writeText(link.value);
    copied.value = true;
    setTimeout(() => (copied.value = false), 2000);
}
</script>

<template>
    <Message v-if="grant.addedExistingUser" severity="success">
        <span class="font-medium">{{ grant.email }}</span> zaten kayıtlı bir kullanıcı; kiracı yöneticisi (TenantAdmin) olarak hemen eklendi.
        <template v-if="emailDispatched">
            SMTP etkinse hoş geldin bilgilendirme e-postası gönderilir; kullanıcı mevcut şifresiyle giriş yapıp kiracıyı seçebilir.
        </template>
        <template v-else>
            Kendi şifresiyle giriş yapıp kiracıyı seçebilir.
        </template>
    </Message>
    <div v-else class="flex flex-col gap-3">
        <Message severity="info">
            <span class="font-medium">{{ grant.email }}</span> için kiracı yöneticisi (TenantAdmin) daveti oluşturuldu.
            <template v-if="emailDispatched">
                SMTP yapılandırıldıysa hoş geldin ve davet e-postası kuyruğa alındı; dilerseniz aşağıdaki bağlantıyı doğrudan da paylaşabilirsiniz.
            </template>
            <template v-else>
                Sistem e-posta göndermez: bağlantıyı kopyalayıp kişiye iletin. Kişi bağlantıdan şifresini belirleyerek kiracıya katılır.
            </template>
        </Message>
        <div class="flex gap-2">
            <InputText :value="link" readonly class="grow font-mono text-sm" aria-label="Davet bağlantısı" @focus="($event.target as HTMLInputElement).select()" />
            <Button :icon="copied ? 'pi pi-check' : 'pi pi-copy'" :label="copied ? 'Kopyalandı' : 'Kopyala'" severity="secondary" @click="copy" />
        </div>
        <small class="text-muted-color">
            Bağlantı yalnızca şimdi gösterilir ve {{ formatDate(grant.invitationExpiresAt ?? '') }} tarihine kadar geçerlidir.
            Kaybolursa kiracı detayından yeni bağlantı oluşturabilirsiniz; eskisi geçersiz olur.
        </small>
    </div>
</template>
