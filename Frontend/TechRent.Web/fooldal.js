(async () => {
    const me = await getMe().catch(() => null);
    navRajzol(me);
    if (me) Object.assign(document.getElementById('regGomb'), { href: 'fiok.html', textContent: 'Fiókom' });

    try {
        const eszkozok = await api('/api/devices');
        document.getElementById('statOsszes').textContent = eszkozok.length;
        document.getElementById('statElerheto').textContent = eszkozok.filter(d => d.allapot === 'Elérhető').length;
    } catch {
    }
})();
