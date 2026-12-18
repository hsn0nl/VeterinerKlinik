// İstemci tarafı fotoğraf önizleme, canlı tablo filtreleme, ortak aksiyon/modal yöneticisi ve mobil kart-tablo dönüştürücüsü

window.applyMobileTableLabels = function (root, force) {
    if (!force && !window.matchMedia('(max-width: 767.98px)').matches) {
        return;
    }
    const scope = root || document;
    scope.querySelectorAll('table.table').forEach((table) => {
        const headers = Array.from(table.querySelectorAll('thead th')).map((th) => {
            const clone = th.cloneNode(true);
            clone.querySelectorAll('i, svg, .bi').forEach((el) => el.remove());
            return clone.textContent.replace(/\s+/g, ' ').trim();
        });

        if (headers.length === 0) return;

        table.classList.add('pk-mobile-cards');

        table.querySelectorAll('tbody tr').forEach((tr) => {
            const cells = Array.from(tr.children).filter((el) => el.tagName === 'TD');
            cells.forEach((td, idx) => {
                if (td.hasAttribute('colspan')) return;
                const label = headers[idx] || '';
                td.setAttribute('data-label', label);

                const hasControls = td.querySelector('a.btn, button, form');
                const lower = label.toLocaleLowerCase('tr-TR');
                if (hasControls && (lower.includes('işlem') || lower.includes('sil') || label === '')) {
                    td.classList.add('pk-actions');
                    return;
                }

                // Çoklu iç elemanların mobilde yan yana sıkışmaması için tek bir sarmalayıcıya al
                if (!td.querySelector(':scope > .pk-cell-value') && td.children.length > 1) {
                    const wrap = document.createElement('div');
                    wrap.className = 'pk-cell-value';
                    const onlyBadges = Array.from(td.children).every((c) => c.classList && c.classList.contains('badge'));
                    if (onlyBadges) wrap.classList.add('pk-cell-badges');
                    while (td.firstChild) {
                        wrap.appendChild(td.firstChild);
                    }
                    td.appendChild(wrap);
                }
            });
        });
    });
};

document.addEventListener('DOMContentLoaded', () => {
    const mobileMq = window.matchMedia('(max-width: 767.98px)');
    if (mobileMq.matches) {
        window.applyMobileTableLabels(document, true);
    }
    mobileMq.addEventListener('change', (e) => {
        if (e.matches) {
            window.applyMobileTableLabels(document, true);
        }
    });

    // Tek ortak gizli <form method="post"> üzerinden satır aksiyonlarını (Onayla / Sil) güvenli şekilde gönder
    document.addEventListener('click', (event) => {
        const postBtn = event.target.closest('[data-post-form][data-post-url]');
        if (postBtn) {
            const confirmMsg = postBtn.getAttribute('data-confirm');
            if (confirmMsg && !window.confirm(confirmMsg)) {
                return;
            }
            const formSelector = postBtn.getAttribute('data-post-form');
            const form = formSelector ? document.querySelector(formSelector) : null;
            if (!form) return;
            form.setAttribute('action', postBtn.getAttribute('data-post-url') || '');
            form.submit();
            return;
        }

        const modalBtn = event.target.closest('[data-modal-target][data-form-action]');
        if (modalBtn) {
            const modalSel = modalBtn.getAttribute('data-modal-target');
            const modalEl = modalSel ? document.querySelector(modalSel) : null;
            if (!modalEl) return;

            const form = modalEl.querySelector('form');
            if (form) {
                form.setAttribute('action', modalBtn.getAttribute('data-form-action') || '');
            }

            const titleText = modalBtn.getAttribute('data-modal-title');
            const titleEl = modalEl.querySelector('.modal-title');
            if (titleEl && titleText) {
                titleEl.textContent = titleText;
            }

            const fieldName = modalBtn.getAttribute('data-modal-field');
            if (fieldName && form) {
                const fieldEl = form.querySelector(`[name="${fieldName}"]`);
                if (fieldEl) {
                    fieldEl.value = modalBtn.getAttribute('data-modal-value') || '';
                }
            }

            if (window.bootstrap && window.bootstrap.Modal) {
                window.bootstrap.Modal.getOrCreateInstance(modalEl).show();
            }
        }
    });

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
            const validExt = allowed.some((ext) => lower.endsWith(ext));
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
