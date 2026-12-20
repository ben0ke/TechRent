// Közös segédfüggvények minden oldalnak. Az API ugyanazon a címen fut, ezért relatív URL-ek.

// ugyanaz a lista, mint a backend Models/Konstansok.cs-ben
const ALLAPOTOK = ['Elérhető', 'Kölcsönözve', 'Szervizben'];
const KATEGORIAK = ['Laptop', 'Telefon', 'Tablet', 'Kamera', 'Projektor', 'TV', 'Drón', 'Okosóra', 'Kiegészítő'];

const ALAP_HIBAK = {
    400: 'Hibás adatok.',
    401: 'Ehhez be kell jelentkezni.',
    403: 'Ehhez nincs jogosultságod.',
    404: 'Nem található.',
    409: 'Ütközés történt.'
};

async function api(url, method = 'GET', body) {
    let res;
    try {
        res = await fetch(url, {
            method,
            headers: body ? { 'Content-Type': 'application/json' } : {},
            body: body ? JSON.stringify(body) : undefined
        });
    } catch {
        throw new Error('A szerver nem érhető el.');
    }

    const data = res.status === 204 ? null : await res.json().catch(() => null);
    if (!res.ok) {
        const err = new Error((data && data.message) || ALAP_HIBAK[res.status] || `Hiba történt (${res.status}).`);
        err.status = res.status;
        throw err;
    }
    return data;
}

// a bejelentkezett felhasználó, vagy null
async function getMe() {
    try {
        return await api('/api/auth/me');
    } catch (err) {
        if (err.status === 401) return null;
        throw err;
    }
}

// DOM elem létrehozása innerHTML nélkül (XSS ellen): el('td', { className: 'x' }, 'szöveg', masikElem)
function el(tag, props = {}, ...children) {
    const e = Object.assign(document.createElement(tag), props);
    for (const c of children) {
        if (c != null) e.append(c);
    }
    return e;
}

function ft(osszeg) {
    return osszeg.toLocaleString('hu-HU') + ' Ft';
}

function datumNap(iso) {
    return iso ? new Date(iso).toLocaleDateString('hu-HU') : '–';
}

// előfoglalás napjai: a szerver UTC éjfélként tárolja őket, a vég kizáró (a következő nap éjfél)
function foglalasNap(iso, utolso = false) {
    const d = new Date(new Date(iso) - (utolso ? 86400000 : 0));
    return d.toLocaleDateString('hu-HU', { timeZone: 'UTC' });
}

function datum(iso) {
    return iso ? new Date(iso).toLocaleString('hu-HU', { dateStyle: 'short', timeStyle: 'short' }) : '–';
}

function allapotJelveny(allapot) {
    const osztaly = { 'Elérhető': 'elerheto', 'Kölcsönözve': 'kolcsonozve', 'Szervizben': 'szervizben' }[allapot] || '';
    return el('span', { className: 'allapot ' + osztaly, textContent: allapot });
}

function opciok(select, ertekek, elsoSzoveg) {
    if (elsoSzoveg) select.append(el('option', { value: '', textContent: elsoSzoveg }));
    for (const v of ertekek) select.append(el('option', { value: v, textContent: v }));
}

let uzenetIdozito;
function uzenet(szoveg, tipus = 'siker') {
    let doboz = document.getElementById('uzenet');
    if (!doboz) {
        doboz = el('div', { id: 'uzenet', role: 'status' });
        document.body.append(doboz);
    }
    doboz.textContent = szoveg;
    doboz.className = tipus === 'hiba' ? 'hiba-uzenet' : 'siker';
    doboz.style.display = 'block';
    clearTimeout(uzenetIdozito);
    uzenetIdozito = setTimeout(() => { doboz.style.display = 'none'; }, 3500);
}

// fejléc menü kitöltése a bejelentkezés alapján; az aktuális oldal linkje ki van emelve
function navRajzol(me) {
    const nav = document.getElementById('nav');
    const link = (href, szoveg) => {
        const a = el('a', { href, textContent: szoveg });
        if (location.pathname.endsWith('/' + href) || (href === 'index.html' && location.pathname.endsWith('/'))) a.className = 'aktiv';
        return a;
    };
    nav.replaceChildren(link('index.html', 'Főoldal'), link('katalogus.html', 'Katalógus'));

    if (!me) {
        nav.append(link('login.html', 'Belépés'), link('register.html', 'Regisztráció'));
    } else {
        nav.append(link('fiok.html', 'Fiókom'));
        if (me.jogosultsag === 'Admin') nav.append(link('admin.html', 'Admin'));
        const kilep = el('button', { className: 'link-gomb', type: 'button', textContent: 'Kijelentkezés' });
        kilep.addEventListener('click', async () => {
            await api('/api/auth/logout', 'POST').catch(() => {});
            location.href = 'login.html';
        });
        nav.append(el('span', { className: 'nev', textContent: me.nev }), kilep);
    }
    nav.append(temaGomb());
}

// sötét / világos mód váltó, a választás megmarad (localStorage)
function temaGomb() {
    const gomb = el('button', { className: 'gomb gomb-kicsi tema-gomb', type: 'button' });
    const felirat = () => {
        const sotet = document.documentElement.dataset.tema === 'sotet';
        gomb.textContent = sotet ? 'Világos mód' : 'Sötét mód';
        gomb.setAttribute('aria-pressed', sotet);
    };
    gomb.addEventListener('click', () => {
        const uj = document.documentElement.dataset.tema === 'sotet' ? 'vilagos' : 'sotet';
        document.documentElement.dataset.tema = uj;
        localStorage.setItem('tema', uj);
        felirat();
    });
    felirat();
    return gomb;
}

function fizetveJelveny(r) {
    return el('span', { className: 'jelveny ' + (r.fizetve ? 'jelveny-ok' : 'jelveny-var'), textContent: r.fizetve ? 'Fizetve' : 'Fizetendő' });
}

// szerver beállítások (pl. be van-e kapcsolva az online fizetés), egyszer kérjük le
let beallitasIgeret;
function beallitasok() {
    beallitasIgeret ??= api('/api/rendszer/beallitasok').catch(() => ({ onlineFizetes: false, kesedelmiSzazalek: 150, maxElore: 90 }));
    return beallitasIgeret;
}

// átirányítás a Stripe fizetési oldalára; visszatérés a Fiókom oldalra
async function onlineFizet(rentalId) {
    const { url } = await api(`/api/rentals/${rentalId}/online-fizetes`, 'POST');
    location.href = url;
}

// hátralévő idő a határidőig, pl. "még 3 nap" vagy "2 napja lejárt"
function hatralevo(hatarido) {
    const ms = new Date(hatarido) - Date.now();
    const NAP = 86400000;
    if (ms < 0) {
        const n = Math.floor(-ms / NAP);
        return { szoveg: n === 0 ? 'ma lejárt' : `${n} napja lejárt`, lejart: true };
    }
    if (ms < NAP) return { szoveg: '24 órán belül lejár', lejart: false };
    return { szoveg: `még ${Math.ceil(ms / NAP)} nap`, lejart: false };
}

// Új bankkártya űrlap (katalógus és fiók oldal is használja). A teljes számot csak a szerver látja,
// ott is csak a márka és az utolsó 4 számjegy kerül mentésre. CVC-t nem kérünk.
function kartyaUrlap(mentve) {
    const birtokos = el('input', { type: 'text', id: 'ujBirtokos', maxLength: 100, autocomplete: 'cc-name' });
    const szam = el('input', { type: 'text', id: 'ujSzam', inputMode: 'numeric', maxLength: 23, autocomplete: 'cc-number', placeholder: '4242 4242 4242 4242' });
    const lejarat = el('input', { type: 'text', id: 'ujLejarat', maxLength: 5, autocomplete: 'cc-exp', placeholder: 'HH/ÉÉ' });
    const hiba = el('div', { className: 'hiba', role: 'alert' });
    const ment = el('button', { className: 'gomb gomb-fo gomb-kicsi', type: 'button', textContent: 'Kártya mentése' });

    // kényelmi formázás gépelés közben: 4-es csoportok, illetve HH/ÉÉ
    szam.addEventListener('input', () => { szam.value = szam.value.replace(/\D/g, '').slice(0, 19).replace(/(\d{4})(?=\d)/g, '$1 '); });
    lejarat.addEventListener('input', () => {
        const d = lejarat.value.replace(/\D/g, '').slice(0, 4);
        lejarat.value = d.length > 2 ? d.slice(0, 2) + '/' + d.slice(2) : d;
    });

    ment.addEventListener('click', async () => {
        hiba.style.display = 'none';
        ment.disabled = true;
        try {
            const k = await api('/api/payment-methods', 'POST', { birtokos: birtokos.value.trim(), kartyaszam: szam.value, lejarat: lejarat.value });
            birtokos.value = szam.value = lejarat.value = '';
            uzenet('Kártya elmentve: ' + k.megjelenites);
            mentve(k);
        } catch (err) {
            hiba.textContent = err.message;
            hiba.style.display = 'block';
        } finally {
            ment.disabled = false;
        }
    });

    return el('div', { className: 'kartya-urlap' },
        hiba,
        el('div', { className: 'mezo' }, el('label', { htmlFor: 'ujBirtokos', textContent: 'Kártyabirtokos neve' }), birtokos),
        el('div', { className: 'kartya-sor' },
            el('div', { className: 'mezo' }, el('label', { htmlFor: 'ujSzam', textContent: 'Kártyaszám' }), szam),
            el('div', { className: 'mezo' }, el('label', { htmlFor: 'ujLejarat', textContent: 'Lejárat' }), lejarat)),
        el('p', { className: 'halvany kicsi', textContent: 'Bemutató rendszer: valódi terhelés nem történik. Csak a kártya márkáját és utolsó 4 számjegyét tároljuk.' }),
        ment);
}

// lábléc minden oldalon
function lablecRajzol() {
    const oszlop = (cim, ...sorok) => el('div', {}, el('h3', { textContent: cim }), ...sorok);
    const sor = (...x) => el('p', {}, ...x);
    document.body.append(el('footer', { className: 'lablec' },
        el('div', { className: 'lablec-belso' },
            oszlop('TechRent',
                sor('Vállalati IT eszközkölcsönző rendszer.'),
                sor('Szoftverfejlesztő és -tesztelő vizsgaremek, 2026.')),
            oszlop('Székhely',
                sor('DUE Bánki Donát Technikum'),
                sor('2400 Dunaújváros, Táncsics Mihály u. 1/A')),
            oszlop('Ügyfélszolgálat',
                sor(el('a', { href: 'mailto:ugyfelszolgalat@techrent.hu', textContent: 'ugyfelszolgalat@techrent.hu' })),
                sor(el('a', { href: 'tel:+36250000000', textContent: '+36 25 000 0000' })),
                sor('Hétfő–péntek: 8:00–16:00')),
            oszlop('Oldalak',
                sor(el('a', { href: 'index.html', textContent: 'Főoldal' })),
                sor(el('a', { href: 'katalogus.html', textContent: 'Eszközkatalógus' })),
                sor(el('a', { href: 'fiok.html', textContent: 'Fiókom' })),
                sor(el('a', { href: 'index.html#rolunk', textContent: 'A projektről' })))),
        el('div', { className: 'lablec-also', textContent: '© 2026 TechRent – DUE Bánki Donát Technikum. Minden jog fenntartva.' })));
}
lablecRajzol();
