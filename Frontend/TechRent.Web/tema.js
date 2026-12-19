// A <head>-ben fut, még rajzolás előtt, így sötét módban nem villan fel a világos oldal.
document.documentElement.dataset.tema = localStorage.getItem('tema')
    || (matchMedia('(prefers-color-scheme: dark)').matches ? 'sotet' : 'vilagos');
