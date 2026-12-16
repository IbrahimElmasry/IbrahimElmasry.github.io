(function () {
  let ctx = null;
  const cmsState = {
    section: "projects",
    selectedIndex: -1,
    docs: {},
    articleBody: "",
    mediaFiles: [],
    importParsed: null,
    importPreview: null
  };

  function slugify(value) {
    return String(value || "")
      .toLowerCase()
      .trim()
      .replace(/[^a-z0-9]+/g, "-")
      .replace(/^-+|-+$/g, "")
      .slice(0, 100);
  }

  function splitLines(text) {
    return String(text || "")
      .split(/\r?\n/)
      .map(s => s.trim())
      .filter(Boolean);
  }

  function splitComma(text) {
    return String(text || "")
      .split(",")
      .map(s => s.trim())
      .filter(Boolean);
  }

  function resolvePreviewUrl(url) {
    if (!url) return "";
    if (/^https?:\/\//i.test(url) || url.startsWith("/")) return url;
    return "";
  }

  async function loadJsonDoc(key) {
    const res = await ctx.apiFetch(`/api/admin/content/${encodeURIComponent(key)}`);
    const parsed = JSON.parse(res.content);
    cmsState.docs[key] = parsed;
    return parsed;
  }

  async function saveJsonDoc(key, data) {
    const content = JSON.stringify(data, null, 2);
    await ctx.apiFetch(`/api/admin/content/${encodeURIComponent(key)}`, {
      method: "PUT",
      body: JSON.stringify({ content })
    });
    cmsState.docs[key] = data;
  }

  function normalizeOrder(list, orderProp = "sortOrder") {
    list.forEach((item, idx) => { item[orderProp] = idx + 1; });
  }

  function swapOrder(list, idx, delta, orderProp = "sortOrder") {
    const target = idx + delta;
    if (target < 0 || target >= list.length) return false;
    const tmp = list[idx];
    list[idx] = list[target];
    list[target] = tmp;
    normalizeOrder(list, orderProp);
    return true;
  }

  function renderImageWidget(fieldId, label, currentValue) {
    const esc = ctx.escapeHtml;
    const val = currentValue || "";
    const preview = resolvePreviewUrl(val);
    return `
      <div class="field">
        <label for="${fieldId}">${esc(label)}</label>
        <div class="media-widget" data-media-widget="${fieldId}">
          <div class="media-preview-row">
            ${preview
              ? `<img src="${esc(preview)}" alt="Preview" class="media-preview-img" id="${fieldId}_preview" />`
              : `<div class="media-preview-img" id="${fieldId}_preview" style="display:flex;align-items:center;justify-content:center;font-size:0.74rem;color:var(--muted);">${val ? "Relative asset" : "No image"}</div>`}
            <div style="flex:1;min-width:180px;">
              <input id="${fieldId}" class="input" value="${esc(val)}" placeholder="/uploads/... or images/... or https://..." />
              <div class="media-actions">
                <label class="btn btn-sm btn-teal" style="margin:0;">
                  Upload Image
                  <input type="file" accept="image/jpeg,image/png,image/webp" data-upload-for="${fieldId}" style="display:none;" />
                </label>
                <button type="button" class="btn btn-sm" data-clear-for="${fieldId}">Remove</button>
              </div>
              <div class="campaign-hint">JPEG, PNG, or WebP · max 2 MB · or paste an external/site URL.</div>
            </div>
          </div>
        </div>
      </div>`;
  }

  function bindMediaWidgets(root) {
    root.querySelectorAll('input[data-upload-for]').forEach(fileInput => {
      fileInput.addEventListener("change", async () => {
        const file = fileInput.files && fileInput.files[0];
        if (!file) return;
        if (file.size > 2 * 1024 * 1024) {
          ctx.showToast("File exceeds 2 MB limit.", true);
          fileInput.value = "";
          return;
        }
        const fieldId = fileInput.dataset.uploadFor;
        const form = new FormData();
        form.append("file", file);
        try {
          const uploaded = await ctx.apiFetch("/api/admin/media/upload", { method: "POST", body: form });
          const textInput = root.querySelector(`#${fieldId}`);
          if (textInput) textInput.value = uploaded.url;
          const oldPrev = root.querySelector(`#${fieldId}_preview`);
          if (oldPrev) {
            const img = document.createElement("img");
            img.id = `${fieldId}_preview`;
            img.className = "media-preview-img";
            img.alt = "Preview";
            img.src = uploaded.url;
            oldPrev.replaceWith(img);
          }
          ctx.showToast(`Uploaded ${uploaded.fileName}. Click Save to apply.`);
        } catch (err) {
          ctx.showToast(err.message || "Image upload failed.", true);
        } finally {
          fileInput.value = "";
        }
      });
    });

    root.querySelectorAll('button[data-clear-for]').forEach(btn => {
      btn.addEventListener("click", () => {
        const fieldId = btn.dataset.clearFor;
        const textInput = root.querySelector(`#${fieldId}`);
        if (textInput) textInput.value = "";
        const oldPrev = root.querySelector(`#${fieldId}_preview`);
        if (oldPrev) {
          const box = document.createElement("div");
          box.id = `${fieldId}_preview`;
          box.className = "media-preview-img";
          box.style.cssText = "display:flex;align-items:center;justify-content:center;font-size:0.74rem;color:var(--muted);";
          box.textContent = "No image";
          oldPrev.replaceWith(box);
        }
      });
    });
  }

  // ==================== PROJECTS ====================
  async function renderProjects(root) {
    const list = await loadJsonDoc("projects");
    const esc = ctx.escapeHtml;
    const isNew = cmsState.selectedIndex === -2;
    const item = cmsState.selectedIndex >= 0 && cmsState.selectedIndex < list.length
      ? list[cmsState.selectedIndex]
      : (isNew ? {
          title: "", slug: "", period: "", role: "", status: "live",
          liveUrl: "", githubUrl: "", description: "", architecture: "",
          problem: "", solution: "", result: "",
          highlights: [], features: [], techStack: [], tags: [],
          imageUrl: "", imageAlt: "", isFeatured: true, published: true, sortOrder: list.length + 1
        } : null);

    root.innerHTML = `
      <div class="cms-header-row">
        <div>
          <h2>Projects (${list.length})</h2>
          <p class="campaign-hint" style="margin:2px 0 0;">Manage portfolio projects, case-study sections, order, visibility, and cover images.</p>
        </div>
        <button type="button" class="btn btn-primary" id="addProjectBtn">+ Add Project</button>
      </div>
      <div class="cms-grid">
        <div class="cms-list">
          ${list.map((p, i) => `
            <div class="cms-item ${cmsState.selectedIndex === i ? "selected" : ""}">
              <div class="cms-item-main">
                ${resolvePreviewUrl(p.imageUrl) ? `<img src="${esc(resolvePreviewUrl(p.imageUrl))}" class="cms-thumb" alt="" />` : ""}
                <div style="min-width:0;">
                  <div class="cms-item-title">${esc(p.title)}</div>
                  <div class="cms-item-meta">
                    <span class="pill ${p.published === false ? "pill-muted" : ""}">${p.published === false ? "Hidden" : "Published"}</span>
                    <span>/${esc(p.slug)}</span>
                  </div>
                </div>
              </div>
              <div class="cms-item-actions">
                <button type="button" class="btn btn-sm" data-p-move="-1" data-idx="${i}" ${i === 0 ? "disabled" : ""} title="Move up">↑</button>
                <button type="button" class="btn btn-sm" data-p-move="1" data-idx="${i}" ${i === list.length - 1 ? "disabled" : ""} title="Move down">↓</button>
                <button type="button" class="btn btn-sm" data-p-toggle="${i}">${p.published === false ? "Publish" : "Hide"}</button>
                <button type="button" class="btn btn-sm btn-teal" data-p-edit="${i}">Edit</button>
                <button type="button" class="btn btn-danger" data-p-del="${i}">Delete</button>
              </div>
            </div>`).join("") || '<div class="empty-state">No projects yet.</div>'}
        </div>
        <div class="cms-form-card">
          ${item ? `
            <h3>${isNew ? "New Project" : `Edit: ${esc(item.title)}`}</h3>
            <form id="projectForm">
              <div class="form-row-2">
                <div class="field"><label for="pTitle">Title *</label><input id="pTitle" class="input" required value="${esc(item.title)}" /></div>
                <div class="field"><label for="pSlug">Slug *</label><input id="pSlug" class="input" required value="${esc(item.slug)}" placeholder="my-project" /></div>
              </div>
              <div class="form-row-2">
                <div class="field"><label for="pPeriod">Period</label><input id="pPeriod" class="input" value="${esc(item.period)}" placeholder="FREELANCE · 2026" /></div>
                <div class="field"><label for="pRole">Role</label><input id="pRole" class="input" value="${esc(item.role)}" placeholder="Backend Developer" /></div>
              </div>
              <div class="form-row-2">
                <div class="field"><label for="pLiveUrl">Live URL</label><input id="pLiveUrl" class="input" value="${esc(item.liveUrl)}" placeholder="https://..." /></div>
                <div class="field"><label for="pGithubUrl">GitHub URL</label><input id="pGithubUrl" class="input" value="${esc(item.githubUrl)}" placeholder="https://github.com/..." /></div>
              </div>
              <div class="field"><label for="pDesc">Short Description *</label><textarea id="pDesc" class="input" rows="2" required>${esc(item.description)}</textarea></div>
              <div class="field"><label for="pArch">Architecture Overview</label><textarea id="pArch" class="input" rows="2">${esc(item.architecture)}</textarea></div>
              <div class="field"><label for="pProblem">Case Study — Problem</label><textarea id="pProblem" class="input" rows="2">${esc(item.problem)}</textarea></div>
              <div class="field"><label for="pSolution">Case Study — Solution</label><textarea id="pSolution" class="input" rows="2">${esc(item.solution)}</textarea></div>
              <div class="field"><label for="pResult">Case Study — Result (leave empty if no verified metric)</label><textarea id="pResult" class="input" rows="2">${esc(item.result)}</textarea></div>
              <div class="field"><label for="pFeatures">Key Features (one per line)</label><textarea id="pFeatures" class="input" rows="3">${esc((item.features || []).join("\n"))}</textarea></div>
              <div class="field"><label for="pHighlights">Highlights (one per line)</label><textarea id="pHighlights" class="input" rows="3">${esc((item.highlights || []).join("\n"))}</textarea></div>
              <div class="form-row-2">
                <div class="field"><label for="pTech">Tech Stack (comma-separated)</label><input id="pTech" class="input" value="${esc((item.techStack || []).join(", "))}" /></div>
                <div class="field"><label for="pTags">Tags (comma-separated)</label><input id="pTags" class="input" value="${esc((item.tags || []).join(", "))}" /></div>
              </div>
              ${renderImageWidget("pImageUrl", "Project Cover Image", item.imageUrl)}
              <div class="form-row-2">
                <div class="field"><label for="pImageAlt">Image Alt Text</label><input id="pImageAlt" class="input" value="${esc(item.imageAlt)}" /></div>
                <div class="field"><label for="pStatus">Status</label>
                  <select id="pStatus" class="select">
                    <option value="live" ${item.status === "live" ? "selected" : ""}>live</option>
                    <option value="github" ${item.status === "github" ? "selected" : ""}>github</option>
                  </select>
                </div>
              </div>
              <label class="checkbox-row"><input type="checkbox" id="pPublished" ${item.published !== false ? "checked" : ""} /> Published on site</label>
              <label class="checkbox-row"><input type="checkbox" id="pFeatured" ${item.isFeatured !== false ? "checked" : ""} /> Featured</label>
              <div style="display:flex;gap:8px;margin-top:12px;">
                <button type="submit" class="btn btn-teal">Save Project</button>
                <button type="button" class="btn" id="cancelProjectBtn">Cancel</button>
              </div>
            </form>` : '<p class="content-editor-help">Select a project on the left to edit, or click <strong>+ Add Project</strong>.</p>'}
        </div>
      </div>`;

    bindMediaWidgets(root);

    root.querySelector("#addProjectBtn")?.addEventListener("click", () => {
      cmsState.selectedIndex = -2;
      renderProjects(root);
    });
    root.querySelector("#cancelProjectBtn")?.addEventListener("click", () => {
      cmsState.selectedIndex = -1;
      renderProjects(root);
    });
    root.querySelectorAll("[data-p-edit]").forEach(btn => btn.addEventListener("click", () => {
      cmsState.selectedIndex = Number(btn.dataset.pEdit);
      renderProjects(root);
    }));
    root.querySelectorAll("[data-p-move]").forEach(btn => btn.addEventListener("click", async () => {
      const idx = Number(btn.dataset.idx), delta = Number(btn.dataset.pMove);
      if (!swapOrder(list, idx, delta)) return;
      try {
        await saveJsonDoc("projects", list);
        cmsState.selectedIndex = idx + delta;
        ctx.showToast("Project order saved.");
        renderProjects(root);
      } catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-p-toggle]").forEach(btn => btn.addEventListener("click", async () => {
      const idx = Number(btn.dataset.pToggle);
      list[idx].published = list[idx].published === false;
      try {
        await saveJsonDoc("projects", list);
        ctx.showToast(list[idx].published ? "Project published." : "Project hidden.");
        renderProjects(root);
      } catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-p-del]").forEach(btn => btn.addEventListener("click", async () => {
      const idx = Number(btn.dataset.pDel);
      if (!window.confirm(`Delete project "${list[idx].title}"?`)) return;
      list.splice(idx, 1);
      normalizeOrder(list);
      try {
        await saveJsonDoc("projects", list);
        cmsState.selectedIndex = -1;
        ctx.showToast("Project deleted.");
        renderProjects(root);
      } catch (e) { ctx.showToast(e.message, true); }
    }));

    const pTitle = root.querySelector("#pTitle");
    const pSlug = root.querySelector("#pSlug");
    if (isNew && pTitle && pSlug) {
      pTitle.addEventListener("input", () => { pSlug.value = slugify(pTitle.value); });
    }

    root.querySelector("#projectForm")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const slug = slugify(root.querySelector("#pSlug").value);
      if (!slug) { ctx.showToast("Enter a valid slug.", true); return; }
      const updated = {
        title: root.querySelector("#pTitle").value.trim(),
        slug,
        description: root.querySelector("#pDesc").value.trim(),
        period: root.querySelector("#pPeriod").value.trim(),
        role: root.querySelector("#pRole").value.trim(),
        architecture: root.querySelector("#pArch").value.trim(),
        problem: root.querySelector("#pProblem").value.trim(),
        solution: root.querySelector("#pSolution").value.trim(),
        result: root.querySelector("#pResult").value.trim(),
        highlights: splitLines(root.querySelector("#pHighlights").value),
        features: splitLines(root.querySelector("#pFeatures").value),
        techStack: splitComma(root.querySelector("#pTech").value),
        tags: splitComma(root.querySelector("#pTags").value),
        liveUrl: root.querySelector("#pLiveUrl").value.trim() || undefined,
        githubUrl: root.querySelector("#pGithubUrl").value.trim() || undefined,
        imageUrl: root.querySelector("#pImageUrl").value.trim(),
        imageAlt: root.querySelector("#pImageAlt").value.trim(),
        isFeatured: root.querySelector("#pFeatured").checked,
        status: root.querySelector("#pStatus").value,
        published: root.querySelector("#pPublished").checked,
        sortOrder: isNew ? list.length + 1 : (item.sortOrder || cmsState.selectedIndex + 1)
      };
      if (isNew) { list.push(updated); cmsState.selectedIndex = list.length - 1; }
      else { list[cmsState.selectedIndex] = updated; }
      normalizeOrder(list);
      try {
        await saveJsonDoc("projects", list);
        ctx.showToast("Project saved to live CMS.");
        renderProjects(root);
      } catch (err) { ctx.showToast(err.message, true); }
    });
  }

  // ==================== ARTICLES ====================
  async function renderArticles(root) {
    const list = await loadJsonDoc("articles-index");
    const esc = ctx.escapeHtml;
    const isNew = cmsState.selectedIndex === -2;
    const item = cmsState.selectedIndex >= 0 && cmsState.selectedIndex < list.length
      ? list[cmsState.selectedIndex]
      : (isNew ? {
          slug: "", file: "", title: "", date: new Date().toISOString().slice(0, 10),
          category: "BACKEND ENGINEERING", description: "", cover: "", readingTime: "5 min read", draft: true
        } : null);

    let bodyMarkdown = cmsState.articleBody || "";
    if (item && !isNew && cmsState._loadedArticleSlug !== item.slug) {
      try {
        const mdDoc = await ctx.apiFetch(`/api/admin/content/${encodeURIComponent("article-" + item.slug)}`);
        bodyMarkdown = mdDoc.content;
      } catch (_) {
        bodyMarkdown = "";
      }
      cmsState.articleBody = bodyMarkdown;
      cmsState._loadedArticleSlug = item.slug;
    }

    root.innerHTML = `
      <div class="cms-header-row">
        <div>
          <h2>Articles (${list.length})</h2>
          <p class="campaign-hint" style="margin:2px 0 0;">Create, edit, publish/draft, reorder, or delete any Markdown article dynamically (<code>article-{slug}</code>).</p>
        </div>
        <button type="button" class="btn btn-primary" id="addArticleBtn">+ New Article</button>
      </div>
      <div class="cms-grid">
        <div class="cms-list">
          ${list.map((a, i) => `
            <div class="cms-item ${cmsState.selectedIndex === i ? "selected" : ""}">
              <div class="cms-item-main">
                ${resolvePreviewUrl(a.cover) ? `<img src="${esc(resolvePreviewUrl(a.cover))}" class="cms-thumb" alt="" />` : ""}
                <div style="min-width:0;">
                  <div class="cms-item-title">${esc(a.title)}</div>
                  <div class="cms-item-meta">
                    <span class="pill ${a.draft ? "pill-warn" : ""}">${a.draft ? "Draft" : "Published"}</span>
                    <span>${esc(a.date)}</span>
                    <span>/articles/${esc(a.slug)}</span>
                  </div>
                </div>
              </div>
              <div class="cms-item-actions">
                <button type="button" class="btn btn-sm" data-a-move="-1" data-idx="${i}" ${i === 0 ? "disabled" : ""}>↑</button>
                <button type="button" class="btn btn-sm" data-a-move="1" data-idx="${i}" ${i === list.length - 1 ? "disabled" : ""}>↓</button>
                <button type="button" class="btn btn-sm" data-a-toggle="${i}">${a.draft ? "Publish" : "Set Draft"}</button>
                <button type="button" class="btn btn-sm btn-teal" data-a-edit="${i}">Edit</button>
                <button type="button" class="btn btn-danger" data-a-del="${i}">Delete</button>
              </div>
            </div>`).join("") || '<div class="empty-state">No articles yet.</div>'}
        </div>
        <div class="cms-form-card">
          ${item ? `
            <h3>${isNew ? "New Article" : `Edit: ${esc(item.title)}`}</h3>
            <form id="articleForm">
              <div class="form-row-2">
                <div class="field"><label for="aTitle">Title *</label><input id="aTitle" class="input" required value="${esc(item.title)}" /></div>
                <div class="field"><label for="aSlug">Slug * (lowercase, hyphens)</label><input id="aSlug" class="input" required value="${esc(item.slug)}" ${isNew ? "" : "readonly"} placeholder="my-new-article" /></div>
              </div>
              <div class="form-row-2">
                <div class="field"><label for="aDate">Date (YYYY-MM-DD)</label><input id="aDate" class="input" value="${esc(item.date)}" /></div>
                <div class="field"><label for="aCategory">Category</label><input id="aCategory" class="input" value="${esc(item.category)}" /></div>
              </div>
              <div class="field"><label for="aReadTime">Reading Time</label><input id="aReadTime" class="input" value="${esc(item.readingTime)}" placeholder="6 min read" /></div>
              <div class="field"><label for="aDesc">Excerpt / Summary *</label><textarea id="aDesc" class="input" rows="2" required>${esc(item.description)}</textarea></div>
              ${renderImageWidget("aCover", "Cover Image (optional — editorial SVG used if empty)", item.cover)}
              <label class="checkbox-row"><input type="checkbox" id="aDraft" ${item.draft ? "checked" : ""} /> Keep as Draft (hidden from public site)</label>
              <div class="field">
                <label for="aBody">Markdown Body *</label>
                <textarea id="aBody" class="input" rows="12" required style="font-family:ui-monospace,Consolas,monospace;font-size:0.84rem;">${esc(bodyMarkdown)}</textarea>
              </div>
              <div style="display:flex;gap:8px;margin-top:12px;">
                <button type="submit" class="btn btn-teal">Save Article</button>
                <button type="button" class="btn" id="cancelArticleBtn">Cancel</button>
              </div>
            </form>` : '<p class="content-editor-help">Select an article to edit or click <strong>+ New Article</strong>.</p>'}
        </div>
      </div>`;

    bindMediaWidgets(root);

    root.querySelector("#addArticleBtn")?.addEventListener("click", () => {
      cmsState.selectedIndex = -2;
      cmsState.articleBody = "# Article Title\n\nWrite your article in Markdown here.";
      cmsState._loadedArticleSlug = null;
      renderArticles(root);
    });
    root.querySelector("#cancelArticleBtn")?.addEventListener("click", () => {
      cmsState.selectedIndex = -1;
      cmsState._loadedArticleSlug = null;
      renderArticles(root);
    });
    root.querySelectorAll("[data-a-edit]").forEach(btn => btn.addEventListener("click", () => {
      cmsState.selectedIndex = Number(btn.dataset.aEdit);
      cmsState._loadedArticleSlug = null;
      renderArticles(root);
    }));
    root.querySelectorAll("[data-a-move]").forEach(btn => btn.addEventListener("click", async () => {
      const idx = Number(btn.dataset.idx), delta = Number(btn.dataset.aMove);
      if (!swapOrder(list, idx, delta)) return;
      try {
        await saveJsonDoc("articles-index", list);
        cmsState.selectedIndex = idx + delta;
        ctx.showToast("Article order saved.");
        renderArticles(root);
      } catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-a-toggle]").forEach(btn => btn.addEventListener("click", async () => {
      const idx = Number(btn.dataset.aToggle);
      list[idx].draft = !list[idx].draft;
      try {
        await saveJsonDoc("articles-index", list);
        ctx.showToast(list[idx].draft ? "Article set to Draft." : "Article published.");
        renderArticles(root);
      } catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-a-del]").forEach(btn => btn.addEventListener("click", async () => {
      const idx = Number(btn.dataset.aDel);
      const target = list[idx];
      if (!window.confirm(`Delete article "${target.title}" and its Markdown document?`)) return;
      list.splice(idx, 1);
      try {
        await saveJsonDoc("articles-index", list);
        try { await ctx.apiFetch(`/api/admin/content/${encodeURIComponent("article-" + target.slug)}`, { method: "DELETE" }); } catch (_) {}
        cmsState.selectedIndex = -1;
        cmsState._loadedArticleSlug = null;
        ctx.showToast("Article deleted.");
        renderArticles(root);
      } catch (e) { ctx.showToast(e.message, true); }
    }));

    const aTitle = root.querySelector("#aTitle");
    const aSlug = root.querySelector("#aSlug");
    if (isNew && aTitle && aSlug) {
      aTitle.addEventListener("input", () => { aSlug.value = slugify(aTitle.value); });
    }

    root.querySelector("#articleForm")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const slug = slugify(root.querySelector("#aSlug").value);
      if (!/^[a-z0-9][a-z0-9-]{0,100}$/.test(slug)) {
        ctx.showToast("Slug must contain lowercase letters, numbers, and hyphens only.", true);
        return;
      }
      if (isNew && list.some(a => a.slug === slug)) {
        ctx.showToast(`An article with slug "${slug}" already exists.`, true);
        return;
      }
      const body = root.querySelector("#aBody").value;
      if (!body.trim()) { ctx.showToast("Markdown body cannot be empty.", true); return; }

      const updated = {
        slug,
        file: `${slug}.md`,
        title: root.querySelector("#aTitle").value.trim(),
        date: root.querySelector("#aDate").value.trim(),
        category: root.querySelector("#aCategory").value.trim(),
        description: root.querySelector("#aDesc").value.trim(),
        cover: root.querySelector("#aCover").value.trim(),
        readingTime: root.querySelector("#aReadTime").value.trim(),
        draft: root.querySelector("#aDraft").checked
      };

      try {
        await ctx.apiFetch(`/api/admin/content/${encodeURIComponent("article-" + slug)}`, {
          method: "PUT",
          body: JSON.stringify({ content: body })
        });
        if (isNew) { list.unshift(updated); cmsState.selectedIndex = 0; }
        else { list[cmsState.selectedIndex] = updated; }
        await saveJsonDoc("articles-index", list);
        cmsState.articleBody = body;
        cmsState._loadedArticleSlug = slug;
        ctx.showToast("Article and Markdown body saved.");
        renderArticles(root);
      } catch (err) { ctx.showToast(err.message, true); }
    });
  }

  // ==================== COURSES ====================
  async function renderCourses(root) {
    const list = await loadJsonDoc("courses");
    const esc = ctx.escapeHtml;
    const isNew = cmsState.selectedIndex === -2;
    const item = cmsState.selectedIndex >= 0 && cmsState.selectedIndex < list.length
      ? list[cmsState.selectedIndex]
      : (isNew ? { id: "", title: "", titleAr: "", summary: "", summaryAr: "", tags: [], published: true, sortOrder: list.length + 1 } : null);

    root.innerHTML = `
      <div class="cms-header-row">
        <div><h2>Course Tracks (${list.length})</h2><p class="campaign-hint" style="margin:2px 0 0;">Manage upcoming course tracks shown on /courses and in the waitlist modal.</p></div>
        <button type="button" class="btn btn-primary" id="addCourseBtn">+ Add Track</button>
      </div>
      <div class="cms-grid">
        <div class="cms-list">
          ${list.map((c, i) => `
            <div class="cms-item ${cmsState.selectedIndex === i ? "selected" : ""}">
              <div style="min-width:0;flex:1;">
                <div class="cms-item-title">${esc(c.title)}</div>
                <div class="cms-item-meta">
                  <span class="pill ${c.published === false ? "pill-muted" : ""}">${c.published === false ? "Hidden" : "Published"}</span>
                  <span>${esc(c.titleAr || "")}</span>
                </div>
              </div>
              <div class="cms-item-actions">
                <button type="button" class="btn btn-sm" data-c-move="-1" data-idx="${i}" ${i === 0 ? "disabled" : ""}>↑</button>
                <button type="button" class="btn btn-sm" data-c-move="1" data-idx="${i}" ${i === list.length - 1 ? "disabled" : ""}>↓</button>
                <button type="button" class="btn btn-sm" data-c-toggle="${i}">${c.published === false ? "Publish" : "Hide"}</button>
                <button type="button" class="btn btn-sm btn-teal" data-c-edit="${i}">Edit</button>
                <button type="button" class="btn btn-danger" data-c-del="${i}">Delete</button>
              </div>
            </div>`).join("") || '<div class="empty-state">No course tracks.</div>'}
        </div>
        <div class="cms-form-card">
          ${item ? `
            <h3>${isNew ? "New Course Track" : `Edit: ${esc(item.title)}`}</h3>
            <form id="courseForm">
              <div class="field"><label for="cId">Track ID</label><input id="cId" class="input" required value="${esc(item.id)}" placeholder="system-design" /></div>
              <div class="form-row-2">
                <div class="field"><label for="cTitle">Title (EN) *</label><input id="cTitle" class="input" required value="${esc(item.title)}" /></div>
                <div class="field"><label for="cTitleAr">Title (AR)</label><input id="cTitleAr" class="input" dir="rtl" value="${esc(item.titleAr)}" /></div>
              </div>
              <div class="field"><label for="cSum">Summary (EN) *</label><textarea id="cSum" class="input" rows="2" required>${esc(item.summary)}</textarea></div>
              <div class="field"><label for="cSumAr">Summary (AR)</label><textarea id="cSumAr" class="input" dir="rtl" rows="2">${esc(item.summaryAr)}</textarea></div>
              <div class="field"><label for="cTags">Topic Tags (comma-separated)</label><input id="cTags" class="input" value="${esc((item.tags || []).join(", "))}" /></div>
              <label class="checkbox-row"><input type="checkbox" id="cPub" ${item.published !== false ? "checked" : ""} /> Published on site</label>
              <div style="display:flex;gap:8px;margin-top:12px;">
                <button type="submit" class="btn btn-teal">Save Track</button>
                <button type="button" class="btn" id="cancelCourseBtn">Cancel</button>
              </div>
            </form>` : '<p class="content-editor-help">Select a course track or click <strong>+ Add Track</strong>.</p>'}
        </div>
      </div>`;

    root.querySelector("#addCourseBtn")?.addEventListener("click", () => { cmsState.selectedIndex = -2; renderCourses(root); });
    root.querySelector("#cancelCourseBtn")?.addEventListener("click", () => { cmsState.selectedIndex = -1; renderCourses(root); });
    root.querySelectorAll("[data-c-edit]").forEach(b => b.addEventListener("click", () => { cmsState.selectedIndex = Number(b.dataset.cEdit); renderCourses(root); }));
    root.querySelectorAll("[data-c-move]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.idx), d = Number(b.dataset.cMove);
      if (!swapOrder(list, idx, d)) return;
      try { await saveJsonDoc("courses", list); cmsState.selectedIndex = idx + d; ctx.showToast("Course order saved."); renderCourses(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-c-toggle]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.cToggle);
      list[idx].published = list[idx].published === false;
      try { await saveJsonDoc("courses", list); ctx.showToast("Course visibility updated."); renderCourses(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-c-del]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.cDel);
      if (!window.confirm(`Delete track "${list[idx].title}"?`)) return;
      list.splice(idx, 1); normalizeOrder(list);
      try { await saveJsonDoc("courses", list); cmsState.selectedIndex = -1; ctx.showToast("Course deleted."); renderCourses(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));

    const cTitle = root.querySelector("#cTitle"), cId = root.querySelector("#cId");
    if (isNew && cTitle && cId) cTitle.addEventListener("input", () => { cId.value = slugify(cTitle.value); });

    root.querySelector("#courseForm")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const updated = {
        id: slugify(root.querySelector("#cId").value) || slugify(root.querySelector("#cTitle").value),
        title: root.querySelector("#cTitle").value.trim(),
        titleAr: root.querySelector("#cTitleAr").value.trim(),
        summary: root.querySelector("#cSum").value.trim(),
        summaryAr: root.querySelector("#cSumAr").value.trim(),
        tags: splitComma(root.querySelector("#cTags").value),
        published: root.querySelector("#cPub").checked,
        sortOrder: isNew ? list.length + 1 : (item.sortOrder || cmsState.selectedIndex + 1)
      };
      if (isNew) { list.push(updated); cmsState.selectedIndex = list.length - 1; }
      else { list[cmsState.selectedIndex] = updated; }
      normalizeOrder(list);
      try { await saveJsonDoc("courses", list); ctx.showToast("Course track saved."); renderCourses(root); }
      catch (err) { ctx.showToast(err.message, true); }
    });
  }

  // ==================== SERVICES ====================
  async function renderServices(root) {
    const list = await loadJsonDoc("services");
    const esc = ctx.escapeHtml;
    const isNew = cmsState.selectedIndex === -2;
    const item = cmsState.selectedIndex >= 0 && cmsState.selectedIndex < list.length
      ? list[cmsState.selectedIndex]
      : (isNew ? { title: "", description: "", capabilities: [], projectSlug: "", projectTitle: "", icon: "✦", published: true, sortOrder: list.length + 1 } : null);

    root.innerHTML = `
      <div class="cms-header-row">
        <div><h2>Services (${list.length})</h2><p class="campaign-hint" style="margin:2px 0 0;">Manage backend service offerings and capability bullets.</p></div>
        <button type="button" class="btn btn-primary" id="addServiceBtn">+ Add Service</button>
      </div>
      <div class="cms-grid">
        <div class="cms-list">
          ${list.map((s, i) => `
            <div class="cms-item ${cmsState.selectedIndex === i ? "selected" : ""}">
              <div style="min-width:0;flex:1;">
                <div class="cms-item-title">${esc(s.icon || "")} ${esc(s.title)}</div>
                <div class="cms-item-meta"><span class="pill ${s.published === false ? "pill-muted" : ""}">${s.published === false ? "Hidden" : "Published"}</span></div>
              </div>
              <div class="cms-item-actions">
                <button type="button" class="btn btn-sm" data-s-move="-1" data-idx="${i}" ${i === 0 ? "disabled" : ""}>↑</button>
                <button type="button" class="btn btn-sm" data-s-move="1" data-idx="${i}" ${i === list.length - 1 ? "disabled" : ""}>↓</button>
                <button type="button" class="btn btn-sm" data-s-toggle="${i}">${s.published === false ? "Publish" : "Hide"}</button>
                <button type="button" class="btn btn-sm btn-teal" data-s-edit="${i}">Edit</button>
                <button type="button" class="btn btn-danger" data-s-del="${i}">Delete</button>
              </div>
            </div>`).join("") || '<div class="empty-state">No services.</div>'}
        </div>
        <div class="cms-form-card">
          ${item ? `
            <h3>${isNew ? "New Service" : `Edit: ${esc(item.title)}`}</h3>
            <form id="serviceForm">
              <div class="form-row-2">
                <div class="field"><label for="sTitle">Title *</label><input id="sTitle" class="input" required value="${esc(item.title)}" /></div>
                <div class="field"><label for="sIcon">Icon Symbol</label><input id="sIcon" class="input" value="${esc(item.icon)}" /></div>
              </div>
              <div class="field"><label for="sDesc">Description *</label><textarea id="sDesc" class="input" rows="3" required>${esc(item.description)}</textarea></div>
              <div class="field"><label for="sCaps">Capabilities (one per line)</label><textarea id="sCaps" class="input" rows="4">${esc((item.capabilities || []).join("\n"))}</textarea></div>
              <div class="form-row-2">
                <div class="field"><label for="sSlug">Related Project Slug</label><input id="sSlug" class="input" value="${esc(item.projectSlug)}" /></div>
                <div class="field"><label for="sPTitle">Related Project Title</label><input id="sPTitle" class="input" value="${esc(item.projectTitle)}" /></div>
              </div>
              <label class="checkbox-row"><input type="checkbox" id="sPub" ${item.published !== false ? "checked" : ""} /> Published on site</label>
              <div style="display:flex;gap:8px;margin-top:12px;">
                <button type="submit" class="btn btn-teal">Save Service</button>
                <button type="button" class="btn" id="cancelServiceBtn">Cancel</button>
              </div>
            </form>` : '<p class="content-editor-help">Select a service or click <strong>+ Add Service</strong>.</p>'}
        </div>
      </div>`;

    root.querySelector("#addServiceBtn")?.addEventListener("click", () => { cmsState.selectedIndex = -2; renderServices(root); });
    root.querySelector("#cancelServiceBtn")?.addEventListener("click", () => { cmsState.selectedIndex = -1; renderServices(root); });
    root.querySelectorAll("[data-s-edit]").forEach(b => b.addEventListener("click", () => { cmsState.selectedIndex = Number(b.dataset.sEdit); renderServices(root); }));
    root.querySelectorAll("[data-s-move]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.idx), d = Number(b.dataset.sMove);
      if (!swapOrder(list, idx, d)) return;
      try { await saveJsonDoc("services", list); cmsState.selectedIndex = idx + d; ctx.showToast("Service order saved."); renderServices(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-s-toggle]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.sToggle);
      list[idx].published = list[idx].published === false;
      try { await saveJsonDoc("services", list); ctx.showToast("Service visibility updated."); renderServices(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-s-del]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.sDel);
      if (!window.confirm(`Delete service "${list[idx].title}"?`)) return;
      list.splice(idx, 1); normalizeOrder(list);
      try { await saveJsonDoc("services", list); cmsState.selectedIndex = -1; ctx.showToast("Service deleted."); renderServices(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelector("#serviceForm")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const updated = {
        title: root.querySelector("#sTitle").value.trim(),
        description: root.querySelector("#sDesc").value.trim(),
        capabilities: splitLines(root.querySelector("#sCaps").value),
        projectSlug: root.querySelector("#sSlug").value.trim(),
        projectTitle: root.querySelector("#sPTitle").value.trim(),
        icon: root.querySelector("#sIcon").value.trim() || "✦",
        published: root.querySelector("#sPub").checked,
        sortOrder: isNew ? list.length + 1 : (item.sortOrder || cmsState.selectedIndex + 1)
      };
      if (isNew) { list.push(updated); cmsState.selectedIndex = list.length - 1; }
      else { list[cmsState.selectedIndex] = updated; }
      normalizeOrder(list);
      try { await saveJsonDoc("services", list); ctx.showToast("Service saved."); renderServices(root); }
      catch (err) { ctx.showToast(err.message, true); }
    });
  }

  // ==================== DEVCARE PACKAGES ====================
  function syncTopLevelDevCarePrices(doc) {
    const pkgs = Array.isArray(doc.packages) ? doc.packages : [];
    const findPrice = (id, fallback) => {
      const match = pkgs.find(p => p.id === id);
      return match && Number(match.price) > 0 ? Number(match.price) : fallback;
    };
    doc.devCareQuarterly = findPrice("devcare-quarterly", Number(doc.devCareQuarterly) || 90);
    doc.devCareAnnual = findPrice("devcare-annual", Number(doc.devCareAnnual) || 300);
    doc.devCarePlusQuarterly = findPrice("devcare-plus-quarterly", Number(doc.devCarePlusQuarterly) || 120);
    doc.devCarePlusAnnual = findPrice("devcare-plus-annual", Number(doc.devCarePlusAnnual) || 400);
  }

  async function renderDevCare(root) {
    const doc = await loadJsonDoc("devcare-pricing");
    if (!Array.isArray(doc.packages)) doc.packages = [];
    const list = doc.packages;
    const esc = ctx.escapeHtml;
    const isNew = cmsState.selectedIndex === -2;
    const item = cmsState.selectedIndex >= 0 && cmsState.selectedIndex < list.length
      ? list[cmsState.selectedIndex]
      : (isNew ? {
          id: "", name: "", nameAr: "", tier: "DevCare", billingCycle: "Quarterly",
          price: 90, monthlyEquivalent: "$30/mo", savingsText: "", savingsTextAr: "",
          badge: "", badgeAr: "", imageUrl: "images/services/devcare.svg",
          highlights: [], highlightsAr: [], published: true, sortOrder: list.length + 1
        } : null);

    root.innerHTML = `
      <div class="cms-header-row">
        <div>
          <h2>DevCare Packages (${list.length})</h2>
          <p class="campaign-hint" style="margin:2px 0 0;">Add, edit, reorder, hide, or delete DevCare packages. Standard tier prices stay synced automatically.</p>
        </div>
        <button type="button" class="btn btn-primary" id="addPkgBtn">+ Add Package</button>
      </div>
      <div class="cms-grid">
        <div class="cms-list">
          ${list.map((p, i) => `
            <div class="cms-item ${cmsState.selectedIndex === i ? "selected" : ""}">
              <div style="min-width:0;flex:1;">
                <div class="cms-item-title">${esc(p.name)} — $${Number(p.price)}</div>
                <div class="cms-item-meta">
                  <span class="pill ${p.published === false ? "pill-muted" : ""}">${p.published === false ? "Hidden" : "Published"}</span>
                  <span>${esc(p.tier)} · ${esc(p.billingCycle)}</span>
                </div>
              </div>
              <div class="cms-item-actions">
                <button type="button" class="btn btn-sm" data-d-move="-1" data-idx="${i}" ${i === 0 ? "disabled" : ""}>↑</button>
                <button type="button" class="btn btn-sm" data-d-move="1" data-idx="${i}" ${i === list.length - 1 ? "disabled" : ""}>↓</button>
                <button type="button" class="btn btn-sm" data-d-toggle="${i}">${p.published === false ? "Publish" : "Hide"}</button>
                <button type="button" class="btn btn-sm btn-teal" data-d-edit="${i}">Edit</button>
                <button type="button" class="btn btn-danger" data-d-del="${i}">Delete</button>
              </div>
            </div>`).join("") || '<div class="empty-state">No packages configured.</div>'}
        </div>
        <div class="cms-form-card">
          ${item ? `
            <h3>${isNew ? "New DevCare Package" : `Edit: ${esc(item.name)}`}</h3>
            <form id="pkgForm">
              <div class="form-row-2">
                <div class="field"><label for="dName">Name (EN) *</label><input id="dName" class="input" required value="${esc(item.name)}" /></div>
                <div class="field"><label for="dNameAr">Name (AR)</label><input id="dNameAr" class="input" dir="rtl" value="${esc(item.nameAr)}" /></div>
              </div>
              <div class="form-row-2">
                <div class="field"><label for="dId">ID *</label><input id="dId" class="input" required value="${esc(item.id)}" /></div>
                <div class="field"><label for="dTier">Tier</label><input id="dTier" class="input" value="${esc(item.tier)}" placeholder="DevCare or DevCare Plus" /></div>
              </div>
              <div class="form-row-2">
                <div class="field"><label for="dCycle">Billing Cycle</label>
                  <select id="dCycle" class="select">
                    <option value="Quarterly" ${item.billingCycle === "Quarterly" ? "selected" : ""}>Quarterly</option>
                    <option value="Annual" ${item.billingCycle === "Annual" ? "selected" : ""}>Annual</option>
                    <option value="Monthly" ${item.billingCycle === "Monthly" ? "selected" : ""}>Monthly</option>
                  </select>
                </div>
                <div class="field"><label for="dPrice">Price (USD) *</label><input id="dPrice" class="input" type="number" min="1" step="1" required value="${Number(item.price)}" /></div>
              </div>
              <div class="form-row-2">
                <div class="field"><label for="dMonthly">Monthly Equivalent</label><input id="dMonthly" class="input" value="${esc(item.monthlyEquivalent)}" placeholder="$25/mo" /></div>
                <div class="field"><label for="dBadge">Badge (EN)</label><input id="dBadge" class="input" value="${esc(item.badge)}" placeholder="Best Value · Saves 2 months" /></div>
              </div>
              <div class="form-row-2">
                <div class="field"><label for="dSavings">Savings Text (EN)</label><input id="dSavings" class="input" value="${esc(item.savingsText)}" /></div>
                <div class="field"><label for="dSavingsAr">Savings Text (AR)</label><input id="dSavingsAr" class="input" dir="rtl" value="${esc(item.savingsTextAr)}" /></div>
              </div>
              <div class="field"><label for="dBadgeAr">Badge (AR)</label><input id="dBadgeAr" class="input" dir="rtl" value="${esc(item.badgeAr)}" /></div>
              ${renderImageWidget("dImage", "Package Image", item.imageUrl)}
              <div class="field"><label for="dHi">Highlights (EN, one per line)</label><textarea id="dHi" class="input" rows="4">${esc((item.highlights || []).join("\n"))}</textarea></div>
              <div class="field"><label for="dHiAr">Highlights (AR, one per line)</label><textarea id="dHiAr" class="input" dir="rtl" rows="4">${esc((item.highlightsAr || []).join("\n"))}</textarea></div>
              <label class="checkbox-row"><input type="checkbox" id="dPub" ${item.published !== false ? "checked" : ""} /> Published on site</label>
              <div style="display:flex;gap:8px;margin-top:12px;">
                <button type="submit" class="btn btn-teal">Save Package</button>
                <button type="button" class="btn" id="cancelPkgBtn">Cancel</button>
              </div>
            </form>` : '<p class="content-editor-help">Select a package or click <strong>+ Add Package</strong>.</p>'}
        </div>
      </div>`;

    bindMediaWidgets(root);

    root.querySelector("#addPkgBtn")?.addEventListener("click", () => { cmsState.selectedIndex = -2; renderDevCare(root); });
    root.querySelector("#cancelPkgBtn")?.addEventListener("click", () => { cmsState.selectedIndex = -1; renderDevCare(root); });
    root.querySelectorAll("[data-d-edit]").forEach(b => b.addEventListener("click", () => { cmsState.selectedIndex = Number(b.dataset.dEdit); renderDevCare(root); }));
    root.querySelectorAll("[data-d-move]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.idx), d = Number(b.dataset.dMove);
      if (!swapOrder(list, idx, d)) return;
      syncTopLevelDevCarePrices(doc);
      try { await saveJsonDoc("devcare-pricing", doc); cmsState.selectedIndex = idx + d; ctx.showToast("Package order saved."); renderDevCare(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-d-toggle]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.dToggle);
      list[idx].published = list[idx].published === false;
      syncTopLevelDevCarePrices(doc);
      try { await saveJsonDoc("devcare-pricing", doc); ctx.showToast("Package visibility updated."); renderDevCare(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-d-del]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.dDel);
      if (!window.confirm(`Delete package "${list[idx].name}"?`)) return;
      list.splice(idx, 1); normalizeOrder(list);
      syncTopLevelDevCarePrices(doc);
      try { await saveJsonDoc("devcare-pricing", doc); cmsState.selectedIndex = -1; ctx.showToast("Package deleted."); renderDevCare(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));

    const dName = root.querySelector("#dName"), dId = root.querySelector("#dId");
    if (isNew && dName && dId) dName.addEventListener("input", () => { dId.value = slugify(dName.value); });

    root.querySelector("#pkgForm")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const updated = {
        id: slugify(root.querySelector("#dId").value) || slugify(root.querySelector("#dName").value),
        name: root.querySelector("#dName").value.trim(),
        nameAr: root.querySelector("#dNameAr").value.trim(),
        tier: root.querySelector("#dTier").value.trim() || "DevCare",
        billingCycle: root.querySelector("#dCycle").value,
        price: Number(root.querySelector("#dPrice").value),
        monthlyEquivalent: root.querySelector("#dMonthly").value.trim(),
        savingsText: root.querySelector("#dSavings").value.trim(),
        savingsTextAr: root.querySelector("#dSavingsAr").value.trim(),
        badge: root.querySelector("#dBadge").value.trim(),
        badgeAr: root.querySelector("#dBadgeAr").value.trim(),
        imageUrl: root.querySelector("#dImage").value.trim(),
        highlights: splitLines(root.querySelector("#dHi").value),
        highlightsAr: splitLines(root.querySelector("#dHiAr").value),
        published: root.querySelector("#dPub").checked,
        sortOrder: isNew ? list.length + 1 : (item.sortOrder || cmsState.selectedIndex + 1)
      };
      if (isNew) { list.push(updated); cmsState.selectedIndex = list.length - 1; }
      else { list[cmsState.selectedIndex] = updated; }
      normalizeOrder(list);
      syncTopLevelDevCarePrices(doc);
      try { await saveJsonDoc("devcare-pricing", doc); ctx.showToast("DevCare package saved."); renderDevCare(root); }
      catch (err) { ctx.showToast(err.message, true); }
    });
  }

  // ==================== TESTIMONIALS ====================
  async function renderTestimonials(root) {
    const list = await loadJsonDoc("testimonials");
    const esc = ctx.escapeHtml;
    const isNew = cmsState.selectedIndex === -2;
    const item = cmsState.selectedIndex >= 0 && cmsState.selectedIndex < list.length
      ? list[cmsState.selectedIndex]
      : (isNew ? { Author: "", Role: "", Company: "", Relationship: "", Project: "", SkillHighlight: "", Quote: "", Date: String(new Date().getFullYear()), AvatarUrl: "", Published: true, SortOrder: list.length + 1 } : null);

    root.innerHTML = `
      <div class="cms-header-row">
        <div><h2>Testimonials (${list.length})</h2><p class="campaign-hint" style="margin:2px 0 0;">Keep client and supervisor quotes verbatim. Upload optional avatars or reorder cards.</p></div>
        <button type="button" class="btn btn-primary" id="addTestiBtn">+ Add Testimonial</button>
      </div>
      <div class="cms-grid">
        <div class="cms-list">
          ${list.map((t, i) => `
            <div class="cms-item ${cmsState.selectedIndex === i ? "selected" : ""}">
              <div class="cms-item-main">
                ${resolvePreviewUrl(t.AvatarUrl || t.avatarUrl) ? `<img src="${esc(resolvePreviewUrl(t.AvatarUrl || t.avatarUrl))}" class="cms-thumb" style="border-radius:50%;width:44px;height:44px;" alt="" />` : ""}
                <div style="min-width:0;">
                  <div class="cms-item-title">${esc(t.Author || t.author)}</div>
                  <div class="cms-item-meta">
                    <span class="pill ${(t.Published === false || t.published === false) ? "pill-muted" : ""}">${(t.Published === false || t.published === false) ? "Hidden" : "Published"}</span>
                    <span>${esc(t.Company || t.company || "")}</span>
                  </div>
                </div>
              </div>
              <div class="cms-item-actions">
                <button type="button" class="btn btn-sm" data-t-move="-1" data-idx="${i}" ${i === 0 ? "disabled" : ""}>↑</button>
                <button type="button" class="btn btn-sm" data-t-move="1" data-idx="${i}" ${i === list.length - 1 ? "disabled" : ""}>↓</button>
                <button type="button" class="btn btn-sm" data-t-toggle="${i}">${t.Published === false ? "Publish" : "Hide"}</button>
                <button type="button" class="btn btn-sm btn-teal" data-t-edit="${i}">Edit</button>
                <button type="button" class="btn btn-danger" data-t-del="${i}">Delete</button>
              </div>
            </div>`).join("") || '<div class="empty-state">No testimonials.</div>'}
        </div>
        <div class="cms-form-card">
          ${item ? `
            <h3>${isNew ? "New Testimonial" : `Edit: ${esc(item.Author || item.author)}`}</h3>
            <form id="testiForm">
              <div class="form-row-2">
                <div class="field"><label for="tAuthor">Author *</label><input id="tAuthor" class="input" required value="${esc(item.Author || item.author)}" /></div>
                <div class="field"><label for="tDate">Year / Date</label><input id="tDate" class="input" value="${esc(item.Date || item.date)}" /></div>
              </div>
              <div class="form-row-2">
                <div class="field"><label for="tRole">Role *</label><input id="tRole" class="input" required value="${esc(item.Role || item.role)}" /></div>
                <div class="field"><label for="tCompany">Company / Organization</label><input id="tCompany" class="input" value="${esc(item.Company || item.company)}" /></div>
              </div>
              <div class="form-row-2">
                <div class="field"><label for="tRel">Relationship</label><input id="tRel" class="input" value="${esc(item.Relationship || item.relationship)}" /></div>
                <div class="field"><label for="tProj">Project</label><input id="tProj" class="input" value="${esc(item.Project || item.project)}" /></div>
              </div>
              <div class="field"><label for="tSkill">Skill Highlight</label><input id="tSkill" class="input" value="${esc(item.SkillHighlight || item.skillHighlight)}" /></div>
              <div class="field"><label for="tQuote">Quote (verbatim) *</label><textarea id="tQuote" class="input" rows="4" required>${esc(item.Quote || item.quote)}</textarea></div>
              ${renderImageWidget("tAvatar", "Author Avatar Image (optional)", item.AvatarUrl || item.avatarUrl)}
              <label class="checkbox-row"><input type="checkbox" id="tPub" ${item.Published !== false ? "checked" : ""} /> Published on site</label>
              <div style="display:flex;gap:8px;margin-top:12px;">
                <button type="submit" class="btn btn-teal">Save Testimonial</button>
                <button type="button" class="btn" id="cancelTestiBtn">Cancel</button>
              </div>
            </form>` : '<p class="content-editor-help">Select a testimonial or click <strong>+ Add Testimonial</strong>.</p>'}
        </div>
      </div>`;

    bindMediaWidgets(root);

    root.querySelector("#addTestiBtn")?.addEventListener("click", () => { cmsState.selectedIndex = -2; renderTestimonials(root); });
    root.querySelector("#cancelTestiBtn")?.addEventListener("click", () => { cmsState.selectedIndex = -1; renderTestimonials(root); });
    root.querySelectorAll("[data-t-edit]").forEach(b => b.addEventListener("click", () => { cmsState.selectedIndex = Number(b.dataset.tEdit); renderTestimonials(root); }));
    root.querySelectorAll("[data-t-move]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.idx), d = Number(b.dataset.tMove);
      if (!swapOrder(list, idx, d, "SortOrder")) return;
      try { await saveJsonDoc("testimonials", list); cmsState.selectedIndex = idx + d; ctx.showToast("Testimonial order saved."); renderTestimonials(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-t-toggle]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.tToggle);
      list[idx].Published = list[idx].Published === false;
      try { await saveJsonDoc("testimonials", list); ctx.showToast("Testimonial visibility updated."); renderTestimonials(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-t-del]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.tDel);
      if (!window.confirm(`Delete testimonial by "${list[idx].Author}"?`)) return;
      list.splice(idx, 1); normalizeOrder(list, "SortOrder");
      try { await saveJsonDoc("testimonials", list); cmsState.selectedIndex = -1; ctx.showToast("Testimonial deleted."); renderTestimonials(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelector("#testiForm")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const updated = {
        Author: root.querySelector("#tAuthor").value.trim(),
        Role: root.querySelector("#tRole").value.trim(),
        Company: root.querySelector("#tCompany").value.trim(),
        Relationship: root.querySelector("#tRel").value.trim(),
        Project: root.querySelector("#tProj").value.trim(),
        SkillHighlight: root.querySelector("#tSkill").value.trim(),
        Quote: root.querySelector("#tQuote").value.trim(),
        Date: root.querySelector("#tDate").value.trim(),
        AvatarUrl: root.querySelector("#tAvatar").value.trim(),
        Published: root.querySelector("#tPub").checked,
        SortOrder: isNew ? list.length + 1 : (item.SortOrder || cmsState.selectedIndex + 1)
      };
      if (isNew) { list.push(updated); cmsState.selectedIndex = list.length - 1; }
      else { list[cmsState.selectedIndex] = updated; }
      normalizeOrder(list, "SortOrder");
      try { await saveJsonDoc("testimonials", list); ctx.showToast("Testimonial saved."); renderTestimonials(root); }
      catch (err) { ctx.showToast(err.message, true); }
    });
  }

  // ==================== SKILLS & SITE SETTINGS ====================
  async function renderSettings(root) {
    const [profile, skills] = await Promise.all([loadJsonDoc("profile"), loadJsonDoc("skills")]);
    const esc = ctx.escapeHtml;

    root.innerHTML = `
      <div class="cms-grid">
        <div class="cms-form-card">
          <h3>Site Profile, Portrait &amp; Analytics Settings</h3>
          <form id="profileForm">
            <div class="form-row-2">
              <div class="field"><label for="prName">Name *</label><input id="prName" class="input" required value="${esc(profile.name)}" /></div>
              <div class="field"><label for="prLoc">Location</label><input id="prLoc" class="input" value="${esc(profile.location)}" /></div>
            </div>
            <div class="field"><label for="prTitle">Headline Title</label><input id="prTitle" class="input" value="${esc(profile.title)}" /></div>
            <div class="field"><label for="prSummary">Summary</label><textarea id="prSummary" class="input" rows="2">${esc(profile.summary)}</textarea></div>
            ${renderImageWidget("prPortrait", "Portrait Photo", profile.portraitUrl || "images/ibrahim.jpg")}
            <div class="form-row-2">
              <div class="field"><label for="prEmail">Public Contact Email</label><input id="prEmail" class="input" value="${esc(profile.email)}" /></div>
              <div class="field"><label for="prPhone">Phone</label><input id="prPhone" class="input" value="${esc(profile.phone)}" /></div>
            </div>
            <div class="form-row-2">
              <div class="field"><label for="prBookingUrl">Booking URL</label><input id="prBookingUrl" class="input" value="${esc(profile.bookingUrl)}" /></div>
              <div class="field"><label for="prBookingDur">Booking Duration</label><input id="prBookingDur" class="input" value="${esc(profile.bookingDuration)}" /></div>
            </div>
            <hr style="border:none;border-top:1px solid var(--border);margin:16px 0;" />
            <p class="eyebrow">Optional External Analytics (Disabled by default)</p>
            <div class="form-row-2">
              <div class="field">
                <label for="prAnalyticsProvider">Provider</label>
                <select id="prAnalyticsProvider" class="select">
                  <option value="" ${!profile.analyticsProvider ? "selected" : ""}>None (First-party only)</option>
                  <option value="cloudflare" ${profile.analyticsProvider === "cloudflare" ? "selected" : ""}>Cloudflare Web Analytics</option>
                  <option value="goatcounter" ${profile.analyticsProvider === "goatcounter" ? "selected" : ""}>GoatCounter</option>
                </select>
              </div>
              <div class="field">
                <label for="prAnalyticsSiteId">Site Token / Site ID</label>
                <input id="prAnalyticsSiteId" class="input" value="${esc(profile.analyticsSiteId || "")}" placeholder="Leave empty to stay disabled" />
              </div>
            </div>
            <label class="checkbox-row"><input type="checkbox" id="prAvail" ${profile.available !== false ? "checked" : ""} /> Available for projects / roles</label>
            <button type="submit" class="btn btn-teal" style="margin-top:8px;">Save Site Settings</button>
          </form>
        </div>

        <div class="cms-form-card">
          <h3>Skills Strip &amp; Matrix (${skills.length})</h3>
          <form id="addSkillForm" style="display:flex;gap:8px;margin-bottom:14px;flex-wrap:wrap;">
            <select id="newSkillCat" class="select" style="max-width:130px;">
              <option value="Backend">Backend</option>
              <option value="Database">Database</option>
              <option value="Tools">Tools</option>
            </select>
            <input id="newSkillName" class="input" style="flex:1;min-width:140px;" required placeholder="Add skill (e.g. Redis)" />
            <button type="submit" class="btn btn-primary">+ Add</button>
          </form>
          <div class="cms-list">
            ${skills.map((sk, i) => `
              <div class="cms-item">
                <div style="min-width:0;flex:1;">
                  <strong>${esc(sk.name)}</strong>
                  <span class="pill" style="margin-left:6px;">${esc(sk.category)}</span>
                  ${sk.published === false ? '<span class="pill pill-muted" style="margin-left:4px;">Hidden</span>' : ""}
                </div>
                <div class="cms-item-actions">
                  <button type="button" class="btn btn-sm" data-sk-move="-1" data-idx="${i}" ${i === 0 ? "disabled" : ""}>↑</button>
                  <button type="button" class="btn btn-sm" data-sk-move="1" data-idx="${i}" ${i === skills.length - 1 ? "disabled" : ""}>↓</button>
                  <button type="button" class="btn btn-sm" data-sk-toggle="${i}">${sk.published === false ? "Show" : "Hide"}</button>
                  <button type="button" class="btn btn-danger" data-sk-del="${i}">×</button>
                </div>
              </div>`).join("")}
          </div>
        </div>
      </div>`;

    bindMediaWidgets(root);

    root.querySelector("#profileForm")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const updated = Object.assign({}, profile, {
        name: root.querySelector("#prName").value.trim(),
        location: root.querySelector("#prLoc").value.trim(),
        title: root.querySelector("#prTitle").value.trim(),
        summary: root.querySelector("#prSummary").value.trim(),
        portraitUrl: root.querySelector("#prPortrait").value.trim(),
        email: root.querySelector("#prEmail").value.trim(),
        phone: root.querySelector("#prPhone").value.trim(),
        bookingUrl: root.querySelector("#prBookingUrl").value.trim(),
        bookingDuration: root.querySelector("#prBookingDur").value.trim(),
        analyticsProvider: root.querySelector("#prAnalyticsProvider").value,
        analyticsSiteId: root.querySelector("#prAnalyticsSiteId").value.trim(),
        available: root.querySelector("#prAvail").checked
      });
      try { await saveJsonDoc("profile", updated); ctx.showToast("Site settings saved."); renderSettings(root); }
      catch (err) { ctx.showToast(err.message, true); }
    });

    root.querySelector("#addSkillForm")?.addEventListener("submit", async (e) => {
      e.preventDefault();
      const name = root.querySelector("#newSkillName").value.trim();
      const category = root.querySelector("#newSkillCat").value;
      if (!name) return;
      skills.push({ category, name, published: true, sortOrder: skills.length + 1 });
      normalizeOrder(skills);
      try { await saveJsonDoc("skills", skills); ctx.showToast(`Added skill "${name}".`); renderSettings(root); }
      catch (err) { ctx.showToast(err.message, true); }
    });
    root.querySelectorAll("[data-sk-move]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.idx), d = Number(b.dataset.skMove);
      if (!swapOrder(skills, idx, d)) return;
      try { await saveJsonDoc("skills", skills); renderSettings(root); } catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-sk-toggle]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.skToggle);
      skills[idx].published = skills[idx].published === false;
      try { await saveJsonDoc("skills", skills); renderSettings(root); } catch (e) { ctx.showToast(e.message, true); }
    }));
    root.querySelectorAll("[data-sk-del]").forEach(b => b.addEventListener("click", async () => {
      const idx = Number(b.dataset.skDel);
      skills.splice(idx, 1); normalizeOrder(skills);
      try { await saveJsonDoc("skills", skills); ctx.showToast("Skill removed."); renderSettings(root); }
      catch (e) { ctx.showToast(e.message, true); }
    }));
  }

  // ==================== UPLOADED MEDIA LIBRARY ====================
  async function renderMediaLibrary(root) {
    const files = await ctx.apiFetch("/api/admin/media");
    cmsState.mediaFiles = files;
    const esc = ctx.escapeHtml;

    root.innerHTML = `
      <div class="cms-header-row">
        <div>
          <h2>Uploaded Images (${files.length})</h2>
          <p class="campaign-hint" style="margin:2px 0 0;">Stored under <code>/uploads/</code> on the API server (JPEG/PNG/WebP, max 2 MB).</p>
        </div>
        <label class="btn btn-primary" style="margin:0;">
          + Upload Image
          <input type="file" id="directMediaUpload" accept="image/jpeg,image/png,image/webp" style="display:none;" />
        </label>
      </div>
      <div class="table-wrap">
        <table>
          <thead><tr><th>Preview</th><th>File</th><th>Public URL</th><th>Size</th><th>Uploaded</th><th>Action</th></tr></thead>
          <tbody>
            ${files.map(f => `
              <tr>
                <td><img src="${esc(f.url)}" alt="" class="cms-thumb" /></td>
                <td><code>${esc(f.fileName)}</code></td>
                <td><code>${esc(f.url)}</code></td>
                <td>${Math.round(f.sizeBytes / 1024)} KB</td>
                <td style="white-space:nowrap;">${esc(ctx.formatDate(f.uploadedAtUtc))}</td>
                <td><button type="button" class="btn btn-danger" data-media-del="${esc(f.fileName)}">Delete</button></td>
              </tr>`).join("") || '<tr><td colspan="6" class="empty-state">No images uploaded yet.</td></tr>'}
          </tbody>
        </table>
      </div>`;

    root.querySelector("#directMediaUpload")?.addEventListener("change", async (e) => {
      const file = e.target.files && e.target.files[0];
      if (!file) return;
      const form = new FormData();
      form.append("file", file);
      try {
        await ctx.apiFetch("/api/admin/media/upload", { method: "POST", body: form });
        ctx.showToast("Image uploaded.");
        renderMediaLibrary(root);
      } catch (err) { ctx.showToast(err.message, true); }
    });

    root.querySelectorAll("[data-media-del]").forEach(btn => btn.addEventListener("click", async () => {
      const fileName = btn.dataset.mediaDel;
      if (!window.confirm(`Permanently delete ${fileName}?`)) return;
      try {
        await ctx.apiFetch(`/api/admin/media/${encodeURIComponent(fileName)}`, { method: "DELETE" });
        ctx.showToast(`Deleted ${fileName}.`);
        renderMediaLibrary(root);
      } catch (err) { ctx.showToast(err.message, true); }
    }));
  }

  // ==================== BACKUP (EXPORT / IMPORT) ====================
  function renderBackup() {
    const root = document.getElementById("backupWorkspace");
    if (!root) return;
    const esc = ctx.escapeHtml;
    const prev = cmsState.importPreview;

    root.innerHTML = `
      <div class="two-col-cards">
        <div class="info-card">
          <p class="eyebrow">Export</p>
          <h3>Export CMS Content Backup</h3>
          <p class="content-editor-help">Download a single versioned JSON snapshot of all published and draft CMS documents (Projects, Articles, Courses, Services, DevCare packages, Testimonials, Skills, and Site Settings).</p>
          <p class="content-editor-help"><strong>Privacy guarantee:</strong> Secrets, API keys, leads, newsletter subscribers, and campaign sends are <strong>never</strong> included. Back up <code>wwwroot/uploads/</code> separately when migrating servers.</p>
          <button type="button" class="btn btn-teal" id="exportBackupBtn">Download CMS Backup (.json)</button>
        </div>

        <div class="info-card">
          <p class="eyebrow">Restore / Import</p>
          <h3>Import CMS Backup</h3>
          <p class="content-editor-help">Select a previously exported backup JSON file. We run a strict validation preview (<code>dryRun</code>) before touching the database.</p>
          <div class="field">
            <label for="importFileInput">Backup JSON File</label>
            <input type="file" id="importFileInput" accept="application/json,.json" class="input" />
          </div>
          <div class="field">
            <label for="importModeSelect">Import Mode</label>
            <select id="importModeSelect" class="select">
              <option value="merge">Merge (update matching documents, keep extra documents)</option>
              <option value="replace">Replace (restore exact backup document set)</option>
            </select>
          </div>
          <div id="importPreviewBox">
            ${prev ? `
              <div class="preview-counts-grid">
                <div class="preview-count-box"><strong>${prev.counts.projects}</strong><span>Projects</span></div>
                <div class="preview-count-box"><strong>${prev.counts.articles}</strong><span>Articles</span></div>
                <div class="preview-count-box"><strong>${prev.counts.courses}</strong><span>Courses</span></div>
                <div class="preview-count-box"><strong>${prev.counts.services}</strong><span>Services</span></div>
                <div class="preview-count-box"><strong>${prev.counts.devcarePackages}</strong><span>DevCare</span></div>
                <div class="preview-count-box"><strong>${prev.counts.testimonials}</strong><span>Testimonials</span></div>
                <div class="preview-count-box"><strong>${prev.counts.skills}</strong><span>Skills</span></div>
                <div class="preview-count-box"><strong>${prev.counts.totalDocuments}</strong><span>Total Docs</span></div>
              </div>
              <p class="campaign-hint">Schema v${esc(prev.schemaVersion)} validated cleanly (${esc(prev.mode)} mode). Ready to apply.</p>
              <button type="button" class="btn btn-primary" id="applyImportBtn" style="margin-top:10px;">Confirm &amp; Apply Import</button>
            ` : '<p class="campaign-hint">Choose a backup JSON file above to preview counts.</p>'}
          </div>
        </div>
      </div>`;

    root.querySelector("#exportBackupBtn")?.addEventListener("click", async () => {
      try {
        const data = await ctx.apiFetch("/api/admin/content/export");
        const blob = new Blob([JSON.stringify(data, null, 2)], { type: "application/json;charset=utf-8" });
        const url = URL.createObjectURL(blob);
        const a = document.createElement("a");
        a.href = url;
        a.download = `portfolio-cms-backup-${new Date().toISOString().slice(0, 10)}.json`;
        document.body.appendChild(a);
        a.click();
        a.remove();
        URL.revokeObjectURL(url);
        ctx.showToast("CMS backup downloaded.");
      } catch (err) { ctx.showToast(err.message, true); }
    });

    async function runDryRun() {
      if (!cmsState.importParsed) return;
      const mode = root.querySelector("#importModeSelect").value;
      try {
        cmsState.importPreview = await ctx.apiFetch("/api/admin/content/import", {
          method: "POST",
          body: JSON.stringify({ mode, dryRun: true, backup: cmsState.importParsed })
        });
        renderBackup();
        root.querySelector("#importModeSelect").value = mode;
      } catch (err) {
        cmsState.importPreview = null;
        ctx.showToast(err.message || "Backup validation failed.", true);
        renderBackup();
      }
    }

    root.querySelector("#importFileInput")?.addEventListener("change", async (e) => {
      const file = e.target.files && e.target.files[0];
      if (!file) return;
      try {
        const text = await file.text();
        cmsState.importParsed = JSON.parse(text);
        await runDryRun();
      } catch (err) {
        cmsState.importParsed = null;
        cmsState.importPreview = null;
        ctx.showToast("Invalid JSON file.", true);
        renderBackup();
      }
    });

    root.querySelector("#importModeSelect")?.addEventListener("change", () => {
      if (cmsState.importParsed) runDryRun();
    });

    root.querySelector("#applyImportBtn")?.addEventListener("click", async () => {
      if (!cmsState.importParsed || !cmsState.importPreview) return;
      const mode = root.querySelector("#importModeSelect").value;
      if (!window.confirm(`Apply CMS import in "${mode.toUpperCase()}" mode (${cmsState.importPreview.counts.totalDocuments} documents)?`)) return;
      try {
        const res = await ctx.apiFetch("/api/admin/content/import", {
          method: "POST",
          body: JSON.stringify({ mode, dryRun: false, backup: cmsState.importParsed })
        });
        cmsState.importParsed = null;
        cmsState.importPreview = null;
        ctx.showToast(`Import complete (${res.counts.totalDocuments} documents restored).`);
        renderBackup();
      } catch (err) { ctx.showToast(err.message || "Import failed.", true); }
    });
  }

  // ==================== FIRST-PARTY ANALYTICS ====================
  async function renderAnalytics() {
    const root = document.getElementById("analyticsWorkspace");
    if (!root) return;
    root.innerHTML = '<div class="empty-state">Loading analytics…</div>';
    try {
      const data = await ctx.apiFetch("/api/admin/analytics/summary");
      const esc = ctx.escapeHtml;
      const maxRouteViews = Math.max(1, ...(data.topPages || []).map(p => p.views));

      root.innerHTML = `
        <div class="cms-header-row">
          <div>
            <h2>Privacy-First Visit Analytics</h2>
            <p class="campaign-hint" style="margin:2px 0 0;">First-party daily counts per route only — zero cookies, zero IP addresses, zero PII, respects <code>DNT: 1</code>.</p>
          </div>
          <button type="button" class="btn btn-teal" id="refreshAnalyticsBtn">Refresh Analytics</button>
        </div>

        <div class="kpi-grid kpi-grid-3">
          <div class="kpi-card">
            <div class="kpi-label">Today (UTC)</div>
            <div class="kpi-value">${data.todayViews}</div>
            <div class="kpi-sub">Page views</div>
          </div>
          <div class="kpi-card">
            <div class="kpi-label">Last 7 Days</div>
            <div class="kpi-value">${data.last7DaysViews}</div>
            <div class="kpi-sub">Page views</div>
          </div>
          <div class="kpi-card">
            <div class="kpi-label">Last 30 Days</div>
            <div class="kpi-value">${data.last30DaysViews}</div>
            <div class="kpi-sub">Page views</div>
          </div>
        </div>

        <h3 style="margin:20px 0 10px;color:var(--teal-dark);">Top Pages (Last 30 Days)</h3>
        <div class="table-wrap" style="border:1px solid var(--border);border-radius:8px;">
          <table>
            <thead><tr><th>Route</th><th>Views</th><th style="width:40%;">Share</th></tr></thead>
            <tbody>
              ${(data.topPages || []).map(p => `
                <tr>
                  <td><code>${esc(p.route)}</code></td>
                  <td><strong>${p.views}</strong></td>
                  <td>
                    <div class="trend-bar-track">
                      <div class="trend-bar-fill" style="width:${Math.max(4, Math.round((p.views / maxRouteViews) * 100))}%"></div>
                    </div>
                  </td>
                </tr>`).join("") || '<tr><td colspan="3" class="empty-state">No page views recorded in the last 30 days.</td></tr>'}
            </tbody>
          </table>
        </div>`;

      root.querySelector("#refreshAnalyticsBtn")?.addEventListener("click", renderAnalytics);
    } catch (err) {
      root.innerHTML = `<div class="alert alert-error show">${ctx.escapeHtml(err.message || "Could not load analytics.")}</div>`;
    }
  }

  async function loadCmsSection() {
    const root = document.getElementById("cmsWorkspace");
    if (!root) return;
    root.innerHTML = '<div class="empty-state">Loading…</div>';
    try {
      if (cmsState.section === "projects") await renderProjects(root);
      else if (cmsState.section === "articles") await renderArticles(root);
      else if (cmsState.section === "courses") await renderCourses(root);
      else if (cmsState.section === "services") await renderServices(root);
      else if (cmsState.section === "devcare") await renderDevCare(root);
      else if (cmsState.section === "testimonials") await renderTestimonials(root);
      else if (cmsState.section === "settings") await renderSettings(root);
      else if (cmsState.section === "media") await renderMediaLibrary(root);
    } catch (err) {
      root.innerHTML = `<div class="alert alert-error show">${ctx.escapeHtml(err.message || "Could not load CMS section.")}</div>`;
    }
  }

  function bindSubnav() {
    const nav = document.getElementById("cmsSubnav");
    if (!nav || nav.dataset.bound) return;
    nav.dataset.bound = "1";
    nav.querySelectorAll(".cms-sub-btn").forEach(btn => {
      btn.addEventListener("click", () => {
        cmsState.section = btn.dataset.cms;
        cmsState.selectedIndex = -1;
        cmsState._loadedArticleSlug = null;
        nav.querySelectorAll(".cms-sub-btn").forEach(b => b.classList.toggle("active", b === btn));
        loadCmsSection();
      });
    });
  }

  window.AdminCms = {
    init(context) { ctx = context; bindSubnav(); },
    loadCms() { bindSubnav(); return loadCmsSection(); },
    loadBackup() { renderBackup(); },
    loadAnalytics() { return renderAnalytics(); }
  };
})();
