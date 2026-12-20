let me = null;
let eszkozok = [];

const kereso = document.getElementById('kereso');
const kategoriaSzuro = document.getElementById('kategoriaSzuro');
const allapotSzuro = document.getElementById('allapotSzuro');

opciok(kategoriaSzuro, KATEGORIAK, 'Összes');
opciok(allapotSzuro, ALLAPOTOK, 'Összes');
[kereso, kategoriaSzuro, allapotSzuro].forEach(e => e.addEventListener('input', racsRajzol));

async function eszkozokBetolt() {
    try {
        eszkozok = await api('/api/devices');
        racsRajzol();
    } catch (err) {
        document.getElementById('eszkozRacs').replaceChildren(el('p', { className: 'ures', textContent: err.message }));
    }
}

function racsRajzol() {
    const szoveg = kereso.value.trim().toLowerCase();
    const lista = eszkozok.filter(d =>
        d.megnevezes.toLowerCase().includes(szoveg) &&
        (!kategoriaSzuro.value || d.kategoria === kategoriaSzuro.value) &&
        (!allapotSzuro.value || d.allapot === allapotSzuro.value));

    const racs = document.getElementById('eszkozRacs');
    if (lista.length === 0) {
        racs.replaceChildren(el('p', { className: 'ures', textContent: 'Nincs a szűrésnek megfelelő eszköz.' }));
        return;
    }
    racs.replaceChildren(...lista.map(kartya));
}

function kartya(d) {
    const muveletek = el('span', { className: 'kartya-gombok' });
    if (!me && d.allapot === 'Elérhető') {
        muveletek.append(el('a', { href: 'login.html', textContent: 'Belépés a kölcsönzéshez' }));
    } else if (me) {
        if (d.allapot !== 'Szervizben') {
            const foglal = el('button', { className: 'gomb gomb-kicsi', type: 'button', textContent: 'Előfoglalás' });
            foglal.addEventListener('click', () => foglalasNyit(d));
            muveletek.append(foglal);
        }
        if (d.allapot === 'Elérhető') {
            const kolcsonoz = el('button', { className: 'gomb gomb-fo gomb-kicsi', type: 'button', textContent: 'Kölcsönzöm' });
            kolcsonoz.addEventListener('click', () => ablakNyit(d));
            muveletek.append(kolcsonoz);
        }
    }

    return el('div', { className: 'kartya' },
        el('span', { className: 'kategoria', textContent: d.kategoria }),
        el('span', { className: 'cim', textContent: d.megnevezes }),
        el('span', { className: 'ar', textContent: ft(d.napiDij) + ' / nap' }),
        el('div', { className: 'lab' }, allapotJelveny(d.allapot), muveletek));
}

// ---- kölcsönzési ablak: időtartam + fizetési mód ----
const ablak = document.getElementById('kolcsonzesAblak');
const form = document.getElementById('kolcsonzesForm');
const napok = document.getElementById('kNapok');
const kartyaValaszto = document.getElementById('kKartya');
const kartyaResz = document.getElementById('kKartyaResz');
const ujKartya = document.getElementById('kUjKartya');
const kHiba = document.getElementById('kHiba');
let valasztott = null;

ujKartya.append(kartyaUrlap(async k => {
    await kartyakBetolt(k.id);
    ujKartya.hidden = true;
}));
document.getElementById('kUjKartyaGomb').addEventListener('click', () => { ujKartya.hidden = !ujKartya.hidden; });
document.getElementById('kMegse').addEventListener('click', () => ablak.close());
napok.addEventListener('input', osszesitoFrissit);
form.addEventListener('change', e => { if (e.target.name === 'fizmod') osszesitoFrissit(); });

function fizMod() {
    return form.querySelector('input[name="fizmod"]:checked').value;
}

async function kartyakBetolt(kijelolt) {
    const lista = await api('/api/payment-methods');
    kartyaValaszto.replaceChildren(...lista.map(k =>
        el('option', { value: k.id, textContent: `${k.megjelenites} (${k.birtokos}, lejár: ${k.lejarat})` })));
    if (kijelolt) kartyaValaszto.value = kijelolt;
    // ha nincs mentett kártya, rögtön az új kártya űrlapot mutatjuk
    kartyaValaszto.hidden = lista.length === 0;
    document.getElementById('kKartyaFelirat').textContent = lista.length === 0 ? 'Még nincs mentett kártyád, add meg most:' : 'Mentett kártya';
    if (lista.length === 0) ujKartya.hidden = false;
}

function osszesitoFrissit() {
    const n = Number(napok.value);
    const jo = Number.isInteger(n) && n >= 1 && n <= 30;
    document.getElementById('kOsszeg').textContent = jo ? ft(valasztott.napiDij * n) : '–';
    const hatarido = new Date(Date.now() + n * 86400000);
    document.getElementById('kHatarido').textContent = jo
        ? 'Visszahozási határidő: ' + hatarido.toLocaleString('hu-HU', { dateStyle: 'long', timeStyle: 'short' })
        : 'Az időtartam 1 és 30 nap között lehet.';
    kartyaResz.hidden = fizMod() !== 'Bankkártya';
}

async function ablakNyit(d) {
    valasztott = d;
    document.getElementById('kEszkoz').textContent = d.megnevezes;
    document.getElementById('kNapiDij').textContent = ft(d.napiDij) + ' / nap';
    kHiba.style.display = 'none';
    napok.value = 3;
    ujKartya.hidden = true;
    osszesitoFrissit();
    ablak.showModal();
    try {
        await kartyakBetolt();
    } catch (err) {
        kHiba.textContent = err.message;
        kHiba.style.display = 'block';
    }
}

form.addEventListener('submit', async e => {
    e.preventDefault();
    const mod = fizMod();
    const adat = { deviceId: valasztott.id, napok: Number(napok.value), fizetesiMod: mod };
    if (mod === 'Bankkártya') adat.kartyaId = kartyaValaszto.value ? Number(kartyaValaszto.value) : null;

    const ok = document.getElementById('kOk');
    ok.disabled = true;
    kHiba.style.display = 'none';
    try {
        const r = await api('/api/rentals', 'POST', adat);
        if (mod === 'Online') {
            // a kölcsönzés létrejött, a fizetés a Stripe oldalán folytatódik; ha megszakad, a Fiókom oldalon újra indítható
            try {
                await onlineFizet(r.id);
                return;
            } catch (err) {
                ablak.close();
                uzenet(`Kikölcsönözve: ${r.megnevezes}. Az online fizetés nem indult el (${err.message}), a Fiókom oldalon újra próbálhatod.`, 'hiba');
                await eszkozokBetolt();
                return;
            }
        }
        ablak.close();
        uzenet(r.fizetve
            ? `Kikölcsönözve: ${r.megnevezes}. Fizetve: ${ft(r.osszeg)}.`
            : `Kikölcsönözve: ${r.megnevezes}. Fizetendő: ${ft(r.osszeg)} (${r.fizetesiMod}).`);
        await eszkozokBetolt();
    } catch (err) {
        kHiba.textContent = err.message;
        kHiba.style.display = 'block';
        if (err.status === 409) await eszkozokBetolt();
    } finally {
        ok.disabled = false;
    }
});

// ---- előfoglalás ----
const fAblak = document.getElementById('foglalasAblak');
const fForm = document.getElementById('foglalasForm');
const fKezd = document.getElementById('fKezd');
const fNapok = document.getElementById('fNapok');
const fHiba = document.getElementById('fHiba');
let foglalando = null;

document.getElementById('fMegse').addEventListener('click', () => fAblak.close());

// YYYY-MM-DD a helyi naptár szerint, a date mezőhöz
function isoNap(d) {
    return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}

async function foglalasNyit(d) {
    foglalando = d;
    const { maxElore } = await beallitasok();
    document.getElementById('fEszkoz').textContent = d.megnevezes;
    document.getElementById('fNapiDij').textContent = ft(d.napiDij) + ' / nap';
    fHiba.style.display = 'none';
    const holnap = new Date(Date.now() + 86400000);
    fKezd.min = isoNap(holnap);
    fKezd.max = isoNap(new Date(Date.now() + maxElore * 86400000));
    fKezd.value = fKezd.min;
    fNapok.value = 3;
    const lista = document.getElementById('fFoglalt');
    lista.replaceChildren(el('li', { className: 'halvany', textContent: 'Betöltés...' }));
    fAblak.showModal();
    try {
        const foglalt = await api(`/api/devices/${d.id}/foglaltsag`);
        lista.replaceChildren(...(foglalt.length === 0
            ? [el('li', { className: 'halvany', textContent: 'Nincs foglalás, bármikor szabad.' })]
            : foglalt.map(f => el('li', {
                // az előfoglalás vége kizáró (a következő nap éjfél), ezért az utolsó napot mutatjuk
                textContent: `${f.tipus === 'Előfoglalva' ? foglalasNap(f.kezdoDatum) + ' – ' + foglalasNap(f.vegDatum, true) : datumNap(f.kezdoDatum) + ' – ' + datumNap(f.vegDatum)} (${f.tipus})`
            }))));
    } catch (err) {
        lista.replaceChildren(el('li', { className: 'halvany', textContent: err.message }));
    }
}

fForm.addEventListener('submit', async e => {
    e.preventDefault();
    fHiba.style.display = 'none';
    const n = Number(fNapok.value);
    if (!fKezd.value) return hibaKiir(fHiba, 'Add meg a kezdő napot.');
    if (!Number.isInteger(n) || n < 1 || n > 30) return hibaKiir(fHiba, 'Az előfoglalás 1 és 30 nap között lehet.');
    const ok = document.getElementById('fOk');
    ok.disabled = true;
    try {
        const f = await api('/api/reservations', 'POST', { deviceId: foglalando.id, kezdoDatum: fKezd.value, napok: n });
        fAblak.close();
        uzenet(`Előfoglalva: ${f.megnevezes}, ${foglalasNap(f.kezdoDatum)} – ${foglalasNap(f.vegDatum, true)} A Fiókom oldalon látod.`);
    } catch (err) {
        hibaKiir(fHiba, err.message);
    } finally {
        ok.disabled = false;
    }
});

function hibaKiir(doboz, szoveg) {
    doboz.textContent = szoveg;
    doboz.style.display = 'block';
}

(async () => {
    try {
        me = await getMe();
    } catch {
        me = null;
    }
    navRajzol(me);
    if (me && (await beallitasok()).onlineFizetes) document.getElementById('kOnline').hidden = false;
    await eszkozokBetolt();
})();
