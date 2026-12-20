// Fiókom: saját kölcsönzések határidővel és fizetéssel, mentett kártyák.
let me = null;

function sorUres(tbody, oszlopok, szoveg) {
    tbody.replaceChildren(el('tr', {}, el('td', { colSpan: oszlopok, className: 'ures', textContent: szoveg })));
}

function fizetveJelveny(r) {
    return el('span', { className: 'jelveny ' + (r.fizetve ? 'jelveny-ok' : 'jelveny-var'), textContent: r.fizetve ? 'Fizetve' : 'Fizetendő' });
}

async function kolcsonzesekBetolt() {
    const aktivTabla = document.getElementById('aktivTabla');
    const korabbiTabla = document.getElementById('korabbiTabla');
    let lista;
    try {
        // admin mindenkiét megkapja, itt csak a sajátját mutatjuk
        lista = (await api('/api/rentals')).filter(r => r.userId === me.id);
    } catch (err) {
        sorUres(aktivTabla, 8, err.message);
        return;
    }

    const aktiv = lista.filter(r => !r.vegDatum);
    const korabbi = lista.filter(r => r.vegDatum);
    const lejart = aktiv.filter(r => hatralevo(r.hatarido).lejart);

    document.getElementById('sAktiv').textContent = aktiv.length;
    document.getElementById('sFizetendo').textContent = ft(lista.filter(r => !r.fizetve).reduce((s, r) => s + r.osszeg, 0));
    document.getElementById('sLejart').textContent = lejart.length;
    document.getElementById('sLejart').parentElement.classList.toggle('stat-figyelem', lejart.length > 0);
    document.getElementById('sOsszes').textContent = ft(lista.reduce((s, r) => s + r.osszeg, 0));

    if (aktiv.length === 0) sorUres(aktivTabla, 8, 'Nincs aktív kölcsönzésed.');
    else aktivTabla.replaceChildren(...aktiv.map(r => {
        const h = hatralevo(r.hatarido);
        const gomb = el('button', { className: 'gomb gomb-kicsi', type: 'button', textContent: 'Visszahozom' });
        gomb.addEventListener('click', () => visszahoz(r, gomb));
        return el('tr', {},
            el('td', { textContent: r.megnevezes }),
            el('td', { textContent: datum(r.kezdoDatum) }),
            el('td', { textContent: datum(r.hatarido) }),
            el('td', { className: h.lejart ? 'keses' : '', textContent: h.szoveg }),
            el('td', { textContent: r.fizetesiAdat }),
            el('td', { className: 'szam', textContent: ft(r.osszeg) }),
            el('td', {}, fizetveJelveny(r)),
            el('td', { className: 'muveletek' }, gomb));
    }));

    if (korabbi.length === 0) sorUres(korabbiTabla, 6, 'Még nincs lezárt kölcsönzésed.');
    else korabbiTabla.replaceChildren(...korabbi.map(r => el('tr', {},
        el('td', { textContent: r.megnevezes }),
        el('td', { textContent: datum(r.kezdoDatum) + ' – ' + datum(r.vegDatum) }),
        el('td', { textContent: r.napok }),
        el('td', { textContent: r.fizetesiAdat }),
        el('td', { className: 'szam', textContent: ft(r.osszeg) }),
        el('td', {}, fizetveJelveny(r)))));
}

async function visszahoz(r, gomb) {
    if (!confirm(`Visszahoztad ezt az eszközt? ${r.megnevezes}`)) return;
    gomb.disabled = true;
    try {
        await api(`/api/rentals/${r.id}/visszahozas`, 'PUT');
        uzenet(`Visszahozva: ${r.megnevezes}`);
    } catch (err) {
        uzenet(err.message, 'hiba');
    }
    await kolcsonzesekBetolt();
}

async function kartyakBetolt() {
    const hely = document.getElementById('kartyaLista');
    try {
        const lista = await api('/api/payment-methods');
        if (lista.length === 0) {
            hely.replaceChildren(el('p', { className: 'ures', textContent: 'Még nincs mentett kártyád. Kártya nélkül is kölcsönözhetsz átutalással vagy készpénzzel.' }));
            return;
        }
        hely.replaceChildren(...lista.map(k => {
            const torol = el('button', { className: 'gomb gomb-kicsi gomb-veszely', type: 'button', textContent: 'Törlés' });
            torol.addEventListener('click', () => kartyaTorol(k, torol));
            return el('div', { className: 'bankkartya' },
                el('span', { className: 'marka', textContent: k.marka }),
                el('span', { className: 'szam-sor', textContent: '•••• •••• •••• ' + k.utolso4 }),
                el('div', { className: 'lab' },
                    el('span', {}, el('small', { textContent: 'Birtokos' }), k.birtokos),
                    el('span', {}, el('small', { textContent: 'Lejárat' }), k.lejarat),
                    torol));
        }));
    } catch (err) {
        hely.replaceChildren(el('p', { className: 'ures', textContent: err.message }));
    }
}

async function kartyaTorol(k, gomb) {
    if (!confirm(`Biztosan törlöd ezt a kártyát: ${k.megjelenites}?`)) return;
    gomb.disabled = true;
    try {
        await api(`/api/payment-methods/${k.id}`, 'DELETE');
        uzenet('Kártya törölve.');
    } catch (err) {
        uzenet(err.message, 'hiba');
    }
    await kartyakBetolt();
}

(async () => {
    me = await getMe().catch(() => null);
    if (!me) return location.replace('login.html');
    navRajzol(me);
    const szerep = me.jogosultsag === 'Admin' ? 'Rendszergazda' : 'Dolgozó';
    document.getElementById('profil').textContent = `${me.nev} · ${me.email} · ${szerep}`;
    document.getElementById('ujKartyaHely').append(kartyaUrlap(kartyakBetolt));
    document.getElementById('tartalom').hidden = false;
    await Promise.all([kolcsonzesekBetolt(), kartyakBetolt()]);
})();
