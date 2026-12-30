// Hành vi dùng chung cho trang khách hàng và trang quản trị.
// Mọi chức năng vẫn chạy khi tắt JavaScript: các form gửi và tải lại trang như bình thường.
(() => {
    const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;

    // ----- Đầu trang đổ bóng khi cuộn -----
    const header = document.querySelector('.site-header');
    const onScroll = () => header?.classList.toggle('scrolled', scrollY > 8);
    addEventListener('scroll', onScroll, { passive: true });
    onScroll();

    // ----- Banner: thanh tiến trình (CSS) chạy đầy thì sang ảnh kế, nên rê chuột làm dừng thanh là banner cũng dừng theo -----
    const hero = document.getElementById('hero');
    if (hero) {
        const carousel = new bootstrap.Carousel(hero, { interval: false, ride: false, pause: false });
        const dots = [...hero.querySelectorAll('.hero-nav button')];
        hero.addEventListener('slide.bs.carousel', event => dots.forEach((dot, i) => {
            dot.classList.toggle('active', i === event.to);
            dot.toggleAttribute('aria-current', i === event.to);
        }));
        hero.addEventListener('animationend', event => { if (event.animationName === 'progress') carousel.next(); });
        // Máy tắt hiệu ứng động thì không có thanh tiến trình: dùng hẹn giờ, ảnh chỉ mờ dần chứ không di chuyển
        if (calm) {
            let timer;
            const isPaused = () => document.hidden || hero.matches(':has(:focus-visible)') || (matchMedia('(hover: hover)').matches && hero.matches(':hover'));
            const wait = () => {
                clearTimeout(timer);
                timer = setTimeout(() => isPaused() ? wait() : carousel.next(), 5000);
            };
            hero.addEventListener('slid.bs.carousel', wait);
            wait();
        }
        // Kéo chuột ngang để chuyển (điện thoại: Bootstrap đã hỗ trợ vuốt)
        let startX = null, dragged = false;
        hero.addEventListener('dragstart', event => event.preventDefault());
        hero.addEventListener('pointerdown', event => {
            dragged = false;
            startX = event.pointerType === 'mouse' && event.button === 0 ? event.clientX : null;
        });
        addEventListener('pointerup', event => {
            if (startX === null) return;
            const distance = event.clientX - startX;
            startX = null;
            if (Math.abs(distance) < 50) return;
            dragged = true;
            if (distance < 0) carousel.next(); else carousel.prev();
        });
        // Vừa kéo xong thì không tính là bấm vào sản phẩm
        hero.addEventListener('click', event => { if (dragged) event.preventDefault(); dragged = false; }, true);
    }

    // ----- Hiện dần khi cuộn tới; phần đang thấy sẵn thì giữ nguyên để không bị nháy -----
    if (!calm && 'IntersectionObserver' in window) {
        const observer = new IntersectionObserver(entries => {
            entries.filter(e => e.isIntersecting).forEach((entry, order) => {
                entry.target.style.setProperty('--order', order);
                entry.target.classList.add('revealed');
                entry.target.classList.remove('will-reveal');
                observer.unobserve(entry.target);
            });
        }, { rootMargin: '0px 0px -40px' });
        document.querySelectorAll('[data-reveal]').forEach(item => {
            if (item.getBoundingClientRect().top < innerHeight) return;
            item.classList.add('will-reveal');
            observer.observe(item);
        });
    }

    // ----- Ảnh thẻ sản phẩm phóng thành ảnh lớn ở trang chi tiết -----
    document.addEventListener('click', event => {
        const card = event.target.closest('.product-card a')?.closest('.product-card');
        if (!card || event.ctrlKey || event.metaKey || event.shiftKey) return;
        document.querySelectorAll('.gallery .carousel').forEach(g => g.style.viewTransitionName = 'none');   // tên không được trùng
        card.querySelector('.media').style.viewTransitionName = 'product-photo';
    });
    addEventListener('pageshow', () => {
        document.querySelectorAll('.media, .gallery .carousel').forEach(m => m.style.viewTransitionName = '');
        document.querySelectorAll('.btn.loading').forEach(b => b.classList.remove('loading'));
    });

    // ----- Thông báo nổi -----
    function notify(message, isError = false, link = null) {
        const stack = document.querySelector('.toast-stack');
        if (!stack) return;
        const note = document.createElement('div');
        note.className = 'toast-note' + (isError ? ' error' : '');
        const text = document.createElement('span');
        text.textContent = message;
        note.append(text);
        if (link) {
            const anchor = document.createElement('a');
            anchor.href = link;
            anchor.textContent = 'Xem giỏ hàng';
            note.append(anchor);
        }
        while (stack.children.length > 2) stack.firstChild.remove();
        stack.append(note);
        setTimeout(() => {
            note.classList.add('leaving');
            setTimeout(() => note.remove(), 260);
        }, 4000);
    }

    // ----- Hộp xác nhận thay cho confirm() của trình duyệt -----
    function ask(message) {
        return new Promise(resolve => {
            const box = document.createElement('dialog');
            box.className = 'confirm-box';
            box.innerHTML = '<p></p><form method="dialog"><button class="btn btn-outline-secondary" value="no">Không</button><button class="btn btn-primary" value="yes">Đồng ý</button></form>';
            box.querySelector('p').textContent = message;
            box.addEventListener('close', () => { resolve(box.returnValue === 'yes'); box.remove(); });
            document.body.append(box);
            box.showModal();
        });
    }

    // ----- Giỏ hàng -----
    const cartLink = document.querySelector('.cart-link');
    function setCartCount(count) {
        const badge = cartLink?.querySelector('.cart-count');
        if (!badge) return;
        const changed = badge.textContent !== String(count);
        badge.textContent = count;
        badge.hidden = count === 0;
        cartLink.setAttribute('aria-label', `Giỏ hàng, ${count} sản phẩm`);
        if (!changed) return;
        cartLink.classList.remove('bump');
        void cartLink.offsetWidth;   // buộc trình duyệt chạy lại animation
        cartLink.classList.add('bump');
    }
    // Ảnh sản phẩm bay về biểu tượng giỏ hàng
    function flyToCart(form) {
        const image = form.closest('.product-card')?.querySelector('.media img') ?? document.querySelector('.gallery .carousel-item.active img');
        if (calm || !image || !cartLink) return Promise.resolve();
        const from = image.getBoundingClientRect(), to = cartLink.getBoundingClientRect();
        const size = Math.min(from.width, from.height, 160);
        const ghost = image.cloneNode();
        ghost.removeAttribute('class');
        Object.assign(ghost.style, {
            position: 'fixed', zIndex: 1090, width: size + 'px', height: size + 'px', objectFit: 'cover', borderRadius: '14px', pointerEvents: 'none',
            left: from.left + (from.width - size) / 2 + 'px', top: from.top + (from.height - size) / 2 + 'px'
        });
        document.body.append(ghost);
        const x = to.left + 20 - (from.left + from.width / 2), y = to.top + to.height / 2 - (from.top + from.height / 2);
        return ghost.animate([
            { transform: 'none', opacity: 1 },
            { transform: `translate(${x * .5}px, ${y * .5 - 60}px) scale(.6)`, opacity: .95, offset: .5 },
            { transform: `translate(${x}px, ${y}px) scale(.12)`, opacity: .3 }
        ], { duration: 650, easing: 'cubic-bezier(.4, 0, .3, 1)' }).finished.finally(() => ghost.remove());
    }
    async function addToCart(form, button) {
        if (button.classList.contains('loading')) return;
        button.classList.add('loading');
        try {
            const response = await fetch(form.action, { method: 'POST', body: new FormData(form), headers: { 'X-Requested-With': 'XMLHttpRequest' } });
            if (!response.ok) throw new Error(response.status);
            const result = await response.json();
            button.classList.remove('loading');
            if (result.ok) await flyToCart(form);
            setCartCount(result.count);
            notify(result.message, !result.ok, cartLink?.href);
        } catch {
            notify('Chưa thêm được vào giỏ. Hãy tải lại trang rồi thử lại.', true);
        } finally {
            button.classList.remove('loading');
        }
    }
    // Gửi form rồi thay khối #cart (trang giỏ hàng) hoặc #checkout-summary (trang đặt hàng) bằng nội dung mới từ máy chủ.
    // Các yêu cầu chạy lần lượt để số lượng cuối cùng luôn đúng.
    let queue = Promise.resolve();
    function sendCartForm(form) {
        const body = new FormData(form);
        const focusId = document.activeElement?.id;
        const regionId = form.closest('#cart, #checkout-summary').id;
        document.getElementById(regionId).classList.add('busy');
        if ('remove' in form.dataset && !calm) form.closest('.cart-line').classList.add('leaving');
        queue = queue.then(async () => {
            try {
                const [response] = await Promise.all([fetch(form.action, { method: 'POST', body }), new Promise(r => setTimeout(r, 'remove' in form.dataset && !calm ? 250 : 0))]);
                if (!response.ok) throw new Error(response.status);
                const page = new DOMParser().parseFromString(await response.text(), 'text/html');
                const region = page.getElementById(regionId);
                if (!region) throw new Error('missing region');
                document.getElementById(regionId).replaceWith(region);
                setCartCount(Number(page.querySelector('.cart-count')?.textContent ?? 0));
                initSteppers(region);
                if (focusId) document.getElementById(focusId)?.focus();
            } catch {
                location.href = cartLink.href;   // tải lại để hiện đúng trạng thái thật của giỏ
            }
        });
    }

    // ----- Nút tăng/giảm số lượng -----
    function updateStepper(stepper) {
        const input = stepper.querySelector('input'), value = Number(input.value);
        stepper.querySelector('[data-step="-1"]').disabled = value <= Number(input.min);
        stepper.querySelector('[data-step="1"]').disabled = value >= Number(input.max);
    }
    function initSteppers(root) { root.querySelectorAll('[data-stepper]').forEach(updateStepper); }
    initSteppers(document);
    document.addEventListener('click', event => {
        const button = event.target.closest('[data-step]');
        if (!button) return;
        const stepper = button.closest('[data-stepper]'), input = stepper.querySelector('input');
        input.value = Math.min(Number(input.max), Math.max(Number(input.min), (Number(input.value) || 0) + Number(button.dataset.step)));
        updateStepper(stepper);
        input.dispatchEvent(new Event('change', { bubbles: true }));
    });

    // ----- Tự gửi form khi đổi lựa chọn (sắp xếp, số lượng); chờ một chút để gộp nhiều lần bấm liên tiếp -----
    const timers = new WeakMap();
    document.addEventListener('change', event => {
        const stepper = event.target.closest('[data-stepper]');
        if (stepper) updateStepper(stepper);
        const form = event.target.closest('form[data-auto-submit]');
        if (!form) return;
        clearTimeout(timers.get(form));
        timers.set(form, setTimeout(() => { if (form.isConnected) form.requestSubmit(); }, stepper ? 350 : 0));
    });

    document.addEventListener('submit', async event => {
        const form = event.target;
        if (event.defaultPrevented) return;
        if (form.dataset.confirm && !form.dataset.confirmed) {
            event.preventDefault();
            if (await ask(form.dataset.confirm)) {
                form.dataset.confirmed = 'yes';
                form.requestSubmit(event.submitter);
                delete form.dataset.confirmed;
            }
            return;
        }
        if ('cartForm' in form.dataset) {
            event.preventDefault();
            sendCartForm(form);
        } else if ('cartAdd' in form.dataset && event.submitter?.name !== 'buyNow') {
            event.preventDefault();
            addToCart(form, event.submitter ?? form.querySelector('[type=submit]'));
        }
    });

    // ----- Gợi ý tìm kiếm -----
    const search = document.querySelector('.site-search[data-suggest]');
    if (search) {
        const input = search.querySelector('[type=search]'), box = search.querySelector('.suggest-box');
        let timer, request;
        const hide = () => { clearTimeout(timer); request?.abort(); box.hidden = true; };
        input.addEventListener('input', () => {
            clearTimeout(timer);
            request?.abort();
            if (input.value.trim().length < 2) { box.hidden = true; return; }
            timer = setTimeout(async () => {
                request = new AbortController();
                try {
                    const response = await fetch(`${search.dataset.suggest}?keyword=${encodeURIComponent(input.value)}`, { signal: request.signal });
                    if (!response.ok) return;
                    box.innerHTML = await response.text();   // HTML do Razor tạo nên đã được mã hóa an toàn
                    box.hidden = !box.innerHTML.trim();
                } catch { /* đã gõ tiếp hoặc mất mạng: bỏ qua, vẫn tìm được bằng nút Tìm */ }
            }, 220);
        });
        search.addEventListener('keydown', event => {
            if (event.key === 'Escape') { hide(); input.focus(); return; }
            if (box.hidden || !['ArrowDown', 'ArrowUp'].includes(event.key)) return;
            event.preventDefault();
            const items = [input, ...box.querySelectorAll('a')];
            const step = event.key === 'ArrowDown' ? 1 : -1;
            items[(items.indexOf(document.activeElement) + step + items.length) % items.length].focus();
        });
        document.addEventListener('click', event => { if (!search.contains(event.target)) hide(); });
        search.addEventListener('focusout', event => { if (event.relatedTarget && !search.contains(event.relatedTarget)) hide(); });
    }

    // ----- Trang quản trị: gắn tên cột cho từng ô để bảng đọc được trên điện thoại -----
    document.querySelectorAll('.admin-main .table').forEach(table => {
        const labels = [...table.querySelectorAll('thead th')].map(th => th.textContent.trim());
        table.querySelectorAll('tbody tr').forEach(row => [...row.cells].forEach((cell, i) => cell.dataset.label = labels[i] ?? ''));
    });
})();
