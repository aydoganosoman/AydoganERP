import { ref } from 'vue';
import { useToast } from 'primevue/usetoast';
import api from '@/lib/axios';
import { errorMessage } from '@/lib/einvoice';

interface StockDocument {
    status: 'Pending' | 'Posted' | 'SettingOff' | 'Cancelled' | 'CoveredByDespatches';
    warnings: string[];
    enabled: boolean;
}

/**
 * What an issued document did to stock. The inventory module acts on it a moment after the document is issued,
 * so the answer is asked for separately.
 */
export function useDocumentStock(sourceType: 'Invoice' | 'Despatch') {
    const toast = useToast();
    const completingStock = ref(false);

    function showStockWarnings(warnings: string[]) {
        if (!warnings.length) return;
        toast.add({ severity: 'warn', summary: 'Stok uyarısı', detail: warnings.join('  ·  '), life: 12000 });
    }

    // Shows shortages and units the product card lacks, once the inventory module has handled the document.
    async function followStock(id: string) {
        for (let attempt = 0; attempt < 15; attempt++) {
            await new Promise((resolve) => setTimeout(resolve, 700));
            try {
                const { data } = await api.get<StockDocument>(`/stock-documents/${sourceType}/${id}`);
                if (data.status !== 'Pending') {
                    showStockWarnings(data.warnings);
                    return;
                }
            } catch {
                return; // The document is issued; a user who may not read stock just gets no warnings.
            }
        }
        toast.add({ severity: 'info', summary: 'Stok henüz güncellenmedi', detail: 'Belge kesildi; stok hareketi birazdan oluşacak.', life: 8000 });
    }

    // Posts the stock of an issued document that has none yet, or only some of its products (e.g. after a unit was added to a card).
    async function completeStock(id: string) {
        completingStock.value = true;
        try {
            const { data } = await api.post<StockDocument>(`/stock-documents/${sourceType}/${id}/apply`);
            if (!data.enabled) {
                toast.add({ severity: 'info', summary: 'Stok hareketi oluşmadı', detail: 'Firma ayarlarında "Belgeler stoğu etkilesin" kapalı.', life: 8000 });
            } else if (data.status === 'Pending') {
                toast.add({ severity: 'info', summary: 'Stok kaydı yok', detail: 'Stok modülünde bu belgenin kaydı yok; henüz işleniyor olabilir.', life: 8000 });
            } else if (data.status === 'CoveredByDespatches') {
                toast.add({ severity: 'info', summary: 'Stok irsaliyelerle hareket etti', detail: 'Bu faturanın stok hareketi, faturalanan irsaliyelerde oluştu.', life: 8000 });
            } else if (data.warnings.length) {
                showStockWarnings(data.warnings);
            } else {
                toast.add({ severity: 'success', summary: 'Stok hareketleri güncel.', life: 4000 });
            }
        } catch (error) {
            toast.add({ severity: 'error', summary: 'Stok hareketi tamamlanamadı', detail: errorMessage(error), life: 8000 });
        } finally {
            completingStock.value = false;
        }
    }

    return { completingStock, completeStock, followStock };
}
