document.documentElement.dataset.tema = localStorage.getItem('tema')
    || (matchMedia('(prefers-color-scheme: dark)').matches ? 'sotet' : 'vilagos');
