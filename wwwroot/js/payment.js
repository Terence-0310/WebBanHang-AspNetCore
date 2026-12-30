// Trang mã QR: hỏi máy chủ mỗi 4 giây, có thay đổi thì tải lại để máy chủ chuyển đến trang phù hợp
(() => {
    const box = document.getElementById('pay');
    setInterval(async () => {
        if (document.hidden) return;
        try {
            const response = await fetch(box.dataset.status);
            if (!response.ok || response.redirected) return;
            const status = await response.json();
            if (!status.waiting || status.paid !== Number(box.dataset.paid)) location.reload();
        } catch { /* mất mạng: lần sau thử lại */ }
    }, 4000);
    box.querySelectorAll('[data-copy]').forEach(button => button.addEventListener('click', async () => {
        try {
            await navigator.clipboard.writeText(button.dataset.copy);
            button.textContent = 'Đã chép';
        } catch { button.textContent = 'Không chép được'; }
        setTimeout(() => button.textContent = 'Sao chép', 1800);
    }));
})();
