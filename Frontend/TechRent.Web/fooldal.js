const NAP = 86400000;
const atvetel = new Date(Date.now() - NAP);
document.getElementById('eAtvetel').textContent = datum(atvetel.toISOString());
document.getElementById('eHatarido').textContent = datum(new Date(atvetel.getTime() + 3 * NAP).toISOString());
document.getElementById('eHatra').textContent = 'még 2 nap';
document.getElementById('eSav').style.width = '33%';

(async () => {
    const me = await getMe().catch(() => null);
    navRajzol(me);
    if (me) Object.assign(document.getElementById('regGomb'), { href: 'fiok.html', textContent: 'Fiókom' });

    try {
        const eszkozok = await api('/api/devices');
        document.getElementById('statOsszes').textContent = eszkozok.length;
        document.getElementById('statElerheto').textContent = eszkozok.filter(d => d.allapot === 'Elérhető').length;
        const d = eszkozok.find(x => x.allapot === 'Elérhető');
        if (d) {
            document.getElementById('eLeltar').textContent = leltarszam(d.id);
            document.getElementById('eEszkoz').textContent = d.megnevezes;
            document.getElementById('eKategoria').textContent = d.kategoria;
            document.getElementById('eNapiDij').textContent = ft(d.napiDij);
            document.getElementById('eOsszeg').textContent = ft(d.napiDij * 3);
        }
    } catch {
    }
})();
