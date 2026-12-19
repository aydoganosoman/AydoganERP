<script setup lang="ts">
</script>

<template>
    <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen min-w-[100vw] overflow-hidden">
        <div class="flex flex-col items-center justify-center">
            <div style="border-radius: 56px; padding: 0.3rem; background: linear-gradient(180deg, rgba(233, 30, 99, 0.4) 10%, rgba(233, 30, 99, 0) 30%)">
                <div class="w-full bg-surface-0 dark:bg-surface-900 py-20 px-8 sm:px-20 flex flex-col items-center" style="border-radius: 53px">
                    <div class="gap-4 flex flex-col items-center">
                        <div class="flex justify-center items-center border-2 border-pink-500 rounded-full" style="width: 3.2rem; height: 3.2rem">
                            <i class="text-pink-500 pi pi-fw pi-times text-2xl!"></i>
                        </div>
                        <h1 class="text-surface-900 dark:text-surface-0 font-bold text-4xl lg:text-5xl mb-2">Hata Oluştu</h1>
                        <span class="text-muted-color mb-8">Beklenmeyen bir hata oluştu. Lütfen daha sonra tekrar deneyin.</span>
                        <div class="col-span-12 mt-8 text-center">
                            <Button as="router-link" label="Ana Sayfaya Dön" to="/" severity="danger" />
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </div>
</template>
