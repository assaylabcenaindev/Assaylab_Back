(function (root) {
  'use strict';

  const jiraSite = 'https://udla-team-q2p0la5a.atlassian.net';
  const aliases = {
    key: ['clave', 'issuekey', 'key', 'clavedelaincidencia'],
    summary: ['actividad', 'resumen', 'summary', 'titulo', 'asunto'],
    status: ['estado', 'status'],
    type: ['tipo', 'issuetype', 'tipodeincidencia', 'worktype', 'tipodetrabajo'],
    sprint: ['sprint', 'sprints'],
    reporter: ['informador', 'reporter', 'reportado por'],
    assignee: ['responsable', 'assignee', 'asignado a'],
    created: ['creada', 'created', 'fechadecreacion'],
    updated: ['modificada', 'updated', 'fecha de modificacion'],
    startDate: ['inicio', 'startdate', 'fechadeinicio'],
    dueDate: ['vencimiento', 'duedate', 'fechadevencimiento'],
    resolutionDate: ['resuelta', 'resolutiondate'],
    resolution: ['resolucion', 'resolution'],
    priority: ['prioridad', 'priority'],
    parent: ['padre', 'parent']
  };
  const academicPlan = {
    'Sprint 1': ['2026-09-21', '2026-10-30'],
    'Sprint 2': ['2026-09-21', '2026-11-20'],
    'Sprint 3': ['2026-10-12', '2026-11-21'],
    'Sprint 4': ['2026-11-02', '2027-01-08'],
    'Sprint 5': ['2026-11-23', '2027-01-08']
  };

  function normalize(value) {
    return String(value ?? '').normalize('NFD').replace(/[\u0300-\u036f]/g, '')
      .toLowerCase().replace(/[^a-z0-9]/g, '');
  }
  function category(status, statusCategory) {
    const group = normalize(statusCategory);
    if (group === 'done') return 'Finalizadas';
    if (group === 'inprogress') return 'En curso';
    if (group === 'todo') return 'Pendientes';
    const value = normalize(status);
    if (['finalizada', 'finalizado', 'done', 'completed', 'complete', 'resuelta', 'resuelto', 'closed', 'cerrada', 'cerrado'].includes(value)) return 'Finalizadas';
    if (['encurso', 'inprogress', 'inprocess', 'doing', 'desarrollo', 'enprogreso'].includes(value)) return 'En curso';
    if (['todo', 'tareasporhacer', 'porhacer', 'pendiente', 'open', 'abierta', 'abierto', 'backlog'].includes(value)) return 'Pendientes';
    return 'Sin clasificar';
  }
  function sprintOf(value) {
    const matches = [...String(value ?? '').matchAll(/sprint\s*([1-5])\b/gi)].map(match => match[1]);
    const distinct = [...new Set(matches)];
    return distinct.length === 1 ? `Sprint ${distinct[0]}` : distinct.length > 1 ? 'Varios sprints' : 'Sin sprint';
  }
  function delimiterOf(text) {
    const first = String(text).replace(/^\uFEFF/, '').split(/\r?\n/, 1)[0];
    let commas = 0, semicolons = 0, quoted = false;
    for (let i = 0; i < first.length; i += 1) {
      if (first[i] === '"') {
        if (quoted && first[i + 1] === '"') i += 1;
        else quoted = !quoted;
      } else if (!quoted && first[i] === ',') commas += 1;
      else if (!quoted && first[i] === ';') semicolons += 1;
    }
    return semicolons > commas ? ';' : ',';
  }
  function parseCsv(input) {
    const text = String(input ?? '').replace(/^\uFEFF/, '');
    const delimiter = delimiterOf(text);
    const rows = [];
    let row = [], field = '', quoted = false;
    for (let i = 0; i < text.length; i += 1) {
      const char = text[i];
      if (quoted) {
        if (char === '"' && text[i + 1] === '"') { field += '"'; i += 1; }
        else if (char === '"') quoted = false;
        else field += char;
      } else if (char === '"') quoted = true;
      else if (char === delimiter) { row.push(field); field = ''; }
      else if (char === '\n' || char === '\r') {
        if (char === '\r' && text[i + 1] === '\n') i += 1;
        row.push(field);
        if (row.some(value => value.trim())) rows.push(row);
        row = []; field = '';
      } else field += char;
    }
    if (quoted) throw new Error('El CSV tiene una celda entre comillas sin cerrar.');
    row.push(field);
    if (row.some(value => value.trim())) rows.push(row);
    return rows;
  }
  function columnIndexes(headers, names) {
    return headers.map((header, index) => names.includes(normalize(header)) ? index : -1).filter(index => index >= 0);
  }
  function cell(row, indexes) {
    return indexes.map(index => String(row[index] ?? '').trim()).find(Boolean) || '';
  }
  function descriptionText(value) {
    if (!value) return '';
    if (typeof value === 'string') return value;
    const parts = [];
    function walk(node) {
      if (!node || typeof node !== 'object') return;
      if (typeof node.text === 'string') parts.push(node.text);
      if (Array.isArray(node.content)) {
        for (const child of node.content) walk(child);
        if (['paragraph', 'heading', 'listItem', 'bulletList', 'orderedList', 'tableRow'].includes(node.type)) parts.push('\n');
      }
    }
    walk(value);
    return parts.join('').replace(/\n{3,}/g, '\n\n').trim();
  }
  function cleanIssue(raw) {
    const key = String(raw.key ?? raw.Clave ?? '').toUpperCase();
    if (!/^GS-\d+$/.test(key)) return null;
    const sprints = Array.isArray(raw.sprints) ? raw.sprints.filter(Boolean) : [];
    const sprint = sprints.length ? sprintOf(sprints.map(item => item.name || '').join(' | ')) : sprintOf(raw.sprint || raw.Sprint);
    return {
      key, summary: String(raw.summary ?? raw.Resumen ?? ''),
      description: descriptionText(raw.description),
      status: String(raw.status ?? raw.Estado ?? ''),
      statusCategory: String(raw.statusCategory ?? ''),
      type: String(raw.type ?? raw.Tipo ?? 'Sin tipo'),
      sprint, sprints, reporter: String(raw.reporter ?? raw.Informador ?? ''),
      assignee: String(raw.assignee ?? raw.Responsable ?? ''),
      created: String(raw.created ?? raw.Creada ?? ''),
      updated: String(raw.updated ?? raw.Modificada ?? ''),
      startDate: String(raw.startDate ?? raw.Inicio ?? ''),
      dueDate: String(raw.dueDate ?? raw.Vencimiento ?? ''),
      resolutionDate: String(raw.resolutionDate ?? raw.Resuelta ?? ''),
      resolution: String(raw.resolution ?? raw.Resolucion ?? ''),
      priority: String(raw.priority ?? raw.Prioridad ?? ''),
      parent: String(raw.parent ?? raw.Padre ?? ''),
      labels: Array.isArray(raw.labels) ? raw.labels : [],
      components: Array.isArray(raw.components) ? raw.components : [],
      fixVersions: Array.isArray(raw.fixVersions) ? raw.fixVersions : [],
      originalEstimateSeconds: raw.originalEstimateSeconds ?? null,
      timeSpentSeconds: raw.timeSpentSeconds ?? null,
      category: category(raw.status ?? raw.Estado, raw.statusCategory)
    };
  }
  function validateIssues(issues) {
    const map = new Map();
    for (const raw of issues) {
      const issue = cleanIssue(raw);
      if (issue && !map.has(issue.key)) map.set(issue.key, issue);
    }
    if (map.size < 71) throw new Error(`La exportación contiene ${map.size} claves GS; el inventario histórico ya tenía 71. Exporta todo GS sin filtros.`);
    return [...map.values()].sort((a, b) => Number(a.key.slice(3)) - Number(b.key.slice(3)));
  }
  function readIssues(csv) {
    const rows = parseCsv(csv);
    if (rows.length < 2) throw new Error('El CSV no contiene incidencias.');
    const cols = Object.fromEntries(Object.entries(aliases).map(([name, names]) => [name, columnIndexes(rows[0], names)]));
    if (!cols.key.length || !cols.status.length) throw new Error('El CSV necesita columnas Clave y Estado.');
    const issues = rows.slice(1).map(row => {
      const raw = {};
      for (const [name, indexes] of Object.entries(cols)) raw[name] = cell(row, indexes);
      return raw;
    });
    return validateIssues(issues);
  }
  function readSnapshot(input) {
    const data = typeof input === 'string' ? JSON.parse(input) : input;
    if (!data || data.project !== 'GS' || !Array.isArray(data.issues)) throw new Error('El JSON no es una exportación completa de Jira GS.');
    const issues = validateIssues(data.issues);
    if (data.issueCount !== issues.length) throw new Error('El total declarado no coincide con las claves únicas de la exportación.');
    return { exportedAt: data.exportedAt || '', latestIssueUpdate: data.latestIssueUpdate || '',
      source: data.source || 'Jira', issues, site: jiraSite };
  }
  function summarize(issues) {
    const counts = { Finalizadas: 0, 'En curso': 0, Pendientes: 0, 'Sin clasificar': 0 };
    const sprints = {}, types = {}, assignees = {};
    for (const issue of issues) {
      counts[issue.category] += 1;
      sprints[issue.sprint] ||= { total: 0, Finalizadas: 0, 'En curso': 0, Pendientes: 0, 'Sin clasificar': 0 };
      sprints[issue.sprint].total += 1;
      sprints[issue.sprint][issue.category] += 1;
      types[issue.type] = (types[issue.type] || 0) + 1;
      const owner = issue.assignee || 'Sin asignar';
      assignees[owner] = (assignees[owner] || 0) + 1;
    }
    return { total: issues.length, counts, sprints, types, assignees,
      completedPercent: issues.length ? Math.round(counts.Finalizadas * 1000 / issues.length) / 10 : 0 };
  }
  root.AssayLabJiraReport = { parseCsv, readIssues, readSnapshot, summarize, category, sprintOf, descriptionText };
  if (typeof module !== 'undefined' && module.exports) module.exports = root.AssayLabJiraReport;
  if (typeof document === 'undefined') return;

  const $ = id => document.getElementById(id);
  const ids = ['search', 'status-filter', 'sprint-filter', 'type-filter', 'priority-filter', 'assignee-filter', 'reporter-filter',
    'created-from', 'created-to', 'updated-from', 'updated-to'];
  let snapshot = null, page = 0, filtered = [];
  function setText(id, value) { $(id).textContent = String(value); }
  function formatDate(value) {
    if (!value) return 'No registrado en Jira';
    const raw = String(value);
    if (/^\d{4}-\d{2}-\d{2}$/.test(raw)) return `${raw.slice(8, 10)}/${raw.slice(5, 7)}/${raw.slice(0, 4)}`;
    const date = new Date(raw);
    return Number.isNaN(date.getTime()) ? raw : date.toLocaleString('es-EC',
      { dateStyle:'medium', timeStyle:'short', timeZone:'America/Guayaquil' });
  }
  function day(value) {
    const raw = String(value || '');
    if (/^\d{4}-\d{2}-\d{2}$/.test(raw)) return raw;
    const date = new Date(raw);
    if (Number.isNaN(date.getTime())) return '';
    const parts = Object.fromEntries(new Intl.DateTimeFormat('en-US',
      { timeZone:'America/Guayaquil', year:'numeric', month:'2-digit', day:'2-digit' })
      .formatToParts(date).map(part => [part.type, part.value]));
    return `${parts.year}-${parts.month}-${parts.day}`;
  }
  function optionList(id, values) {
    const select = $(id), current = select.value;
    while (select.options.length > 1) select.remove(1);
    for (const value of [...new Set(values.filter(Boolean))].sort((a, b) => a.localeCompare(b, 'es', { numeric:true }))) {
      const option = document.createElement('option');
      option.value = value; option.textContent = value;
      select.add(option);
    }
    select.value = [...select.options].some(option => option.value === current) ? current : '';
  }
  function populateFilters() {
    const issues = snapshot.issues;
    optionList('sprint-filter', issues.map(issue => issue.sprint));
    optionList('type-filter', issues.map(issue => issue.type));
    optionList('priority-filter', issues.map(issue => issue.priority));
    optionList('assignee-filter', issues.map(issue => issue.assignee || 'Sin asignar'));
    optionList('reporter-filter', issues.map(issue => issue.reporter || 'Sin registrar'));
  }
  function renderList(id, entries, formatter) {
    const list = $(id); list.replaceChildren();
    for (const [name, count] of entries) {
      const li = document.createElement('li'), strong = document.createElement('strong'), em = document.createElement('em');
      strong.textContent = name; em.textContent = formatter ? formatter(name, count) : `${count} incidencia(s)`;
      li.append(strong, em); list.append(li);
    }
  }
  function renderGantt() {
    const groups = summarize(snapshot.issues).sprints;
    const names = Object.keys(groups).filter(name => /^Sprint [1-5]$/.test(name)).sort((a, b) => a.localeCompare(b, 'es', { numeric:true }));
    const rows = names.map(name => {
      const candidates = snapshot.issues.flatMap(issue => issue.sprints)
        .filter(sprint => sprintOf(sprint.name) === name && sprint.startDate && sprint.endDate);
      const actual = candidates[0];
      const dates = actual ? [day(actual.startDate), day(actual.endDate)] : academicPlan[name];
      return { name, start: dates?.[0], end: dates?.[1], academic: !actual, group: groups[name] };
    }).filter(row => row.start && row.end && Date.parse(row.end) >= Date.parse(row.start));
    const gantt = $('gantt'); gantt.replaceChildren();
    if (!rows.length) { gantt.textContent = 'No hay fechas de sprint disponibles para construir el cronograma.'; return; }
    const start = Math.min(...rows.map(row => Date.parse(row.start)));
    const end = Math.max(...rows.map(row => Date.parse(row.end))) + 86400000;
    const span = end - start;
    const head = document.createElement('div'); head.className = 'gantt-head';
    const left = document.createElement('div'); left.textContent = 'Sprint';
    const months = document.createElement('div'); months.className = 'gantt-months';
    const cursor = new Date(start); cursor.setUTCDate(1);
    while (cursor.getTime() < end) {
      const label = document.createElement('span');
      label.textContent = cursor.toLocaleString('es-EC', { month:'short', year:'2-digit', timeZone:'UTC' });
      months.append(label); cursor.setUTCMonth(cursor.getUTCMonth() + 1);
    }
    head.append(left, months); gantt.append(head);
    const today = Date.now();
    for (const row of rows) {
      const item = document.createElement('div'); item.className = 'gantt-row';
      const label = document.createElement('div'); label.className = 'gantt-label';
      const title = document.createElement('strong'); title.textContent = row.name;
      const sub = document.createElement('small'); sub.textContent = `${row.group.Finalizadas}/${row.group.total} finalizadas · ${row.academic ? 'plan académico' : 'fechas Jira'}`;
      label.append(title, sub);
      const track = document.createElement('div'); track.className = 'gantt-track';
      const bar = document.createElement('div'); bar.className = `gantt-bar${row.academic ? ' academic' : ''}`;
      bar.style.left = `${(Date.parse(row.start) - start) / span * 100}%`;
      bar.style.width = `${(Date.parse(row.end) + 86400000 - Date.parse(row.start)) / span * 100}%`;
      bar.title = `${row.name}: ${formatDate(row.start)} – ${formatDate(row.end)}; ${row.group.Finalizadas} de ${row.group.total} finalizadas. Fuente: ${row.academic ? 'plan académico' : 'Jira'}.`;
      const fill = document.createElement('span'); fill.style.width = `${row.group.Finalizadas / row.group.total * 100}%`; bar.append(fill);
      track.append(bar);
      if (today >= start && today <= end) {
        const mark = document.createElement('div'); mark.className = 'gantt-today'; mark.style.left = `${(today - start) / span * 100}%`; mark.title = 'Hoy'; track.append(mark);
      }
      item.append(label, track); gantt.append(item);
    }
    const actualCount = rows.filter(row => !row.academic).length;
    setText('gantt-source', `${actualCount} sprint(s) con fechas de Jira; ${rows.length - actualCount} con fechas del plan académico. La franja llena representa incidencias finalizadas, no tiempo transcurrido.`);
  }
  function getFiltered() {
    const query = normalize($('search').value);
    return snapshot.issues.filter(issue => {
      if (query && !normalize(`${issue.key} ${issue.summary} ${issue.description} ${issue.reporter} ${issue.assignee} ${issue.parent} ${issue.labels.join(' ')}`).includes(query)) return false;
      for (const [id, value] of [['status-filter', issue.category], ['sprint-filter', issue.sprint], ['type-filter', issue.type],
        ['priority-filter', issue.priority], ['assignee-filter', issue.assignee || 'Sin asignar'],
        ['reporter-filter', issue.reporter || 'Sin registrar']]) {
        if ($(id).value && $(id).value !== value) return false;
      }
      for (const [id, value, after] of [['created-from', issue.created, true], ['created-to', issue.created, false],
        ['updated-from', issue.updated, true], ['updated-to', issue.updated, false]]) {
        if ($(id).value && (!value || (after ? day(value) < $(id).value : day(value) > $(id).value))) return false;
      }
      return true;
    });
  }
  function renderIssueGantt(issues) {
    const scheduled = issues.filter(issue => issue.startDate && issue.dueDate &&
      Number.isFinite(Date.parse(day(issue.startDate))) && Number.isFinite(Date.parse(day(issue.dueDate))) &&
      Date.parse(day(issue.dueDate)) >= Date.parse(day(issue.startDate)));
    const chart = $('issue-gantt'); chart.replaceChildren();
    setText('issue-gantt-note', `${scheduled.length} de ${issues.length} actividades filtradas tienen inicio y vencimiento válidos en Jira; ${issues.length - scheduled.length} no tienen ambos datos.`);
    if (!scheduled.length) { chart.textContent = 'Ninguna actividad filtrada tiene fechas suficientes para el cronograma.'; return; }
    const start = Math.min(...scheduled.map(issue => Date.parse(day(issue.startDate))));
    const end = Math.max(...scheduled.map(issue => Date.parse(day(issue.dueDate)))) + 86400000;
    const span = end - start;
    const head = document.createElement('div'); head.className = 'gantt-head';
    const heading = document.createElement('div'); heading.textContent = 'Actividad';
    const months = document.createElement('div'); months.className = 'gantt-months';
    const cursor = new Date(start); cursor.setUTCDate(1);
    while (cursor.getTime() < end) {
      const label = document.createElement('span');
      label.textContent = cursor.toLocaleString('es-EC', { month:'short', year:'2-digit', timeZone:'UTC' });
      months.append(label); cursor.setUTCMonth(cursor.getUTCMonth() + 1);
    }
    head.append(heading, months); chart.append(head);
    for (const issue of scheduled.sort((a, b) => Date.parse(day(a.startDate)) - Date.parse(day(b.startDate)))) {
      const row = document.createElement('div'); row.className = 'gantt-row'; row.tabIndex = 0;
      const label = document.createElement('div'); label.className = 'gantt-label';
      const title = document.createElement('strong'); title.textContent = issue.key;
      const sub = document.createElement('small'); sub.textContent = issue.summary.length > 29 ? `${issue.summary.slice(0, 28)}…` : issue.summary;
      label.append(title, sub);
      const track = document.createElement('div'); track.className = 'gantt-track';
      const bar = document.createElement('div');
      bar.className = `gantt-bar issue-${issue.category === 'Finalizadas' ? 'done' : issue.category === 'En curso' ? 'doing' : 'todo'}`;
      bar.style.left = `${(Date.parse(day(issue.startDate)) - start) / span * 100}%`;
      bar.style.width = `${(Date.parse(day(issue.dueDate)) + 86400000 - Date.parse(day(issue.startDate))) / span * 100}%`;
      bar.title = `${issue.key}: ${formatDate(issue.startDate)} – ${formatDate(issue.dueDate)} · ${issue.status}`;
      track.append(bar); row.append(label, track); chart.append(row);
      row.addEventListener('click', () => detail(issue));
      row.addEventListener('keydown', event => { if (event.key === 'Enter') detail(issue); });
    }
  }
  function detail(issue) {
    setText('detail-title', `${issue.key} · ${issue.summary}`);
    const fields = [
      ['Estado', issue.status], ['Categoría', issue.category], ['Tipo', issue.type], ['Sprint', issue.sprint],
      ['Informador', issue.reporter], ['Responsable', issue.assignee || 'Sin asignar'], ['Prioridad', issue.priority],
      ['Creada', formatDate(issue.created)], ['Última modificación', formatDate(issue.updated)],
      ['Inicio', formatDate(issue.startDate)], ['Vencimiento', formatDate(issue.dueDate)],
      ['Resolución', issue.resolution], ['Resuelta', formatDate(issue.resolutionDate)], ['Incidencia padre', issue.parent],
      ['Etiquetas', issue.labels.join(', ')], ['Componentes', issue.components.join(', ')],
      ['Versiones', issue.fixVersions.join(', ')],
      ['Estimación original', issue.originalEstimateSeconds == null ? '' : `${Math.round(issue.originalEstimateSeconds / 3600 * 10) / 10} h`],
      ['Tiempo registrado', issue.timeSpentSeconds == null ? '' : `${Math.round(issue.timeSpentSeconds / 3600 * 10) / 10} h`]
    ];
    $('detail-grid').replaceChildren();
    for (const [name, value] of fields) {
      const box = document.createElement('div'), label = document.createElement('span'), text = document.createElement('strong');
      label.textContent = name; text.textContent = value || 'No registrado en Jira'; box.append(label, text); $('detail-grid').append(box);
    }
    setText('detail-description', issue.description || 'No hay descripción registrada en la exportación.');
    $('jira-link').href = `${snapshot.site || jiraSite}/browse/${encodeURIComponent(issue.key)}`;
    $('issue-dialog').showModal();
  }
  function renderTable() {
    filtered = getFiltered();
    renderIssueGantt(filtered);
    const maxPage = Math.max(0, Math.ceil(filtered.length / 20) - 1);
    page = Math.min(page, maxPage);
    setText('match-count', `${filtered.length} de ${snapshot.issues.length} actividades`);
    const tbody = $('issues'); tbody.replaceChildren();
    for (const issue of filtered.slice(page * 20, page * 20 + 20)) {
      const row = document.createElement('tr'); row.tabIndex = 0;
      for (const value of [issue.key, issue.summary, issue.type, issue.status, issue.sprint,
        issue.assignee || 'Sin asignar', issue.reporter || 'Sin registrar', formatDate(issue.created), formatDate(issue.updated), issue.priority || '—']) {
        const td = document.createElement('td');
        if (value === issue.status) {
          const chip = document.createElement('span');
          chip.className = `chip ${issue.category === 'En curso' ? 'doing' : issue.category === 'Pendientes' ? 'todo' : ''}`;
          chip.textContent = value || 'Sin estado'; td.append(chip);
        } else td.textContent = value;
        row.append(td);
      }
      row.addEventListener('click', () => detail(issue));
      row.addEventListener('keydown', event => { if (event.key === 'Enter') detail(issue); });
      tbody.append(row);
    }
    setText('pagination', `Página ${page + 1} de ${maxPage + 1}`);
    $('previous').disabled = page === 0; $('next').disabled = page === maxPage;
  }
  function render() {
    const summary = summarize(snapshot.issues);
    setText('total', summary.total); setText('done', summary.counts.Finalizadas);
    setText('doing', summary.counts['En curso']); setText('todo', summary.counts.Pendientes);
    setText('unknown', summary.counts['Sin clasificar']);
    setText('percent', `${summary.completedPercent.toLocaleString('es-EC')} %`);
    $('bar-done').style.width = `${summary.completedPercent}%`;
    $('bar-doing').style.width = `${summary.counts['En curso'] / summary.total * 100}%`;
    renderList('types', Object.entries(summary.types).sort((a, b) => b[1] - a[1]));
    renderList('assignees', Object.entries(summary.assignees).sort((a, b) => b[1] - a[1]).slice(0, 10));
    const names = Object.keys(summary.sprints).sort((a, b) => a.localeCompare(b, 'es', { numeric:true }));
    renderList('sprints', names.map(name => [name, summary.sprints[name]]),
      (_, group) => `${group.total} · ${group.Finalizadas} finalizadas · ${group['En curso']} en curso · ${group.Pendientes} pendientes`);
    const today = day(new Date().toISOString());
    const open = snapshot.issues.filter(issue => issue.category !== 'Finalizadas');
    const deadlines = { 'Plazo vencido':0, 'Vence hoy':0, 'Vence después':0, 'Sin fecha de vencimiento':0 };
    for (const issue of open) {
      const due = day(issue.dueDate);
      if (!due) deadlines['Sin fecha de vencimiento'] += 1;
      else if (due < today) deadlines['Plazo vencido'] += 1;
      else if (due === today) deadlines['Vence hoy'] += 1;
      else deadlines['Vence después'] += 1;
    }
    renderList('deadlines', Object.entries(deadlines));
    renderList('recent', snapshot.issues.filter(issue => issue.updated)
      .sort((a, b) => Date.parse(b.updated) - Date.parse(a.updated)).slice(0, 6)
      .map(issue => [`${issue.key} · ${issue.summary.length > 37 ? `${issue.summary.slice(0, 36)}…` : issue.summary}`,
        `${formatDate(issue.updated)} · ${issue.status}`]), (_, value) => value);
    renderGantt(); renderTable();
  }
  function setSnapshot(next, limited = '') {
    snapshot = next; page = 0;
    setText('exported-at', next.exportedAt ? formatDate(next.exportedAt) : 'No incluida en el archivo');
    setText('jira-updated', next.latestIssueUpdate ? formatDate(next.latestIssueUpdate) : 'No incluida en el archivo');
    setText('source', `${next.source} · ${next.issues.length} claves únicas de GS`);
    $('limited').hidden = !limited; $('limited').textContent = limited;
    $('error').hidden = true; $('content').hidden = false;
    populateFilters(); render();
  }
  function showError(cause) { $('error').textContent = cause.message || String(cause); $('error').hidden = false; }
  function downloadCsv() {
    if (!snapshot) return;
    const columns = [
      ['Clave', 'key'], ['Resumen', 'summary'], ['Estado', 'status'], ['Tipo', 'type'], ['Sprint', 'sprint'],
      ['Informador', 'reporter'], ['Responsable', 'assignee'], ['Creada', 'created'], ['Modificada', 'updated'],
      ['Inicio', 'startDate'], ['Vencimiento', 'dueDate'], ['Resuelta', 'resolutionDate'],
      ['Resolucion', 'resolution'], ['Prioridad', 'priority'], ['Padre', 'parent'], ['Descripcion', 'description']
    ];
    const esc = value => `"${String(value ?? '').replace(/"/g, '""')}"`;
    const rows = [columns.map(item => esc(item[0])).join(','),
      ...filtered.map(issue => columns.map(item => esc(issue[item[1]])).join(','))];
    const blob = new Blob(['\uFEFF', rows.join('\r\n')], { type:'text/csv;charset=utf-8' });
    const url = URL.createObjectURL(blob), anchor = document.createElement('a');
    anchor.href = url; anchor.download = `assaylab-jira-filtrado-${new Date().toISOString().slice(0, 10)}.csv`;
    anchor.click(); setTimeout(() => URL.revokeObjectURL(url), 1000);
  }

  for (const id of ids) $(id).addEventListener(id === 'search' ? 'input' : 'change', () => { page = 0; if (snapshot) renderTable(); });
  $('clear-filters').addEventListener('click', () => { for (const id of ids) $(id).value = ''; page = 0; renderTable(); });
  $('previous').addEventListener('click', () => { page -= 1; renderTable(); });
  $('next').addEventListener('click', () => { page += 1; renderTable(); });
  $('close-dialog').addEventListener('click', () => $('issue-dialog').close());
  $('download-csv').addEventListener('click', downloadCsv);
  $('print').addEventListener('click', () => window.print());
  $('file').addEventListener('change', async event => {
    const file = event.target.files?.[0]; if (!file) return;
    try {
      const text = await file.text();
      if (file.name.toLowerCase().endsWith('.json')) setSnapshot(readSnapshot(text));
      else {
        const issues = readIssues(text);
        setSnapshot({ exportedAt:'', latestIssueUpdate:'', source:'CSV importado', site:jiraSite, issues },
          'El CSV puede omitir descripción, fechas de sprint y metadatos. Para la vista completa importa el JSON generado por el actualizador local.');
      }
    } catch (cause) { showError(cause); }
  });
  const embedded = $('jira-data');
  if (embedded) {
    try { setSnapshot(readSnapshot(embedded.textContent)); }
    catch (cause) { showError(cause); }
  } else {
    fetch('dashboard_avance_jira_datos.json', { cache:'no-store' }).then(async response => {
      if (!response.ok) throw new Error('Todavía no hay exportación JSON local. Ejecuta el actualizador de Jira o importa un archivo completo.');
      setSnapshot(readSnapshot(await response.text()));
    }).catch(showError);
  }
})(typeof globalThis !== 'undefined' ? globalThis : this);
