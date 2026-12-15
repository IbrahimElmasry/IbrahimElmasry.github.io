(() => {
  async function copyToClipboard(text) {
    if (navigator.clipboard && window.isSecureContext) {
      await navigator.clipboard.writeText(text);
      return true;
    }
    const area = document.createElement('textarea');
    area.value = text;
    area.setAttribute('readonly', '');
    area.style.position = 'fixed';
    area.style.top = '-9999px';
    document.body.appendChild(area);
    area.select();
    let ok = false;
    try {
      ok = document.execCommand('copy');
    } catch {
      ok = false;
    }
    document.body.removeChild(area);
    return ok;
  }

  window.portfolioCopyText = async (text) => {
    try {
      return await copyToClipboard(text || '');
    } catch {
      return false;
    }
  };

  document.addEventListener('click', async (event) => {
    const btn = event.target.closest('button[data-copy-code="true"]');
    if (!btn) return;

    const block = btn.closest('.article-code-block');
    const codeEl = block ? block.querySelector('pre code') : null;
    if (!codeEl) return;

    const isArabic = document.documentElement.lang === 'ar';
    const defaultLabel = isArabic ? 'نسخ' : 'Copy';
    const copiedLabel = isArabic ? 'تم النسخ' : 'Copied';

    const ok = await copyToClipboard(codeEl.textContent || '');
    if (!ok) return;

    btn.textContent = copiedLabel;
    btn.classList.add('is-copied');
    btn.setAttribute('aria-label', copiedLabel);

    window.clearTimeout(btn._copyResetTimer);
    btn._copyResetTimer = window.setTimeout(() => {
      btn.textContent = defaultLabel;
      btn.classList.remove('is-copied');
      btn.removeAttribute('aria-label');
    }, 1800);
  });
})();
