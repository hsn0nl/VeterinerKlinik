// İstemci tarafı fotoğraf önizleme, boyut/uzantı kontrolü ve canlı tablo filtreleme yardımcıları

document.addEventListener('DOMContentLoaded', () => {
    // Fotoğraf seçildiğinde canlı önizleme ve istemci tarafı boyut/uzantı doğrulaması
    document.querySelectorAll('input[type="file"][data-photo-preview]').forEach((input) => {
        const previewSel = input.getAttribute('data-photo-preview');
        const msgSel = input.getAttribute('data-photo-error');
        const previewEl = previewSel ? document.querySelector(previewSel) : null;
        const msgEl = msgSel ? document.querySelector(msgSel) : null;
        const allowed = ['.jpg', '.jpeg', '.png', '.webp'];
        const maxBytes = 3 * 1024 * 1024;

        input.addEventListener('change', () => {
            if (msgEl) msgEl.textContent = '';
            const file = input.files && input.files[0];
            if (!file) return;

            const lower = file.name.toLowerCase();
            const validExt = allowed.some(ext => lower.endsWith(ext));
            if (!validExt) {
                if (msgEl) msgEl.textContent = 'Yalnızca .jpg, .jpeg, .png veya .webp dosyaları seçebilirsiniz.';
                input.value = '';
                return;
            }
            if (file.size > maxBytes) {
                if (msgEl) msgEl.textContent = 'Dosya boyutu 3 MB sınırını aşamaz.';
                input.value = '';
                return;
            }

            if (previewEl) {
                const reader = new FileReader();
                reader.onload = (e) => {
                    previewEl.innerHTML = `<img src="${e.target.result}" alt="Önizleme" />`;
                };
                reader.readAsDataURL(file);
            }
        });
    });

    // Canlı tablo arama kutusu
    document.querySelectorAll('[data-table-filter]').forEach((input) => {
        const targetSel = input.getAttribute('data-table-filter');
        const table = targetSel ? document.querySelector(targetSel) : null;
        if (!table) return;

        input.addEventListener('input', () => {
            const q = input.value.trim().toLocaleLowerCase('tr-TR');
            table.querySelectorAll('tbody tr').forEach((row) => {
                const text = row.textContent.toLocaleLowerCase('tr-TR');
                row.style.display = text.includes(q) ? '' : 'none';
            });
        });
    });
});
