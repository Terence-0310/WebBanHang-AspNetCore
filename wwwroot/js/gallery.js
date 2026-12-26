// Bộ ảnh sản phẩm: tô viền ảnh nhỏ đang xem và phóng to ảnh
(() => {
    const carousel = document.getElementById('productImages');
    if (!carousel) return;
    const thumbs = document.querySelectorAll('.gallery-thumbs .thumb');
    carousel.addEventListener('slide.bs.carousel', event => {
        thumbs.forEach((thumb, index) => thumb.classList.toggle('active', index === event.to));
    });
    const zoom = document.getElementById('imageZoom');
    zoom.addEventListener('show.bs.modal', event => {
        const source = event.relatedTarget?.querySelector('img');
        if (source) zoom.querySelector('.modal-content img').src = source.src;
    });
})();
