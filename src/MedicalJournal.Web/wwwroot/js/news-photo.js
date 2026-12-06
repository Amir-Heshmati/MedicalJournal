document.querySelectorAll('[data-news-photo]').forEach(fields => {
    const form = fields.closest('form');
    const kind = form.querySelector('[name="Kind"]');
    const input = fields.querySelector('[data-photo-input]');
    const description = fields.querySelector('[data-photo-alt]');
    const preview = fields.querySelector('[data-photo-preview]');
    let reader;

    function syncKind() {
        const isArticle = kind?.value === 'Article';
        form.querySelectorAll('[data-news-only]').forEach(section => {
            section.hidden = isArticle;
            section.disabled = isArticle;
        });
    }

    function showPreview() {
        reader?.abort();
        preview.hidden = true;
        preview.removeAttribute('src');
        const file = input.files[0];
        if (!file || !['image/jpeg', 'image/png'].includes(file.type) || file.size > 3 * 1024 * 1024)
            return;

        reader = new FileReader();
        reader.addEventListener('load', () => { preview.src = reader.result; });
        reader.readAsDataURL(file);
    }

    preview.addEventListener('load', () => { preview.hidden = false; });
    description.addEventListener('input', () => { preview.alt = description.value.trim(); });
    input.addEventListener('change', () => {
        preview.alt = description.value.trim();
        showPreview();
    });
    kind?.addEventListener('change', syncKind);
    syncKind();
});
