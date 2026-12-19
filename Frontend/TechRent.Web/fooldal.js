// Főoldal: menü és élő számok az API-ból.
(async () => {
    const me = await getMe().catch(() => null);
    navRajzol(me);
    // belépve a regisztráció gomb helyett a fiókra visz
    if (me) Object.assign(document.getElementById('regGomb'), { href: 'fiok.html', textContent: 'Fiókom' });

    try {
        const eszkozok = await api('/api/devices');
        document.getElementById('statOsszes').textContent = eszkozok.length;
        document.getElementById('statElerheto').textContent = eszkozok.filter(d => d.allapot === 'Elérhető').length;
    } catch {
        // a számok nélkül is használható az oldal
    }
})();
