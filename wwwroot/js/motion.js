(() => {
  const prefersReducedMotion = () =>
    window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  let revealObserver = null;
  let navObserver = null;
  let ticking = false;
  let handledHash = null;

  const initReveals = () => {
    const items = document.querySelectorAll('.reveal:not(.is-visible)');
    if (!items.length) return;
    if (prefersReducedMotion() || !('IntersectionObserver' in window)) {
      items.forEach((el) => el.classList.add('is-visible'));
      return;
    }

    revealObserver ??= new IntersectionObserver(
      (entries, obs) => {
        entries.forEach((entry) => {
          if (!entry.isIntersecting) return;
          entry.target.classList.add('is-visible');
          obs.unobserve(entry.target);
        });
      },
      { threshold: 0.1, rootMargin: '0px 0px -30px 0px' }
    );

    items.forEach((el) => revealObserver.observe(el));
  };

  const updateScrollState = () => {
    if (ticking) return;
    ticking = true;
    requestAnimationFrame(() => {
      const header = document.querySelector('.topbar');
      if (header) {
        header.classList.toggle('is-scrolled', window.scrollY > 8);
      }
      const fab = document.querySelector('.fab-wrap');
      if (fab) {
        fab.classList.toggle('is-visible', window.scrollY > 220);
      }
      ticking = false;
    });
  };

  const initNavObserver = () => {
    if (!('IntersectionObserver' in window)) return;
    const sections = document.querySelectorAll('main section[id]');
    const links = document.querySelectorAll('.desktop-nav a[href*="#"]');
    if (!sections.length || !links.length) return;

    if (navObserver) navObserver.disconnect();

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

  const initCarousels = () => {
    document.querySelectorAll('[data-drag-carousel]').forEach((track) => {
      if (track.dataset.carouselBound === '1') return;
      track.dataset.carouselBound = '1';

      const wrap = track.closest('[data-carousel-root]');
      const bar = wrap ? wrap.querySelector('[data-carousel-progress]') : null;
      const prevBtn = wrap ? wrap.querySelector('[data-carousel-prev]') : null;
      const nextBtn = wrap ? wrap.querySelector('[data-carousel-next]') : null;

      const updateProgress = () => {
        if (!bar) return;
        const maxScroll = Math.max(1, track.scrollWidth - track.clientWidth);
        const ratio = Math.min(1, Math.max(0, Math.abs(track.scrollLeft) / maxScroll));
        const pct = Math.max(20, Math.round(20 + ratio * 80));
        bar.style.width = `${pct}%`;
      };

      let isDown = false;
      let startX = 0;
      let startScroll = 0;

      track.addEventListener('pointerdown', (e) => {
        if (e.target.closest('button, a')) return;
        isDown = true;
        startX = e.clientX;
        startScroll = track.scrollLeft;
        track.classList.add('is-dragging');
        track.setPointerCapture(e.pointerId);
      });

      track.addEventListener('pointermove', (e) => {
        if (!isDown) return;
        const dx = e.clientX - startX;
        track.scrollLeft = startScroll - dx;
        updateProgress();
      });

      const endDrag = () => {
        if (!isDown) return;
        isDown = false;
        track.classList.remove('is-dragging');
      };

      track.addEventListener('pointerup', endDrag);
      track.addEventListener('pointercancel', endDrag);
      track.addEventListener('scroll', updateProgress, { passive: true });

      const scrollByCard = (dir) => {
        const isRtl = document.documentElement.dir === 'rtl';
        const step = Math.min(440, track.clientWidth * 0.85) * dir * (isRtl ? -1 : 1);
        track.scrollBy({
          left: step,
          behavior: prefersReducedMotion() ? 'auto' : 'smooth',
        });
      };

      if (prevBtn) prevBtn.addEventListener('click', () => scrollByCard(-1));
      if (nextBtn) nextBtn.addEventListener('click', () => scrollByCard(1));
      updateProgress();
    });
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

  const boot = () => {
    initReveals();
    initNavObserver();
    initCarousels();
    updateScrollState();
    scrollToHashTarget();
  };

  const app = document.getElementById('app');
  if (app && 'MutationObserver' in window) {
    new MutationObserver(() => requestAnimationFrame(boot)).observe(app, {
      childList: true,
      subtree: true,
    });
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot, { once: true });
  } else {
    boot();
  }
})();
