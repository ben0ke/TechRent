const form = document.getElementById('eszkozForm');
const mezok = {
    megnevezes: document.getElementById('megnevezes'),
    kategoria: document.getElementById('kategoria'),
    napiDij: document.getElementById('napiDij'),
    allapot: document.getElementById('allapot')
};
const hiba = document.getElementById('hiba');
const mentesGomb = document.getElementById('mentesGomb');
const megseGomb = document.getElementById('megseGomb');
const csakAktiv = document.getElementById('csakAktiv');

let szerkesztettId = null; // null = új eszköz

opciok(mezok.kategoria, KATEGORIAK);
opciok(mezok.allapot, ALLAPOTOK);

function hibaMutat(szoveg) {
    hiba.textContent = szoveg;
    hiba.style.display = szoveg ? 'block' : 'none';
}

// "Kölcsönözve" állapotot csak kölcsönzés adhat, kézzel nem választható
function allapotZarolas(aktualis) {
    const kolcsonozve = aktualis === 'Kölcsönözve';
    mezok.allapot.disabled = kolcsonozve;
    for (const o of mezok.allapot.options) o.disabled = !kolcsonozve && o.value === 'Kölcsönözve';
}

function urlapUrit() {
    szerkesztettId = null;
    form.reset();
    allapotZarolas('Elérhető');
    hibaMutat('');
    document.getElementById('urlapCim').textContent = 'Új eszköz';
    mentesGomb.textContent = 'Hozzáadás';
    megseGomb.hidden = true;
}

function szerkeszt(d) {
    szerkesztettId = d.id;
    mezok.megnevezes.value = d.megnevezes;
    mezok.kategoria.value = d.kategoria;
    mezok.napiDij.value = d.napiDij;
    mezok.allapot.value = d.allapot;
    allapotZarolas(d.allapot);
    hibaMutat('');
    document.getElementById('urlapCim').textContent = `Eszköz szerkesztése (#${d.id})`;
    mentesGomb.textContent = 'Mentés';
    megseGomb.hidden = false;
    form.scrollIntoView({ behavior: 'smooth' });
    mezok.megnevezes.focus();
}

megseGomb.addEventListener('click', urlapUrit);

form.addEventListener('submit', async e => {
    e.preventDefault();
    const adat = {
        megnevezes: mezok.megnevezes.value.trim(),
        kategoria: mezok.kategoria.value,
        napiDij: Number(mezok.napiDij.value),
        allapot: mezok.allapot.value
    };

    // ugyanazok a szabályok, mint a szerveren
    if (!adat.megnevezes || adat.megnevezes.length > 100) return hibaMutat('A megnevezés kötelező (max. 100 karakter).');
    if (mezok.napiDij.value === '' || !Number.isInteger(adat.napiDij) || adat.napiDij < 0 || adat.napiDij > 1000000)
        return hibaMutat('A napi díj 0 és 1 000 000 közötti egész szám lehet.');

    mentesGomb.disabled = true;
    try {
        if (szerkesztettId === null) {
            await api('/api/devices', 'POST', adat);
            uzenet('Eszköz hozzáadva.');
        } else {
            await api(`/api/devices/${szerkesztettId}`, 'PUT', adat);
            uzenet('Eszköz mentve.');
        }
        urlapUrit();
        await eszkozokBetolt();
    } catch (err) {
        hibaMutat(err.message);
    } finally {
        mentesGomb.disabled = false;
    }
});

async function torol(d) {
    if (!confirm(`Biztosan törlöd ezt az eszközt?\n${d.megnevezes}`)) return;
    try {
        await api(`/api/devices/${d.id}`, 'DELETE');
        uzenet('Eszköz törölve.');
        if (szerkesztettId === d.id) urlapUrit();
        await eszkozokBetolt();
    } catch (err) {
        uzenet(err.message, 'hiba');
    }
}

function gomb(szoveg, onClick, extraOsztaly = '') {
    const g = el('button', { className: 'gomb gomb-kicsi ' + extraOsztaly, type: 'button', textContent: szoveg });
    g.addEventListener('click', onClick);
    return g;
}

function uresSor(tbody, oszlopok, szoveg) {
    tbody.replaceChildren(el('tr', {}, el('td', { colSpan: oszlopok, className: 'ures', textContent: szoveg })));
}

async function eszkozokBetolt() {
    const tbody = document.getElementById('eszkozTabla');
    try {
        const lista = await api('/api/devices');
        if (lista.length === 0) return uresSor(tbody, 6, 'Nincs még eszköz.');
        tbody.replaceChildren(...lista.map(d => el('tr', {},
            el('td', { textContent: d.id }),
            el('td', { textContent: d.megnevezes }),
            el('td', { textContent: d.kategoria }),
            el('td', { className: 'szam', textContent: ft(d.napiDij) }),
            el('td', {}, allapotJelveny(d.allapot)),
            el('td', { className: 'muveletek' },
                gomb('Szerkesztés', () => szerkeszt(d)),
                gomb('Törlés', () => torol(d), 'gomb-veszely')))));
    } catch (err) {
        uresSor(tbody, 6, err.message);
    }
}

async function kolcsonzesekBetolt() {
    const tbody = document.getElementById('kolcsonzesTabla');
    try {
        const lista = await api('/api/rentals' + (csakAktiv.checked ? '?aktiv=true' : ''));
        if (lista.length === 0) return uresSor(tbody, 10, 'Nincs kölcsönzés.');
        tbody.replaceChildren(...lista.map(r => {
            const keses = !r.vegDatum && hatralevo(r.hatarido).lejart;
            return el('tr', {},
                el('td', { textContent: r.megnevezes }),
                el('td', { textContent: r.nev }),
                el('td', { textContent: datum(r.kezdoDatum) }),
                el('td', { className: keses ? 'keses' : '', textContent: datum(r.hatarido) + (keses ? ' (lejárt)' : '') }),
                el('td', { textContent: datum(r.vegDatum) }),
                el('td', { textContent: r.fizetesiAdat }),
                el('td', { className: 'szam', textContent: ft(r.osszeg) }),
                el('td', { className: 'szam' + (r.kesedelmiDij > 0 ? ' keses' : ''), textContent: r.kesedelmiDij > 0 ? ft(r.kesedelmiDij) : '–' }),
                el('td', {}, fizetveJelveny(r)),
                el('td', { className: 'muveletek' },
                    rogzitheto(r) > 0 ? gomb('Befizetve', () => fizetve(r)) : null,
                    r.vegDatum ? null : gomb('Visszavétel', () => visszavesz(r))));
        }));
    } catch (err) {
        uresSor(tbody, 10, err.message);
    }
}

// aktív kölcsönzésnél csak az alapdíj rögzíthető, a késedelmi díj a visszavétel után
function rogzitheto(r) {
    return r.vegDatum ? r.fizetendo : r.fizetendo - r.kesedelmiDij;
}

async function fizetve(r) {
    const osszeg = rogzitheto(r);
    if (!confirm(`Rögzíted a befizetést? ${r.nev}: ${ft(osszeg)} (${r.fizetesiMod})`)) return;
    try {
        await api(`/api/rentals/${r.id}/fizetve`, 'PUT');
        uzenet(`Befizetés rögzítve: ${ft(osszeg)}`);
    } catch (err) {
        uzenet(err.message, 'hiba');
    }
    await Promise.all([kolcsonzesekBetolt(), naploBetolt()]);
}

async function visszavesz(r) {
    if (!confirm(`Visszaveszed az eszközt? ${r.megnevezes} (${r.nev})`)) return;
    try {
        await api(`/api/rentals/${r.id}/visszahozas`, 'PUT');
        uzenet(`Visszavéve: ${r.megnevezes}`);
    } catch (err) {
        uzenet(err.message, 'hiba');
    }
    await Promise.all([eszkozokBetolt(), kolcsonzesekBetolt(), naploBetolt()]);
}

async function foglalasokBetolt() {
    const tbody = document.getElementById('foglalasTabla');
    try {
        const lista = await api('/api/reservations');
        if (lista.length === 0) return uresSor(tbody, 6, 'Nincs előfoglalás.');
        tbody.replaceChildren(...lista.map(f => el('tr', {},
            el('td', { textContent: f.megnevezes }),
            el('td', { textContent: f.nev }),
            el('td', { textContent: foglalasNap(f.kezdoDatum) }),
            el('td', { textContent: foglalasNap(f.vegDatum, true) }),
            el('td', { textContent: f.napok }),
            el('td', { className: 'muveletek' }, gomb('Lemondás', () => foglalasLemond(f), 'gomb-veszely')))));
    } catch (err) {
        uresSor(tbody, 6, err.message);
    }
}

async function foglalasLemond(f) {
    if (!confirm(`Lemondod az előfoglalást? ${f.megnevezes} (${f.nev}), ${foglalasNap(f.kezdoDatum)}`)) return;
    try {
        await api(`/api/reservations/${f.id}`, 'DELETE');
        uzenet('Előfoglalás lemondva.');
    } catch (err) {
        uzenet(err.message, 'hiba');
    }
    await Promise.all([foglalasokBetolt(), naploBetolt()]);
}

async function naploBetolt() {
    const tbody = document.getElementById('naploTabla');
    try {
        const lista = await api('/api/rendszer/naplo');
        if (lista.length === 0) return uresSor(tbody, 4, 'A napló üres.');
        tbody.replaceChildren(...lista.map(n => el('tr', {},
            el('td', { className: 'nowrap', textContent: datum(n.idopont) }),
            el('td', { textContent: n.nev }),
            el('td', { textContent: n.muvelet }),
            el('td', { textContent: n.leiras }))));
    } catch (err) {
        uresSor(tbody, 4, err.message);
    }
}

document.getElementById('emlekeztetoGomb').addEventListener('click', async e => {
    e.target.disabled = true;
    try {
        const v = await api('/api/rendszer/emlekezteto', 'POST');
        uzenet(v.kuldott === 0 ? 'Nincs kiküldendő emlékeztető.' : `${v.kuldott} emlékeztető e-mail elküldve.`);
        await naploBetolt();
    } catch (err) {
        uzenet(err.message, 'hiba');
    } finally {
        e.target.disabled = false;
    }
});
document.getElementById('naploFrissit').addEventListener('click', naploBetolt);

async function bentBetolt() {
    const tbody = document.getElementById('bentTabla');
    try {
        const lista = await api('/api/rendszer/bejelentkezve');
        if (lista.length === 0) return uresSor(tbody, 3, 'Most senki nincs bent.');
        tbody.replaceChildren(...lista.map(b => el('tr', {},
            el('td', { textContent: b.nev }),
            el('td', { textContent: b.email }),
            el('td', { className: 'nowrap', textContent: datum(b.utolsoAktivitas) }))));
    } catch (err) {
        uresSor(tbody, 3, err.message);
    }
}
document.getElementById('bentFrissit').addEventListener('click', bentBetolt);

// fülek, mint a WinForms-ban; a választott fül a címben marad (#naplo), így frissítés után is ott maradunk
const fulBetoltok = { eszkozok: eszkozokBetolt, kolcsonzesek: kolcsonzesekBetolt, foglalasok: foglalasokBetolt, naplo: naploBetolt, bejelentkezve: bentBetolt };
function fulValt(nev) {
    if (!fulBetoltok[nev]) nev = 'eszkozok';
    document.querySelectorAll('.ful').forEach(f => f.setAttribute('aria-selected', String(f.dataset.ful === nev)));
    document.querySelectorAll('.ful-lap').forEach(l => { l.hidden = l.id !== 'ful-' + nev; });
    history.replaceState(null, '', '#' + nev);
    return fulBetoltok[nev]();
}
document.querySelectorAll('.ful').forEach(f => f.addEventListener('click', () => fulValt(f.dataset.ful)));
window.addEventListener('hashchange', () => fulValt(location.hash.slice(1)));

csakAktiv.addEventListener('change', kolcsonzesekBetolt);

(async () => {
    let me = null;
    try {
        me = await getMe();
    } catch {
        // a szerver nem érhető el: a belépés oldal majd kiírja
    }
    if (!me) return location.replace('login.html');
    if (me.jogosultsag !== 'Admin') return location.replace('index.html');

    navRajzol(me);
    document.getElementById('tartalom').hidden = false;
    urlapUrit();
    await fulValt(location.hash.slice(1));
})();
