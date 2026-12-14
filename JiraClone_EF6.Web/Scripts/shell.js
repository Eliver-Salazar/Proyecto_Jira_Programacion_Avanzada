(function () {
    'use strict';
    const byId = id => document.getElementById(id);
    const body = document.body, side = byId('jx-side'), toggle = byId('jx-toggle');
    const close = byId('jx-close'), account = byId('jx-account'), shade = byId('jx-shade');
    const mobile = window.matchMedia('(max-width:900px)');
    let mini = false;
    try { mini = localStorage.getItem('jc.rail') === 'mini'; } catch (_) { }
    function show(open) {
        open = open && mobile.matches;
        body.classList.toggle('jx-mini', mini && !mobile.matches);
        body.classList.toggle('jx-open', open);
        shade.hidden = !open;
        toggle.setAttribute('aria-expanded', String(mobile.matches ? open : !mini));
        toggle.setAttribute('title', mobile.matches ? 'Abrir menú' : mini ? 'Expandir menú' : 'Contraer menú');
        document.querySelector('.jx-top').inert = open;
        byId('contenido').inert = open;
        if (open) close.focus();
    }
    function dismiss() { show(false); toggle.focus(); }
    toggle.onclick = function () {
        if (!mobile.matches) {
            mini = !mini;
            try { localStorage.setItem('jc.rail', mini ? 'mini' : 'full'); } catch (_) { }
        }
        show(mobile.matches);
    };
    close.onclick = shade.onclick = dismiss;
    mobile.addEventListener('change', () => show(false));
    document.addEventListener('click', e => {
        if (!account.contains(e.target)) account.open = false;
    });
    document.addEventListener('keydown', e => {
        if (e.key === 'Escape') {
            if (account.open) { account.open = false; account.querySelector('summary').focus(); }
            if (body.classList.contains('jx-open')) dismiss();
        }
        if (e.key === 'Tab' && body.classList.contains('jx-open')) {
            const list = side.querySelectorAll('a,button');
            if (e.shiftKey && document.activeElement === list[0]) {
                e.preventDefault(); list[list.length - 1].focus();
            } else if (!e.shiftKey && document.activeElement === list[list.length - 1]) {
                e.preventDefault(); list[0].focus();
            }
        }
    });
    show(false);
    async function read(url) {
        const res = await fetch(url, {
            cache: 'no-store', credentials: 'same-origin',
            headers: { 'X-Requested-With': 'XMLHttpRequest' }
        });
        if (!res.ok || res.redirected) throw new Error('Datos no disponibles');
        return res.json();
    }
    const bell = byId('jx-notices'), badge = bell.querySelector('b');
    async function count() {
        try {
            const data = await read(bell.dataset.count);
            if (!Number.isInteger(data.count)) return;
            badge.hidden = data.count === 0;
            badge.textContent = data.count > 99 ? '99+' : data.count;
            bell.title = 'Mis notificaciones · ' + data.count + ' sin leer';
            bell.setAttribute('aria-label', bell.title);
        } catch (_) {
            badge.hidden = true;
            bell.title = 'Mis notificaciones';
            bell.setAttribute('aria-label', bell.title);
        }
    }
    count();
    document.addEventListener('visibilitychange', () => { if (!document.hidden) count(); });
    const shortcuts = byId('jx-links');
    read(shortcuts.dataset.source).then(projects => {
        projects.forEach(project => {
            const link = document.createElement('a'), initial = document.createElement('b');
            const label = document.createElement('span');
            link.href = project.url;
            link.title = project.key + ' · ' + project.name;
            link.setAttribute('aria-label', link.title);
            initial.textContent = project.key.slice(0, 1).toUpperCase();
            label.textContent = project.name;
            link.append(initial, label); shortcuts.appendChild(link);
        });
        shortcuts.hidden = projects.length === 0;
    }).catch(() => { shortcuts.hidden = true; });
    document.querySelectorAll('.jx-note time').forEach(el => {
        const date = new Date(el.dateTime);
        if (!isNaN(date.getTime())) el.textContent = date.toLocaleString('es-CR', { dateStyle: 'medium', timeStyle: 'short' });
    });
})();