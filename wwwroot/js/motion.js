(() => {
  const prefersReducedMotion = () =>
    window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  let navObserver = null;
  let ticking = false;
  let handledHash = null;

  const updateScrollState = () => {
    if (ticking) return;
    ticking = true;
    requestAnimationFrame(() => {
      const header = document.querySelector('.topbar');
      if (header) {
        header.classList.toggle('is-scrolled', window.scrollY > 8);
      }
      ticking = false;
    });
  };

  const initNavObserver = () => {
    if (!('IntersectionObserver' in window)) return;
    const sections = document.querySelectorAll('main section[id]');
    const links = document.querySelectorAll('.desktop-nav a[href*="#"]');
    if (!sections.length || !links.length) return;

    if (navObserver) {
      navObserver.disconnect();
    }

    navObserver = new IntersectionObserver(
      (entries) => {
        const current = entries
          .filter((entry) => entry.isIntersecting)
          .sort((a, b) => b.intersectionRatio - a.intersectionRatio)[0];
        if (!current) return;

        const activeHash = `#${current.target.id}`;
        links.forEach((link) => {
          const active = new URL(link.href, location.href).hash === activeHash;
          link.classList.toggle('is-active', active);
          if (active) link.setAttribute('aria-current', 'location');
          else link.removeAttribute('aria-current');
        });
      },
      { rootMargin: '-20% 0px -65% 0px', threshold: [0, 0.25, 0.5] }
    );

    sections.forEach((section) => navObserver.observe(section));
  };

  const scrollToHashTarget = () => {
    if (!location.hash) return;
    const id = decodeURIComponent(location.hash.slice(1));
    const target = document.getElementById(id);
    if (!target || handledHash === id) return;
    handledHash = id;
    target.scrollIntoView({
      behavior: prefersReducedMotion() ? 'auto' : 'smooth',
      block: 'start',
    });
  };

  window.portfolioScrollToHash = () => {
    handledHash = null;
    scrollToHashTarget();
  };

  window.portfolioSetDocLang = (lang, dir) => {
    document.documentElement.lang = lang || 'en';
    document.documentElement.dir = dir || 'ltr';
  };

  window.portfolioSetBodyLock = (locked) => {
    document.body.style.overflow = locked ? 'hidden' : '';
  };

  window.addEventListener('scroll', updateScrollState, { passive: true });
  window.addEventListener('hashchange', () => {
    handledHash = null;
    requestAnimationFrame(scrollToHashTarget);
  });

  document.addEventListener('click', (event) => {
    const link = event.target.closest('a[href*="#"]');
    if (!link || link.target || link.hasAttribute('download')) return;
    const destination = new URL(link.href, location.href);
    if (
      destination.origin !== location.origin ||
      destination.pathname !== location.pathname ||
      !destination.hash
    ) {
      return;
    }
    const target = document.getElementById(decodeURIComponent(destination.hash.slice(1)));
    if (!target) return;
    event.preventDefault();
    if (destination.hash !== location.hash) {
      history.pushState(null, '', destination.hash);
    }
    handledHash = null;
    scrollToHashTarget();
  });

  const app = document.getElementById('app');
  if (app && 'MutationObserver' in window) {
    new MutationObserver(() => {
      requestAnimationFrame(() => {
        initNavObserver();
        scrollToHashTarget();
        updateScrollState();
      });
    }).observe(app, { childList: true, subtree: true });
  }

  if (document.readyState === 'loading') {
    document.addEventListener(
      'DOMContentLoaded',
      () => {
        initNavObserver();
        updateScrollState();
        scrollToHashTarget();
      },
      { once: true }
    );
  } else {
    initNavObserver();
    updateScrollState();
    scrollToHashTarget();
  }
})();
