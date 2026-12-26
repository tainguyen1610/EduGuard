(() => {
    const sidebar = document.getElementById('workspace-sidebar');
    const toggle = document.querySelector('[data-sidebar]');
    if (sidebar && toggle) {
        function show(open) {
            sidebar.hidden = !open;
            sidebar.closest('.workspace-shell').classList.toggle('nav-closed', !open);
            toggle.setAttribute('aria-expanded', String(open));
            toggle.setAttribute('aria-label', open ? 'Thu gọn điều hướng' : 'Mở điều hướng');
        }
        const narrow = matchMedia('(max-width: 48rem)');
        show(!narrow.matches);
        narrow.addEventListener('change', () => show(!narrow.matches));
        toggle.addEventListener('click', () => show(sidebar.hidden));
    }
    const reveal = document.querySelector('[data-password]');
    reveal?.addEventListener('click', () => {
        const field = document.getElementById(reveal.getAttribute('aria-controls'));
        const visible = field.type === 'password';
        field.type = visible ? 'text' : 'password';
        reveal.setAttribute('aria-pressed', String(visible));
        reveal.setAttribute('aria-label', visible ? 'Ẩn mật khẩu' : 'Hiện mật khẩu');
    });
    document.querySelector('[data-print]')?.addEventListener('click', () => window.print());
    document.addEventListener('submit', e => {
        if (!e.defaultPrevented && e.target instanceof HTMLFormElement) e.target.setAttribute('aria-busy', 'true');
    });
    window.addEventListener('pageshow', () => document.querySelectorAll('form[aria-busy]').forEach(form => form.removeAttribute('aria-busy')));
    document.querySelectorAll('[data-list-tools]').forEach(tools => {
        const rows = Array.from(document.querySelectorAll('[data-list-item]'));
        if (!rows.length) return;
        tools.hidden = false;
        const search = tools.querySelector('[data-list-search]');
        const status = tools.querySelector('[data-list-status]');
        const prev = tools.querySelector('[data-prev]');
        const next = tools.querySelector('[data-next]');
        let page = 0;
        function render() {
            const query = search?.value.trim().toLocaleLowerCase('vi') || '';
            const filtered = rows.filter(row => row.textContent.toLocaleLowerCase('vi').includes(query)
                && (!status?.value || row.dataset.status === status.value));
            const pages = Math.ceil(filtered.length / 10);
            const visible = new Set(filtered.slice(page * 10, (page + 1) * 10));
            rows.forEach(row => { row.hidden = !visible.has(row); });
            prev.disabled = page === 0;
            next.disabled = page + 1 >= pages;
            tools.querySelector('[data-list-count]').textContent = pages ? 'Trang ' + (page + 1) + ' / ' + pages : 'Không có kết quả phù hợp.';
        }
        function reset() { page = 0; render(); }
        search?.addEventListener('input', reset);
        status?.addEventListener('change', reset);
        prev.addEventListener('click', () => { page--; render(); });
        next.addEventListener('click', () => { page++; render(); });
        render();
    });
})();
