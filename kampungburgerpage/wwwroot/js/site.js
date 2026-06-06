/**
 * Kampung Burger - Custom Confirmation Modals
 * Menggantikan native browser confirm() dengan Bootstrap Modals
 */

// Fungsi untuk membuat HTML Modal secara dinamis jika belum ada
function createConfirmModal() {
    if (document.getElementById('customConfirmModal')) return;

    const modalHtml = `
    <div class="modal fade" id="customConfirmModal" tabindex="-1" aria-labelledby="customConfirmModalLabel" aria-hidden="true">
      <div class="modal-dialog modal-dialog-centered">
        <div class="modal-content rounded-4 border-0 shadow-lg">
          <div class="modal-header border-bottom-0 pt-4 px-4">
            <h5 class="modal-title fw-bold" id="customConfirmModalLabel">Konfirmasi Tindakan</h5>
            <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
          </div>
          <div class="modal-body p-4 text-center">
            <div class="mb-3">
                <i class="bi bi-exclamation-triangle-fill text-warning" style="font-size: 3.5rem;"></i>
            </div>
            <p id="customConfirmMessage" class="fs-5 text-dark px-2"></p>
          </div>
          <div class="modal-footer border-top-0 pb-4 px-4 justify-content-center gap-2">
            <button type="button" class="btn btn-light px-4 py-2 rounded-3 fw-semibold" data-bs-dismiss="modal">Batal</button>
            <button type="button" class="btn btn-danger px-4 py-2 rounded-3 fw-semibold shadow-sm" id="customConfirmBtn">Ya, Lanjutkan</button>
          </div>
        </div>
      </div>
    </div>
    `;
    document.body.insertAdjacentHTML('beforeend', modalHtml);
}

/**
 * Fungsi utama untuk menampilkan konfirmasi
 * @param {string} message Pesan yang akan ditampilkan
 * @param {function} onConfirm Callback saat tombol konfirmasi diklik
 */
function showConfirm(message, onConfirm) {
    createConfirmModal();
    document.getElementById('customConfirmMessage').innerText = message;
    
    const modalEl = document.getElementById('customConfirmModal');
    
    // Pastikan Bootstrap tersedia
    if (typeof bootstrap !== 'undefined') {
        const modal = new bootstrap.Modal(modalEl);
        const confirmBtn = document.getElementById('customConfirmBtn');
        
        // Bersihkan event listener lama dengan clone
        const newConfirmBtn = confirmBtn.cloneNode(true);
        confirmBtn.parentNode.replaceChild(newConfirmBtn, confirmBtn);
        
        newConfirmBtn.addEventListener('click', function() {
            modal.hide();
            onConfirm();
        });
        
        modal.show();
    } else {
        // Fallback ke native jika Bootstrap tidak termuat
        if (confirm(message)) {
            onConfirm();
        }
    }
}

/**
 * Digunakan pada form onsubmit: onsubmit="confirmSubmit(event, this, 'Pesan?')"
 */
function confirmSubmit(event, form, message) {
    event.preventDefault();
    showConfirm(message, function() {
        form.submit();
    });
}

/**
 * Digunakan pada link onclick: onclick="confirmLink(event, this, 'Pesan?')"
 */
function confirmLink(event, link, message) {
    event.preventDefault();
    showConfirm(message, function() {
        window.location.href = link.href;
    });
}
