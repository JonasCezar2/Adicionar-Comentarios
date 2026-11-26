(() => {
  const projectDialog = document.getElementById('project-dialog');
  const contactDialog = document.getElementById('contact-dialog');
  const modelDialog = document.getElementById('model-dialog');
  const form = document.getElementById('contact-form');

  document.querySelectorAll('[data-dialog-close]').forEach(button =>
    button.addEventListener('click', () => button.closest('dialog')?.close()));

  function openContact(id, name) {
    if (!contactDialog || !form) return;
    form.action = `/contato/${id}`;
    document.getElementById('contact-title').textContent = `Fale com ${name}`;
    if (!contactDialog.open) contactDialog.showModal();
  }

  document.addEventListener('click', event => {
    const trigger = event.target.closest('[data-contact-open]');
    if (trigger) openContact(trigger.dataset.contactOpen, trigger.dataset.creatorName);
  });

  if (modelDialog) {
    const preview = document.getElementById('model-preview');
    const status = document.getElementById('model-status');
    const title = document.getElementById('model-dialog-title');
    let request = 0;

    modelDialog.addEventListener('close', () => {
      if (!modelDialog.open) preview.replaceChildren();
    });
    document.addEventListener('click', async event => {
      const trigger = event.target.closest('[data-model-open]');
      if (!trigger || modelDialog.open) return;

      const sequence = ++request;
      const name = trigger.dataset.modelTitle;
      const failed = () => {
        if (sequence !== request || !modelDialog.open) return;
        preview.replaceChildren();
        status.hidden = false;
        status.textContent = 'Não foi possível exibir o modelo 3D. Você ainda pode consultar as fotos do projeto.';
      };
      title.textContent = name;
      preview.replaceChildren();
      status.hidden = false;
      status.textContent = 'Carregando modelo 3D…';
      modelDialog.showModal();

      try {
        await import('/vendor/model-viewer/model-viewer.min.js');
        if (sequence !== request || !modelDialog.open) return;
        const viewer = document.createElement('model-viewer');
        viewer.setAttribute('alt', `Modelo 3D de ${name}`);
        viewer.setAttribute('camera-controls', '');
        viewer.setAttribute('touch-action', 'none');
        viewer.setAttribute('interaction-prompt', 'none');
        viewer.setAttribute('environment-image', 'neutral');
        viewer.setAttribute('shadow-intensity', '0.7');
        viewer.addEventListener('load', () => {
          if (sequence === request) status.hidden = true;
        }, { once: true });
        viewer.addEventListener('error', failed, { once: true });
        viewer.setAttribute('src', `/projeto/${trigger.dataset.modelOpen}/modelo-3d`);
        preview.append(viewer);
      } catch {
        failed();
      }
    });
  }

  if (!projectDialog) return;
  const content = document.getElementById('project-modal-content');

  function element(tag, className, text) {
    const node = document.createElement(tag);
    if (className) node.className = className;
    if (text) node.textContent = text;
    return node;
  }

  async function openProject(link) {
    const response = await fetch(`/api/projetos/${link.dataset.projectOpen}`, { headers: { Accept: 'application/json' } });
    if (!response.ok) throw new Error('Projeto indisponível');
    const project = await response.json();
    content.replaceChildren();
    const media = element('div', 'modal-media');
    const main = element('div', 'modal-main-image');
    const img = document.createElement('img');
    img.alt = project.title;
    if (project.images.length) img.src = project.images[0];
    else {
      img.hidden = true;
      main.classList.add('modal-image-empty');
      main.textContent = '✳';
    }
    main.append(img);
    media.append(main);
    if (project.images.length > 1) {
      const thumbnails = element('div', 'modal-thumbnails');
      project.images.forEach((url, index) => {
        const button = element('button', index === 0 ? 'selected' : '');
        button.type = 'button';
        button.setAttribute('aria-label', `Ver imagem ${index + 1}`);
        const thumb = document.createElement('img');
        thumb.src = url;
        thumb.alt = '';
        thumb.loading = 'lazy';
        button.append(thumb);
        button.addEventListener('click', () => {
          img.src = url;
          img.alt = `${project.title}, imagem ${index + 1}`;
          thumbnails.querySelectorAll('button').forEach(item => item.classList.remove('selected'));
          button.classList.add('selected');
        });
        thumbnails.append(button);
      });
      media.append(thumbnails);
    }
    if (project.hasModel) {
      const modelButton = element('button', 'button ghost-dark model-trigger', 'Ver em 3D');
      modelButton.type = 'button';
      modelButton.dataset.modelOpen = project.id;
      modelButton.dataset.modelTitle = project.title;
      media.append(modelButton);
    }
    const info = element('div', 'modal-project-info');
    const kicker = element('div', 'section-kicker', `${project.category} · ${project.process}`);
    const heading = element('h2', '', project.title);
    heading.id = 'project-modal-title';
    const description = element('p', '', project.description);
    const author = element('a', 'modal-author', `${project.creator.name} · @${project.creator.handle} ↗`);
    author.href = `/criador/${encodeURIComponent(project.creator.handle)}`;
    const tags = element('div', 'detail-tags');
    [project.style, project.material].filter(Boolean).forEach(value => tags.append(element('span', '', value)));
    const contact = element('button', 'button', 'Enviar mensagem ↗');
    contact.type = 'button';
    contact.dataset.contactOpen = project.id;
    contact.dataset.creatorName = project.creator.name;
    const note = element('p', 'offsite-note', 'Use as mensagens para tirar dúvidas ou combinar uma encomenda.');
    if (project.creator.isDemo)
      note.textContent = 'Projeto de demonstração. As mensagens ficam na caixa de entrada da conta de teste.';
    info.append(kicker, heading, description, author, tags);
    if (project.priceCents > 0) {
      const amount = new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(project.priceCents / 100);
      const buy = element('a', 'button', `Ver compra · ${amount}`);
      buy.href = `/projeto/${project.id}`;
      info.append(buy);
    }
    info.append(contact, note);
    content.append(media, info);
    projectDialog.showModal();
  }

  document.querySelectorAll('[data-project-open]').forEach(link => {
    link.addEventListener('click', async event => {
      if (event.ctrlKey || event.metaKey || event.shiftKey || event.altKey || event.button !== 0) return;
      event.preventDefault();
      try { await openProject(link); }
      catch { window.location.href = link.href; }
    });
  });
})();
