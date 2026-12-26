// Nút Hiện/Ẩn mật khẩu ở trang đăng nhập và đăng ký
document.querySelectorAll('[data-toggle-password]').forEach(button => {
    button.addEventListener('click', () => {
        const input = button.parentElement.querySelector('input');
        const show = input.type === 'password';
        input.type = show ? 'text' : 'password';
        button.textContent = show ? 'Ẩn' : 'Hiện';
        button.setAttribute('aria-pressed', show);
        input.focus();
    });
});
// Email đã điền sẵn: đưa con trỏ vào ô mật khẩu
if (document.querySelector('#account [name="Input.Email"]')?.value) document.querySelector('#account [name="Input.Password"]').focus();
