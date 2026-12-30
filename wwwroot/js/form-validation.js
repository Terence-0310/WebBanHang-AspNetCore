document.querySelectorAll('form').forEach(form => {
    const fields = Array.from(form.querySelectorAll('input[data-val="true"]:not([type=checkbox]):not([type=hidden]), select[data-val="true"], textarea[data-val="true"]'));
    if (!fields.length) return;
    form.noValidate = true;
    function validate(field) {
        const value = field.value.trim();
        let message = '';
        if (field.dataset.valRequired && !value) message = field.dataset.valRequired;
        else if (value && field.dataset.valNumber && !/^-?\d+(\.\d+)?$/.test(value)) message = field.dataset.valNumber;
        else if (value && field.dataset.valEmail && !/^[^\s@]+@[^\s@]+$/.test(value)) message = field.dataset.valEmail;
        else if (value && field.dataset.valLengthMax && value.length > Number(field.dataset.valLengthMax)) message = field.dataset.valLength;
        else if (value && field.dataset.valLengthMin && value.length < Number(field.dataset.valLengthMin)) message = field.dataset.valLength;
        else if (value && field.dataset.valRegex && !new RegExp(`^(?:${field.dataset.valRegexPattern})$`).test(value)) message = field.dataset.valRegex;
        else if (field.dataset.valEqualto) {
            // data-val-equalto-other="*.Password" -> ô cùng tiền tố, ví dụ Input.Password
            const other = field.dataset.valEqualtoOther.replace('*.', field.name.substring(0, field.name.lastIndexOf('.') + 1));
            const target = form.querySelector(`[name="${other}"]`);
            if (target && target.value !== field.value) message = field.dataset.valEqualto;
        }
        else if (value && field.dataset.valRange && (!Number.isFinite(Number(value)) || Number(value) < Number(field.dataset.valRangeMin) || Number(value) > Number(field.dataset.valRangeMax))) message = field.dataset.valRange;
        const span = Array.from(form.querySelectorAll('[data-valmsg-for]')).find(x => x.dataset.valmsgFor === field.name);
        if (span) {
            span.textContent = message;
            span.classList.toggle('field-validation-error', !!message);
            span.classList.toggle('field-validation-valid', !message);
        }
        field.classList.toggle('input-validation-error', !!message);
        return !message;
    }
    fields.forEach(field => {
        if (field.type !== 'file') {
            field.addEventListener('blur', () => validate(field));
            field.addEventListener('change', () => validate(field));
            // Ô đang báo lỗi thì kiểm tra lại ngay khi gõ để lỗi biến mất đúng lúc
            field.addEventListener('input', () => { if (field.classList.contains('input-validation-error')) validate(field); });
        }
    });
    form.addEventListener('submit', event => {
        const invalid = fields.filter(field => field.type !== 'file' && !validate(field));
        if (invalid.length) { event.preventDefault(); invalid[0].focus(); }
    });
});
