// Applies the saved theme before the page is drawn, so dark mode never flashes white first. A separate file, not
// inline, because the Content-Security-Policy allows only same-origin scripts. Mirrors src/stores/preferences.ts.
;(function () {
  var choice = 'system'
  try {
    choice = localStorage.getItem('es.preferences.theme') || 'system'
  } catch (e) {
    // Storage blocked: follow the system setting.
  }
  var dark = choice === 'dark' || (choice === 'system' && matchMedia('(prefers-color-scheme: dark)').matches)
  document.documentElement.classList.toggle('dark', dark)
  try {
    if (localStorage.getItem('es.preferences.largeText') === 'true') document.documentElement.classList.add('text-large')
  } catch (e) {
    // Not remembered.
  }
})()
