(function () {
  var items = document.querySelectorAll('.reveal');
  if ('IntersectionObserver' in window) {
    var io = new IntersectionObserver(function (entries) {
      entries.forEach(function (entry) {
        if (entry.isIntersecting) { entry.target.classList.add('in'); io.unobserve(entry.target); }
      });
    }, { threshold: 0.08, rootMargin: '0px 0px -20px 0px' });
    items.forEach(function (el) { io.observe(el); });
  } else { items.forEach(function (el) { el.classList.add('in'); }); }
  document.querySelectorAll('.faq details').forEach(function (d) {
    d.addEventListener('toggle', function () {
      if (!d.open) return;
      document.querySelectorAll('.faq details').forEach(function (other) { if (other !== d) other.open = false; });
    });
  });
  var downloadMenus = document.querySelectorAll('.nav-download');
  downloadMenus.forEach(function (menu) {
    menu.querySelectorAll('a').forEach(function (link) { link.addEventListener('click', function () { menu.open = false; }); });
  });
  document.addEventListener('click', function (event) {
    downloadMenus.forEach(function (menu) { if (!menu.contains(event.target)) menu.open = false; });
  });
  document.addEventListener('keydown', function (event) {
    if (event.key === 'Escape') downloadMenus.forEach(function (menu) { menu.open = false; });
  });
  var launchHelpers = Array.prototype.slice.call(document.querySelectorAll('.mac-launch-help'));
  function closeLaunchHelp() {
    launchHelpers.forEach(function (button) {
      var panel = document.getElementById(button.getAttribute('aria-controls'));
      if (panel) panel.hidden = true;
      button.setAttribute('aria-expanded', 'false');
    });
  }
  launchHelpers.forEach(function (button) {
    var panel = document.getElementById(button.getAttribute('aria-controls'));
    if (!panel) return;
    button.addEventListener('click', function (event) {
      event.stopPropagation();
      var shouldOpen = panel.hidden;
      closeLaunchHelp();
      panel.hidden = !shouldOpen;
      button.setAttribute('aria-expanded', shouldOpen ? 'true' : 'false');
    });
  });
  var initialLaunchButton = document.querySelector('.mac-launch-help[aria-controls="mac-gatekeeper-help"]');
  if (initialLaunchButton && (location.hash === '#mac-gatekeeper-help' || /(?:[?&])gatekeeper=1(?:&|$)/.test(location.search))) {
    var initialPanel = document.getElementById('mac-gatekeeper-help');
    if (initialPanel) initialPanel.hidden = false;
    initialLaunchButton.setAttribute('aria-expanded', 'true');
  }
  document.addEventListener('click', function (event) {
    if (!event.target.closest('.mac-cta-stack')) closeLaunchHelp();
  });
  document.addEventListener('keydown', function (event) {
    if (event.key === 'Escape') closeLaunchHelp();
  });
  var reducedMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)');
  document.querySelectorAll('[data-demo-carousel]').forEach(function (carousel) {
    var showcase = carousel.closest('.mac-showcase');
    var slides = Array.prototype.slice.call(carousel.querySelectorAll('.mac-demo-slides img'));
    var tabs = showcase ? Array.prototype.slice.call(showcase.querySelectorAll('[data-demo-tab]')) : [];
    var note = showcase ? showcase.querySelector('[data-demo-note]') : null;
    var progress = carousel.querySelector('.mac-demo-progress span');
    var duration = parseInt(carousel.getAttribute('data-demo-duration') || '2800', 10);
    carousel.style.setProperty('--demo-duration', duration + 'ms');
    var current = 0;
    var timer = null;
    var visible = false;
    var paused = false;
    function restartProgress() {
      if (!progress || (reducedMotion && reducedMotion.matches)) return;
      progress.classList.remove('running', 'paused');
      progress.style.width = '';
      void progress.offsetWidth;
      progress.classList.add('running');
    }
    function show(index, animate) {
      current = (index + slides.length) % slides.length;
      slides.forEach(function (slide, i) { slide.classList.toggle('active', i === current); });
      tabs.forEach(function (tab, i) { tab.classList.toggle('active', i === current); });
      var active = slides[current];
      if (note && active) {
        note.textContent = active.getAttribute('data-note') || '';
        if (animate) {
          var card = note.closest('.mac-float-note');
          if (card) { card.classList.remove('swap'); void card.offsetWidth; card.classList.add('swap'); }
        }
      }
      if (animate) restartProgress();
    }
    function stop() {
      if (timer) { window.clearInterval(timer); timer = null; }
      if (progress) progress.classList.add('paused');
    }
    function start() {
      if (timer || !visible || paused || (reducedMotion && reducedMotion.matches)) return;
      restartProgress();
      timer = window.setInterval(function () { show(current + 1, true); }, duration);
    }
    tabs.forEach(function (tab, index) {
      tab.addEventListener('click', function () { show(index, true); stop(); start(); });
    });
    var hoverTarget = showcase || carousel;
    hoverTarget.addEventListener('mouseenter', function () { paused = true; stop(); });
    hoverTarget.addEventListener('mouseleave', function () { paused = false; start(); });
    document.addEventListener('visibilitychange', function () { if (document.hidden) stop(); else start(); });
    if ('IntersectionObserver' in window) {
      var demoObserver = new IntersectionObserver(function (entries) {
        visible = entries[0].isIntersecting;
        if (visible) start(); else stop();
      }, { threshold: 0.18 });
      demoObserver.observe(carousel);
    } else { visible = true; start(); }
    show(0, false);
  });
})();
