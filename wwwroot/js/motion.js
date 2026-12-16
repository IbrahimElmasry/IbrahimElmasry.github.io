(() => {
  const THEME_KEY = 'portfolio-theme';
  const prefersReducedMotion = () =>
    window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;

  let revealObserver = null;
  let countUpObserver = null;
  let navObserver = null;
  let ticking = false;
  let handledHash = null;
  let commandPaletteDotNet = null;
  let analyticsLoaded = false;

  /* ---------- Theme (Dark / Light) ---------- */
  const applyThemeMeta = (theme) => {
    const meta = document.querySelector('meta[name="theme-color"]');
    if (meta) {
      meta.setAttribute('content', theme === 'dark' ? '#0b1417' : '#f3f7f5');
    }
  };

  window.portfolioGetTheme = () => {
    const attr = document.documentElement.getAttribute('data-theme');
    if (attr === 'dark' || attr === 'light') return attr;
    try {
      const saved = localStorage.getItem(THEME_KEY);
      if (saved === 'dark' || saved === 'light') return saved;
    } catch { }
    return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
  };

  window.portfolioSetTheme = (theme) => {
    const next = theme === 'dark' ? 'dark' : 'light';
    document.documentElement.setAttribute('data-theme', next);
    try {
      localStorage.setItem(THEME_KEY, next);
    } catch { }
    applyThemeMeta(next);
    return next;
  };

  window.portfolioToggleTheme = () => {
    const current = window.portfolioGetTheme();
    return window.portfolioSetTheme(current === 'dark' ? 'light' : 'dark');
  };

  /* ---------- DNT & Optional Third-Party Analytics (Disabled by default) ---------- */
  window.portfolioIsDntEnabled = () => {
    const dnt = navigator.doNotTrack || window.doNotTrack || navigator.msDoNotTrack;
    return dnt === '1' || dnt === 'yes';
  };

  window.portfolioLoadOptionalAnalytics = (provider, siteId) => {
    if (analyticsLoaded || window.portfolioIsDntEnabled()) return false;
    const p = (provider || '').trim().toLowerCase();
    const id = (siteId || '').trim();
    if (!p || !id || p === 'none') return false;

    if (p === 'cloudflare') {
      const s = document.createElement('script');
      s.defer = true;
      s.src = 'https://static.cloudflareinsights.com/beacon.min.js';
      s.setAttribute('data-cf-beacon', JSON.stringify({ token: id }));
      document.head.appendChild(s);
      analyticsLoaded = true;
      return true;
    }

    if (p === 'goatcounter') {
      if (!/^[a-z0-9-]+$/i.test(id)) return false;
      const s = document.createElement('script');
      s.async = true;
      s.src = 'https://gc.zgo.at/count.js';
      s.setAttribute('data-goatcounter', `https://${id}.goatcounter.com/count`);
      document.head.appendChild(s);
      analyticsLoaded = true;
      return true;
    }

    return false;
  };

  /* ---------- Command Palette Global Shortcut (Ctrl+K / Cmd+K) ---------- */
  window.portfolioRegisterCommandPalette = (dotNetRef) => {
    commandPaletteDotNet = dotNetRef;
  };

  window.portfolioUnregisterCommandPalette = () => {
    commandPaletteDotNet = null;
  };

  window.portfolioFocusElement = (id) => {
    requestAnimationFrame(() => {
      const el = document.getElementById(id);
      if (el && typeof el.focus === 'function') {
        el.focus();
      }
    });
  };

  document.addEventListener('keydown', (e) => {
    if ((e.ctrlKey || e.metaKey) && !e.altKey && (e.key === 'k' || e.key === 'K')) {
      if (!commandPaletteDotNet) return;
      e.preventDefault();
      commandPaletteDotNet.invokeMethodAsync('ToggleFromShortcut').catch(() => { });
    }
  });

  /* ---------- Route Transition Fade ---------- */
  window.portfolioTriggerRouteFade = () => {
    if (prefersReducedMotion()) return;
    const main = document.getElementById('main-content');
    if (!main) return;
    main.classList.remove('route-enter');
    void main.offsetWidth;
    main.classList.add('route-enter');
  };

  /* ---------- Scroll Reveals ---------- */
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
      { threshold: 0.08, rootMargin: '0px 0px -24px 0px' }
    );

    items.forEach((el) => revealObserver.observe(el));
  };

  /* ---------- Stats Count-Up (requestAnimationFrame, prefers-reduced-motion safe) ---------- */
  const formatCount = (value, format) => {
    if (format === 'pad2') return String(Math.round(value)).padStart(2, '0');
    return Math.round(value).toLocaleString('en-US');
  };

  const runCountUp = (el) => {
    if (el.dataset.countupDone === '1') return;
    el.dataset.countupDone = '1';

    const target = Number(el.dataset.countup || '0');
    const suffix = el.dataset.countupSuffix || '';
    const format = el.dataset.countupFormat || '';
    if (!Number.isFinite(target) || target <= 0) return;

    if (prefersReducedMotion()) {
      el.textContent = `${formatCount(target, format)}${suffix}`;
      return;
    }

    const duration = 700;
    const start = performance.now();
    const tick = (now) => {
      const t = Math.min(1, (now - start) / duration);
      const eased = 1 - Math.pow(1 - t, 3);
      el.textContent = `${formatCount(target * eased, format)}${suffix}`;
      if (t < 1) requestAnimationFrame(tick);
      else el.textContent = `${formatCount(target, format)}${suffix}`;
    };
    requestAnimationFrame(tick);
  };

  const initCountUps = () => {
    const items = document.querySelectorAll('[data-countup]:not([data-countup-bound="1"])');
    if (!items.length) return;

    if (prefersReducedMotion() || !('IntersectionObserver' in window)) {
      items.forEach((el) => {
        el.dataset.countupBound = '1';
        runCountUp(el);
      });
      return;
    }

    countUpObserver ??= new IntersectionObserver(
      (entries, obs) => {
        entries.forEach((entry) => {
          if (!entry.isIntersecting) return;
          runCountUp(entry.target);
          obs.unobserve(entry.target);
        });
      },
      { threshold: 0.35 }
    );

    items.forEach((el) => {
      el.dataset.countupBound = '1';
      countUpObserver.observe(el);
    });
  };

  /* ---------- Header Shrink + Scroll FAB ---------- */
  const updateScrollState = () => {
    if (ticking) return;
    ticking = true;
    requestAnimationFrame(() => {
      const header = document.querySelector('.topbar');
      if (header) {
        header.classList.toggle('is-scrolled', window.scrollY > 12);
      }
      const fab = document.querySelector('.fab-wrap');
      if (fab) {
        fab.classList.toggle('is-visible', window.scrollY > 220);
      }
      ticking = false;
    });
  };

  /* ---------- Nav Section Highlight ---------- */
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

  /* ---------- Testimonial Drag Carousel + Gentle Auto-Advance ---------- */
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
      let isPaused = false;
      let startX = 0;
      let startScroll = 0;

      track.addEventListener('pointerdown', (e) => {
        if (e.target.closest('button, a')) return;
        isDown = true;
        isPaused = true;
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
        isPaused = false;
        track.classList.remove('is-dragging');
      };

      track.addEventListener('pointerup', endDrag);
      track.addEventListener('pointercancel', endDrag);
      track.addEventListener('scroll', updateProgress, { passive: true });

      if (wrap) {
        wrap.addEventListener('mouseenter', () => { isPaused = true; });
        wrap.addEventListener('mouseleave', () => { isPaused = false; });
        wrap.addEventListener('focusin', () => { isPaused = true; });
        wrap.addEventListener('focusout', () => { isPaused = false; });
      }

      const scrollByCard = (dir, loop = false) => {
        const isRtl = document.documentElement.dir === 'rtl';
        const maxScroll = Math.max(0, track.scrollWidth - track.clientWidth);
        if (loop && maxScroll > 8 && Math.abs(track.scrollLeft) >= maxScroll - 8) {
          track.scrollTo({ left: 0, behavior: prefersReducedMotion() ? 'auto' : 'smooth' });
          return;
        }
        const step = Math.min(440, track.clientWidth * 0.85) * dir * (isRtl ? -1 : 1);
        track.scrollBy({
          left: step,
          behavior: prefersReducedMotion() ? 'auto' : 'smooth',
        });
      };

      if (prevBtn) prevBtn.addEventListener('click', () => scrollByCard(-1));
      if (nextBtn) nextBtn.addEventListener('click', () => scrollByCard(1));

      if (!prefersReducedMotion()) {
        setInterval(() => {
          if (isPaused || isDown || document.hidden || !document.body.contains(track)) return;
          scrollByCard(1, true);
        }, 5500);
      }

      updateProgress();
    });
  };

  /* ---------- Hash Scroll & Document Helpers ---------- */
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
    initCountUps();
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
