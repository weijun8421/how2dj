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
  var reducedMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)');
  document.querySelectorAll('[data-demo-carousel]').forEach(function (carousel) {
    var slides = Array.prototype.slice.call(carousel.querySelectorAll('.mac-demo-slides img'));
    var dots = Array.prototype.slice.call(carousel.querySelectorAll('.mac-demo-dots button'));
    var caption = carousel.querySelector('[data-demo-caption]');
    var current = 0;
    var timer = null;
    var visible = false;
    var paused = false;
    function show(index) {
      current = (index + slides.length) % slides.length;
      slides.forEach(function (slide, i) { slide.classList.toggle('active', i === current); });
      dots.forEach(function (dot, i) { dot.classList.toggle('active', i === current); });
      if (caption && slides[current]) caption.textContent = slides[current].getAttribute('data-caption') || '';
    }
    function stop() { if (timer) { window.clearInterval(timer); timer = null; } }
    function start() {
      if (timer || !visible || paused || (reducedMotion && reducedMotion.matches)) return;
      timer = window.setInterval(function () { show(current + 1); }, 2400);
    }
    dots.forEach(function (dot, index) {
      dot.addEventListener('click', function () { show(index); stop(); start(); });
    });
    carousel.addEventListener('mouseenter', function () { paused = true; stop(); });
    carousel.addEventListener('mouseleave', function () { paused = false; start(); });
    document.addEventListener('visibilitychange', function () { if (document.hidden) stop(); else start(); });
    if ('IntersectionObserver' in window) {
      var demoObserver = new IntersectionObserver(function (entries) {
        visible = entries[0].isIntersecting;
        if (visible) start(); else stop();
      }, { threshold: 0.22 });
      demoObserver.observe(carousel);
    } else { visible = true; start(); }
  });
})();
