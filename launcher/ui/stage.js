/* CRIMESIGHT Revival - stage creator (launcher window).
   The logic (which piece goes in each gap, validation) is in Python (stagelayout.py): here it only
   draws and collects the player's changes. Uses api(), T(), esc() and toast() from index.html. */
const SE = (() => {
  const G = 6;
  const COL = {floor:'#363c80', floorEnt:'#2c6170', block:'rgba(12,14,44,.42)', wall:'#aab0ff', wallSel:'#ffffff', wallBad:'#ff6a6a',
    door:'#ffb347', blocked:'#8a8fb8', byway:'#e04dff', window:'#4fe3ff', wolf:'#ff6a3d', entrance:'#7dffb0',
    gas:'#c8ff5a', spawn:'#ffffff', grid:'rgba(150,160,255,.10)', gridEdge:'rgba(150,160,255,.28)'};
  let CAT = null, LAY = null, VIEW = null, SEL = -1, DRAG = null, CUR_ID = '', BUSY = 0, PENDING = false;
  let V3 = {create: null, details: null}, ON3 = {create: false, details: false};   // the 3D preview of each map
  let SET = [];                                 // several rooms selected together (Shift-click, or a box): then SEL is -1
  const picked = k => k === SEL || SET.includes(k), chosen = () => SET.length ? SET : SEL >= 0 ? [SEL] : [];
  function choose(ks) { ks = [...new Set(ks)]; SEL = ks.length === 1 ? ks[0] : -1; SET = ks.length > 1 ? ks : []; }
  const roomName = type => T('stage_room_' + type.split('_').pop().replace(/\d+$/, ''));
  let SAVED = null, UNDO = [], REDO = [];      // SAVED: the stage as last saved/opened (to warn about unsaved changes)
  let cv, ctx, tr = {s: 8, ox: 0, oy: 0, x0: 0, z1: 0};
  const $ = s => document.querySelector(s);

  /* ---------- coordinates ---------- */
  function fit() {
    const r = cv.parentElement.getBoundingClientRect(), dpr = window.devicePixelRatio || 1;
    cv.width = Math.max(50, r.width * dpr); cv.height = Math.max(50, r.height * dpr);
    const [minX, maxX, minZ, maxZ] = CAT.grid;
    const x0 = G * minX - 3 - 1.5, x1 = G * maxX + 3 + 1.5, z0 = G * minZ - 3 - 1.5, z1 = G * maxZ + 3 + 1.5;
    const s = Math.min(cv.width / (x1 - x0), cv.height / (z1 - z0));
    tr = {s, x0, z1, ox: (cv.width - s * (x1 - x0)) / 2, oy: (cv.height - s * (z1 - z0)) / 2, dpr};
  }
  const sx = x => tr.ox + (x - tr.x0) * tr.s, sz = z => tr.oy + (tr.z1 - z) * tr.s;
  function toWorld(ev) {
    const r = cv.getBoundingClientRect();
    return [((ev.clientX - r.left) * tr.dpr - tr.ox) / tr.s + tr.x0, tr.z1 - ((ev.clientY - r.top) * tr.dpr - tr.oy) / tr.s];
  }
  const cellOf = (x, z) => [Math.round(x / G), Math.round(z / G)];
  function rot(lx, lz, yaw) { const a = yaw * Math.PI / 180, c = Math.cos(a), s = Math.sin(a); return [lx * c + lz * s, -lx * s + lz * c]; }
  function roomAt(i, j) {
    if (!VIEW) return -1;
    for (let k = VIEW.rooms.length - 1; k >= 0; k--) { const r = VIEW.rooms[k]; if (i >= r.i && i < r.i + r.w && j >= r.j && j < r.j + r.d) return k; }
    return -1;
  }

  /* ---------- drawing ---------- */
  function drawRoom(c, t, px, pz, yaw, map, opt) {
    const P = (lx, lz) => { const [x, z] = rot(lx, lz, yaw); return map(px + x, pz + z); };
    const tris = (list, color, seam) => {
      c.beginPath();
      for (const f of list) { let p = P(f[0], f[1]); c.moveTo(p[0], p[1]); p = P(f[2], f[3]); c.lineTo(p[0], p[1]); p = P(f[4], f[5]); c.lineTo(p[0], p[1]); c.closePath(); }
      c.fillStyle = color; c.fill(); if (seam) { c.strokeStyle = color; c.lineWidth = 1; c.stroke(); }
    };
    tris(t.floor, opt.floor, true);
    tris(t.block, COL.block, false);
    c.beginPath();
    for (const e of t.outline) { let p = P(e[0], e[1]); c.moveTo(p[0], p[1]); p = P(e[2], e[3]); c.lineTo(p[0], p[1]); }
    c.strokeStyle = opt.wall; c.lineWidth = opt.lw; c.lineCap = 'round'; c.stroke();
  }
  function bar(x, z, len, color, lw, dash) {
    const vert = Math.abs(Math.round(x)) % G !== 0;            // vertical edge: the bar runs along z
    ctx.beginPath();
    if (vert) { ctx.moveTo(sx(x), sz(z - len / 2)); ctx.lineTo(sx(x), sz(z + len / 2)); }
    else { ctx.moveTo(sx(x - len / 2), sz(z)); ctx.lineTo(sx(x + len / 2), sz(z)); }
    ctx.strokeStyle = color; ctx.lineWidth = lw * tr.dpr; ctx.lineCap = 'butt'; ctx.setLineDash(dash || []); ctx.stroke(); ctx.setLineDash([]);
  }
  function dot(x, z, r, color, label, textColor) {
    ctx.beginPath(); ctx.arc(sx(x), sz(z), r * tr.dpr, 0, 7); ctx.fillStyle = color; ctx.fill();
    if (label) { ctx.fillStyle = textColor || '#07081a'; ctx.font = `700 ${Math.round(r * 1.25 * tr.dpr)}px "Segoe UI",sans-serif`; ctx.textAlign = 'center'; ctx.textBaseline = 'middle'; ctx.fillText(label, sx(x), sz(z) + .5 * tr.dpr); }
  }
  function draw() {
    if (!CAT || !ctx) return;
    fit();
    ctx.clearRect(0, 0, cv.width, cv.height);
    const [minX, maxX, minZ, maxZ] = CAT.grid;
    ctx.lineWidth = 1;
    for (let i = minX; i <= maxX + 1; i++) { ctx.beginPath(); ctx.moveTo(sx(G * i - 3), sz(G * minZ - 3)); ctx.lineTo(sx(G * i - 3), sz(G * maxZ + 3)); ctx.strokeStyle = (i === minX || i === maxX + 1) ? COL.gridEdge : COL.grid; ctx.stroke(); }
    for (let j = minZ; j <= maxZ + 1; j++) { ctx.beginPath(); ctx.moveTo(sx(G * minX - 3), sz(G * j - 3)); ctx.lineTo(sx(G * maxX + 3), sz(G * j - 3)); ctx.strokeStyle = (j === minZ || j === maxZ + 1) ? COL.gridEdge : COL.grid; ctx.stroke(); }
    if (!VIEW) return;
    const bad = new Set(); for (const p of VIEW.problems) if (p.level === 'error') for (const k of p.rooms) bad.add(k);
    const map = (x, z) => [sx(x), sz(z)];
    VIEW.rooms.forEach((r, k) => {
      const t = CAT.types[r.type]; if (!t) return;
      drawRoom(ctx, t, r.x, r.z, r.yaw, map, {floor: r.entrance ? COL.floorEnt : COL.floor,
        wall: picked(k) ? COL.wallSel : (bad.has(k) ? COL.wallBad : COL.wall), lw: (picked(k) ? 2.6 : 1.6) * tr.dpr});
    });
    const spawnDrag = DRAG && DRAG.s !== undefined;
    if (!DRAG || !DRAG.moved || spawnDrag) for (const e of VIEW.edges) {
      if (e.kind === 'door') bar(e.x, e.z, 2.2, COL.door, 5);
      else if (e.kind === 'inner_door') bar(e.x, e.z, 1.6, COL.door, 3);
      else if (e.kind === 'blocked') bar(e.x, e.z, 2.2, COL.blocked, 5);
      else if (e.kind === 'inner_blocked' || e.kind === 'single') bar(e.x, e.z, 1.6, COL.blocked, 3);
      else if (e.kind === 'byway') { bar(e.x, e.z, 2.2, COL.byway, 5, [5 * tr.dpr, 3 * tr.dpr]); dot(e.x, e.z, 5, COL.byway, '?', '#fff'); }
      else if (e.kind === 'window' || e.kind === 'wall_window') bar(e.x, e.z, 2.0, COL.window, 2);
      else if (e.kind === 'wolf') { bar(e.x, e.z, 2.4, COL.wolf, 5); dot(e.x, e.z, 6.5, COL.wolf, 'W', '#fff'); }
      else if (e.kind === 'entrance') { bar(e.x, e.z, 3.2, COL.entrance, 6); }
    }
    const spawn = (i, j) => {
      ctx.setLineDash([4 * tr.dpr, 3 * tr.dpr]); ctx.strokeStyle = COL.spawn; ctx.lineWidth = 1.5 * tr.dpr;
      ctx.strokeRect(sx(G * i - 2.2), sz(G * j + 2.2), 4.4 * tr.s, 4.4 * tr.s); ctx.setLineDash([]);
    };
    LAY.spawns.forEach(([i, j], k) => { if (!spawnDrag || k !== DRAG.s || !DRAG.moved) { spawn(i, j); dot(G * i, G * j, 6, COL.spawn, 'S'); } });
    if (spawnDrag && DRAG.at) {                 // where it would land (only on a free square of a room), and the marker itself
      const c = spawnTarget(DRAG.at);
      if (c) spawn(c[0], c[1]);
      dot(DRAG.at[0], DRAG.at[1], 6, COL.spawn, 'S');
    }
    for (const [x, z] of LAY.gas) dot(x, z, 6, COL.gas, 'G');
    VIEW.rooms.forEach((r, k) => {
      const t = CAT.types[r.type]; if (!t) return;
      const [ox, oz] = rot(-(t.w - 1) * 3 - 1.9, (t.d - 1) * 3 + 1.9, r.yaw);
      dot(r.x + ox, r.z + oz, 6.5, picked(k) ? '#fff' : 'rgba(10,11,32,.85)', String(k + 1), picked(k) ? '#07081a' : '#c9ccff');
    });
    if (DRAG && DRAG.box && DRAG.at) {           // the selection box
      const [ax, az] = DRAG.box, [bx, bz] = DRAG.at, x = Math.min(sx(ax), sx(bx)), y = Math.min(sz(az), sz(bz));
      ctx.fillStyle = 'rgba(111,123,255,.12)'; ctx.strokeStyle = 'rgba(160,170,255,.8)'; ctx.lineWidth = 1 * tr.dpr;
      ctx.setLineDash([5 * tr.dpr, 3 * tr.dpr]);
      ctx.fillRect(x, y, Math.abs(sx(bx) - sx(ax)), Math.abs(sz(bz) - sz(az)));
      ctx.strokeRect(x, y, Math.abs(sx(bx) - sx(ax)), Math.abs(sz(bz) - sz(az))); ctx.setLineDash([]);
    }
  }
  function thumb(c, type) {
    const t = CAT.types[type], g = c.getContext('2d'), W = c.width, H = c.height;
    const s = Math.min(W / (t.w * G + 1), H / (t.d * G + 1));
    drawRoom(g, t, 0, 0, 0, (x, z) => [W / 2 + x * s, H / 2 - z * s], {floor: COL.floor, wall: COL.wall, lw: 1.4});
  }

  /* ---------- the 3D preview (stage3d.js): a block model of the map, to turn around; editing stays on the flat map */
  const mapNow = () => VIEW && {rooms: VIEW.rooms, edges: VIEW.edges, spawns: LAY.spawns, gas: LAY.gas};
  function show3d(which) {
    if (!ON3[which] || !CAT) return;
    const box = $(which === 'create' ? '#stview' : '#cdview');
    if (!V3[which]) V3[which] = S3D.create(box.querySelector('.v3'), CAT.types);
    const m = which === 'create' ? (mapNow() || {rooms: [], edges: [], spawns: [], gas: []}) : (BR.list.find(e => e.id === BR.open) || {}).map;
    if (m) V3[which].show(m);
  }
  function view3d(which, on) {
    ON3[which] = on;
    const box = $(which === 'create' ? '#stview' : '#cdview');
    box.classList.toggle('td', on);
    box.querySelectorAll('.v3sw button').forEach(b => b.classList.toggle('on', (b.dataset.v === '3') === on));
    if (on) { $('#sttip').classList.remove('on'); show3d(which); }
    else if (which === 'create') draw();
    else { const e = BR.list.find(x => x.id === BR.open); if (e) drawMap($('#cdcv'), e.map, true); }
  }

  /* ---------- panels ---------- */
  function stage() { return LAY ? CAT.stages.find(s => s.scene === LAY.base) : CAT.stages[0]; }
  function renderSide() {
    const KEY = [['#ffb347', 'door'], ['#8a8fb8', 'blocked'], ['#e04dff', 'byway'], ['#4fe3ff', 'window'], ['#ff6a3d', 'wolf'],
      ['#7dffb0', 'entrance'], ['#c8ff5a', 'gas'], ['#fff', 'spawn']];       // what the map's colours mean
    $('#sthelp').innerHTML = `<h4>${esc(T('stage_help_colours'))}</h4><div class="hkey">`
      + KEY.map(([c, k]) => `<span><i style="background:${c}"></i>${esc(T('stage_l_' + k))}</span>`).join('') + '</div>'
      + T('stage_howto').split('\n\n').map(sec => {     // sections: a title, then "key<TAB>what" rows
      const [title, ...rows] = sec.split('\n');
      return `<h4>${esc(title)}</h4><dl>${rows.map(r => { const [k, w] = r.split('\t'); return `<dt>${esc(k)}</dt><dd>${esc(w)}</dd>`; }).join('')}</dl>`;
    }).join('');
    $('#sthelpb').title = T('stage_help_btn');
    $('#strot').disabled = !(LAY && LAY.rooms.length); $('#strem').disabled = !chosen().length;
    $('#stclear').disabled = !LAY || !LAY.rooms.length;
    const P = $('#stprob');
    if (!VIEW) { P.innerHTML = ''; return; }
    P.innerHTML = VIEW.problems.length
      ? VIEW.problems.map((p, n) => `<div class="${p.level}" data-n="${n}">${esc(p.text)}</div>`).join('')
      : `<div class="ok">${esc(T('stage_ok'))}</div>`;
    P.querySelectorAll('.error').forEach(d => d.onclick = () => { const p = VIEW.problems[+d.dataset.n]; if (p.rooms.length) { choose([p.rooms[0]]); renderSide(); draw(); } });
    $('#ststats').textContent = $('#ststats').title = VIEW.stats || '';
  }
  function renderPalette() {
    // Every room type once, grouped by size; under each, the stages it comes from (the ones not in the base stage
    // come from the game's kit: dashed border). The base stage's own copy is used when it has one.
    const st = stage(), types = new Map();
    for (const s of [st, ...CAT.stages.filter(x => x !== st)])
      s.rooms.forEach((r, k) => {
        if (!types.has(r.type)) types.set(r.type, {ref: s === st ? {src: k} : {src: k, from: s.scene}, stages: []});
        const e = types.get(r.type); if (!e.stages.includes(s)) e.stages.push(s);
      });
    const num = s => s.label.split(' · ')[0], order = s => CAT.stages.indexOf(s);
    const list = [...types].map(([type, e]) => ({type, ...e, t: CAT.types[type]}))
      .sort((a, b) => a.t.w * a.t.d - b.t.w * b.t.d || a.t.w - b.t.w || !!a.ref.from - !!b.ref.from);
    const P = $('#stpal'); P.innerHTML = ''; P.classList.toggle('off', !LAY); $('#stspawn').classList.toggle('off', !LAY);
    let group = '';
    for (const {type, ref, stages, t} of list) {
      const size = `${t.w}×${t.d}`;
      if (size !== group) { group = size; const h = document.createElement('div'); h.className = 'grp'; h.textContent = size; P.appendChild(h); }
      const d = document.createElement('div'); d.className = 'pt' + (ref.from ? ' kit' : '');
      stages.sort((a, b) => order(a) - order(b));
      d.title = stages.map(s => s.label).join('\n');
      const c = document.createElement('canvas'); c.width = 168; c.height = 124; d.appendChild(c);
      d.appendChild(document.createTextNode(roomName(type)));
      const f = document.createElement('div'); f.className = 'from'; f.textContent = stages.map(num).join(' · '); d.appendChild(f);
      d.onclick = () => addRoom(ref); P.appendChild(d); thumb(c, type);
    }
  }
  let SHOWN = '';                               // the scenario the list last showed as open
  let PBASE = '';                               // the base the room list was drawn for
  function renderHead() {
    $('#stbase').innerHTML = `<option value="" disabled>${esc(T('stage_pick_original'))}</option>`
      + CAT.stages.map(s => `<option value="${esc(s.scene)}">${esc(s.label)}</option>`).join('');
    showBase();
    for (const b of ['#stsave', '#stname', '#stdesc']) $(b).disabled = !LAY;
    const M = $('#stmine');
    M.innerHTML = CAT.layouts.length ? '' : `<div class="none">${esc(T('stage_none'))}</div>`;
    for (const l of CAT.layouts) {
      const row = document.createElement('div'); row.className = 'row' + (l.id === CUR_ID ? ' cur' : '') + (l.enabled ? '' : ' off') + (l.ok === false ? ' bad' : '');
      const nm = document.createElement('span'); nm.className = 'nm'; nm.textContent = l.name; nm.title = l.ok === false ? T('stage_broken') : l.name; nm.onclick = () => load(l.id);
      if (l.ok === false) { const b = document.createElement('i'); b.className = 'warn'; b.textContent = '!'; b.title = T('stage_broken'); row.appendChild(b); }
      if (l.catalog) { const b = document.createElement('i'); b.className = 'cb ' + l.catalog; b.textContent = l.catalog === 'own' ? '↑' : '↓'; b.title = T(l.catalog === 'own' ? 'cat_badge_own' : 'cat_badge_got'); row.appendChild(b); }
      const tg = document.createElement('button'); tg.textContent = T(l.enabled ? 'mods_on' : 'mods_off'); tg.onclick = () => toggle(l.id, !l.enabled);
      const x = document.createElement('button'); x.className = 'x'; x.textContent = '×'; x.title = T('delete'); x.onclick = () => del(l.id);
      row.appendChild(nm); row.appendChild(tg); row.appendChild(x); M.appendChild(row);
    }
    const cur = M.querySelector('.row.cur');      // the open one: in sight, and a short flash when it just changed
    if (cur) { cur.scrollIntoView({block: 'nearest'}); if (CUR_ID !== SHOWN) cur.classList.add('now'); }
    SHOWN = CUR_ID;
    $('#stexp').disabled = $('#stpub').disabled = $('#stcopy').disabled = !CUR_ID; renderUndo();
    $('#stname').value = LAY ? LAY.name : ''; $('#stname').placeholder = T('stage_name_ph');
    $('#stdesc').value = LAY && LAY.desc || ''; $('#stdesc').placeholder = T('stage_desc_ph');
    dirty();
  }
  function dirty() {                            // unsaved changes: a dot on the open scenario in "My scenarios"
    const on = unsaved();
    const row = $('#stmine .row.cur'); if (row) { row.classList.toggle('dirty', on); row.querySelector('.nm').title = on ? T('stage_unsaved_dot') : row.querySelector('.nm').textContent; }
  }

  /* ---------- changes ---------- */
  function take(r) {
    if (!r) return false;
    if (r.error) { toast(r.error); return false; }
    VIEW = r; LAY = r.layout;
    if (SEL >= VIEW.rooms.length) SEL = -1;
    SET = SET.filter(k => k < VIEW.rooms.length); if (SET.length < 2) SET = [];
    if (PBASE !== LAY.base) { PBASE = LAY.base; renderPalette(); }   // the room list marks the base's own rooms
    renderSide(); draw(); show3d('create'); dirty(); return true;
  }
  async function refresh() {                    // recalculates in Python; if more changes arrive, only the last one counts
    if (BUSY) { PENDING = true; return; }
    BUSY = 1;
    try { do { PENDING = false; const r = await api('stage_derive', LAY); if (!PENDING) take(r); } while (PENDING); } finally { BUSY = 0; }
  }
  const snap = () => JSON.stringify(LAY);
  function mark() { UNDO.push(snap()); if (UNDO.length > 100) UNDO.shift(); REDO = []; renderUndo(); }   // before each change
  function step(from, to) {
    if (!from.length) return;
    to.push(snap()); LAY = JSON.parse(from.pop()); choose([]); DRAG = null; renderUndo(); refresh();
  }
  const undo = () => step(UNDO, REDO), redo = () => step(REDO, UNDO);
  function renderUndo() { $('#stundo').disabled = !UNDO.length; $('#stredo').disabled = !REDO.length; }
  function fresh() { UNDO = []; REDO = []; SAVED = state(); renderUndo(); dirty(); }    // a stage just opened or saved
  const typed = () => ({name: $('#stname').value.trim(), desc: $('#stdesc').value.split(/\s+/).join(' ').trim()});
  const state = () => LAY && JSON.stringify([                                // what counts as a change: field by field (not
    ...['base', 'rooms', 'blocked', 'byways', 'wolves', 'gas', 'spawns'].map(k => LAY[k]), typed()]);   // their order); name and description as typed
  const unsaved = () => !!LAY && SAVED !== null && state() !== SAVED;
  async function discard() { return !unsaved() || await ask(T('stage_unsaved'), T('stage_discard'), T('stage_keep')); }
  /* Where new rooms go (added from the list or pasted): a free spot against the rooms already there, as close as
     possible to the mouse when it's on the grid, else to the middle of the scenario. cells: [i, j] from the corner. */
  function spot(cells, near) {                  // near: a corner to aim for instead of the mouse
    const [minX, maxX, minZ, maxZ] = CAT.grid, rs = VIEW ? VIEW.rooms : [];
    const W = Math.max(...cells.map(c => c[0])) + 1, D = Math.max(...cells.map(c => c[1])) + 1;
    let ti, tj;
    if (near) [ti, tj] = near;
    else if (MOUSE) [ti, tj] = [MOUSE[0] - (W - 1) / 2, MOUSE[1] - (D - 1) / 2];
    else if (rs.length) {
      const n = rs.reduce((a, r) => a + r.w * r.d, 0);
      ti = rs.reduce((a, r) => a + (r.i + (r.w - 1) / 2) * r.w * r.d, 0) / n - (W - 1) / 2;
      tj = rs.reduce((a, r) => a + (r.j + (r.d - 1) / 2) * r.w * r.d, 0) / n - (D - 1) / 2;
    } else [ti, tj] = [(minX + maxX - W + 1) / 2, (minZ + maxZ - D + 1) / 2];
    let best = null, bestScore = Infinity;
    for (let j = minZ; j <= maxZ - D + 1; j++) for (let i = minX; i <= maxX - W + 1; i++) {
      if (cells.some(([a, b]) => roomAt(i + a, j + b) >= 0)) continue;
      const touch = !rs.length || cells.some(([a, b]) => [[1, 0], [-1, 0], [0, 1], [0, -1]].some(([di, dj]) => roomAt(i + a + di, j + b + dj) >= 0));
      const score = Math.hypot(i - ti, j - tj) + (touch ? 0 : 100);
      if (score < bestScore) { bestScore = score; best = [i, j]; }
    }
    return best;
  }
  function full(what, adding) {                 // past the scenario's limit (rooms, gas, spawns): says so and refuses
    const max = CAT.limits[what]; if (LAY[what].length + adding <= max) return false;
    toast(T('stage_full_' + what).replace('{max}', max)); return true;
  }
  function addRoom(ref) {
    if (!LAY) return toast(T('stage_open_first'));
    const home = ref.from ? CAT.stages.find(s => s.scene === ref.from) : stage();
    const t = CAT.types[home.rooms[ref.src].type], cells = [];
    for (let a = 0; a < t.w; a++) for (let b = 0; b < t.d; b++) cells.push([a, b]);
    if (full('rooms', 1)) return;
    const at = spot(cells); if (!at) return;
    mark(); LAY.rooms.push(Object.assign({src: ref.src, i: at[0], j: at[1], rot: 0}, ref.from ? {from: ref.from} : {}));
    choose([LAY.rooms.length - 1]); renderSide(); refresh();
  }
  /* What was put inside a room goes with it: gas points, starting squares and wild dog windows move, turn and go
     away with the room. Furniture or passages on its doorways are dropped when it moves (those doorways change). */
  function contents(k) {
    const r = VIEW.rooms[k], x0 = G * r.i - 3, x1 = G * (r.i + r.w) - 3, z0 = G * r.j - 3, z1 = G * (r.j + r.d) - 3;
    const ins = (x, z) => x >= x0 && x <= x1 && z >= z0 && z <= z1, key = k2 => k2.split(',').map(Number);
    return {gas: LAY.gas.filter(g => ins(g[0], g[1])), spawns: LAY.spawns.filter(c => ins(G * c[0], G * c[1])),
            wolves: LAY.wolves.filter(w => ins(...key(w))), doors: [...LAY.blocked, ...LAY.byways].filter(e => ins(...key(e)))};
  }
  function contentsOf(ks) {
    const all = ks.map(contents), u = name => [...new Set(all.flatMap(c => c[name]))];
    return {gas: u('gas'), spawns: u('spawns'), wolves: u('wolves'), doors: u('doors')};
  }
  function carry(c, f) {                         // f: (x, z) -> new (x, z) for the room's contents
    for (const g of c.gas) [g[0], g[1]] = f(g[0], g[1]);
    for (const s of c.spawns) { const [x, z] = f(G * s[0], G * s[1]); s[0] = Math.round(x / G); s[1] = Math.round(z / G); }
    LAY.wolves = LAY.wolves.map(w => c.wolves.includes(w) ? f(...w.split(',').map(Number)).map(Math.round).join(',') : w);
    c.wolves = c.wolves.map(w => f(...w.split(',').map(Number)).map(Math.round).join(','));
  }
  function forget(c, all) {                     // drops the doorway choices (and, if all, everything) of a room
    LAY.blocked = LAY.blocked.filter(e => !c.doors.includes(e)); LAY.byways = LAY.byways.filter(e => !c.doors.includes(e));
    if (!all) return;
    LAY.gas = LAY.gas.filter(g => !c.gas.includes(g)); LAY.spawns = LAY.spawns.filter(s => !c.spawns.includes(s));
    LAY.wolves = LAY.wolves.filter(w => !c.wolves.includes(w));
  }
  /* Turn: the selected rooms, or the whole scenario when none is selected, with what's in them (worked out in Python). */
  async function rotate() {
    if (!LAY || !LAY.rooms.length || BUSY) return;
    mark();
    const r = await api('stage_transform', LAY, chosen());
    if (!take(r)) { UNDO.pop(); renderUndo(); }
  }
  function nudge(di, dj) {                      // arrow keys: the selection one square over, with what's in it
    const ks = chosen(); if (!ks.length) return;
    const [minX, maxX, minZ, maxZ] = CAT.grid;
    for (const k of ks) {
      const r = VIEW.rooms[k];
      for (let a = 0; a < r.w; a++) for (let b = 0; b < r.d; b++) {
        const i = r.i + a + di, j = r.j + b + dj;          // like dragging: over other rooms is fine (it shows as a problem)
        if (i < minX || i > maxX || j < minZ || j > maxZ) return;
      }
    }
    mark();
    const c = contentsOf(ks), f = (x, z) => [x + G * di, z + G * dj], mv = e => f(...e.split(',').map(Number)).join(',');
    carry(c, f);
    LAY.blocked = LAY.blocked.map(e => c.doors.includes(e) ? mv(e) : e); LAY.byways = LAY.byways.map(e => c.doors.includes(e) ? mv(e) : e);
    for (const k of ks) {                        // the map too, so a held arrow key goes on from where the rooms are
      const v = VIEW.rooms[k]; v.i += di; v.j += dj; v.x += G * di; v.z += G * dj;
      LAY.rooms[k].i = v.i; LAY.rooms[k].j = v.j;
    }
    draw(); refresh();
  }
  /* Copy and paste: rooms with their gas points, furniture, passages and wild dog windows (not starting areas: a
     scenario has its own). Kept while the launcher is open, so a wing can go into another scenario too. */
  let CLIP = null;
  function copy(quiet, moving) {               // moving (cut): starting areas go too
    const ks = chosen(); if (!ks.length) return false;
    const c = contentsOf(ks), i0 = Math.min(...ks.map(k => VIEW.rooms[k].i)), j0 = Math.min(...ks.map(k => VIEW.rooms[k].j));
    const rel = e => { const [x, z] = e.split(',').map(Number); return [x - G * i0, z - G * j0]; };
    CLIP = {rooms: ks.map(k => { const r = LAY.rooms[k], v = VIEW.rooms[k];
              return {src: r.src, from: r.from || LAY.base, rot: r.rot, i: v.i - i0, j: v.j - j0, w: v.w, d: v.d}; }),
            gas: c.gas.map(g => [g[0] - G * i0, g[1] - G * j0]), wolves: c.wolves.map(rel),
            blocked: c.doors.filter(e => LAY.blocked.includes(e)).map(rel), byways: c.doors.filter(e => LAY.byways.includes(e)).map(rel),
            spawns: moving ? c.spawns.map(s => [s[0] - i0, s[1] - j0]) : []};
    if (!quiet) toast(T('stage_copied_rooms').replace('{n}', ks.length));
    return true;
  }
  function cut() { if (copy(true, true)) { remove(); toast(T('stage_cut_rooms').replace('{n}', CLIP.rooms.length)); } }
  function duplicate() {                        // a copy of the selection right next to it (what you copied before stays)
    const ks = chosen(), keep = CLIP; if (!ks.length || !copy(true)) return;
    const rs = ks.map(k => VIEW.rooms[k]), i0 = Math.min(...rs.map(r => r.i)), j0 = Math.min(...rs.map(r => r.j));
    paste([i0, j0]); CLIP = keep;
  }
  function paste(near) {
    if (!CLIP || !LAY || full('rooms', CLIP.rooms.length)) return;
    const cells = CLIP.rooms.flatMap(r => { const c = []; for (let a = 0; a < r.w; a++) for (let b = 0; b < r.d; b++) c.push([r.i + a, r.j + b]); return c; });
    const where = spot(cells, Array.isArray(near) ? near : null);
    if (where) {
      const [i0, j0] = where;
      mark();
      const at = ([x, z]) => [x + G * i0, z + G * j0], key = p => at(p).map(Math.round).join(','), n = LAY.rooms.length;
      for (const r of CLIP.rooms) LAY.rooms.push(Object.assign({src: r.src, i: i0 + r.i, j: j0 + r.j, rot: r.rot}, r.from !== LAY.base ? {from: r.from} : {}));
      const gas = CLIP.gas.map(g => at(g).map(v => Math.round(v * 100) / 100)), room = CAT.limits.gas - LAY.gas.length;
      LAY.gas.push(...gas.slice(0, Math.max(0, room)));
      if (gas.length > room) toast(T('stage_full_gas').replace('{max}', CAT.limits.gas));
      LAY.spawns.push(...CLIP.spawns.slice(0, Math.max(0, CAT.limits.spawns - LAY.spawns.length)).map(s => [s[0] + i0, s[1] + j0]));
      LAY.wolves.push(...CLIP.wolves.map(key)); LAY.blocked.push(...CLIP.blocked.map(key)); LAY.byways.push(...CLIP.byways.map(key));
      choose(CLIP.rooms.map((r, k) => n + k)); renderSide(); refresh(); return;
    }
    toast(T('stage_no_room_paste'));
  }
  function remove() {                           // the selected room, or all the selected ones
    const ks = chosen(); if (!ks.length) return;
    mark(); forget(contentsOf(ks), true);
    LAY.rooms = LAY.rooms.filter((r, k) => !ks.includes(k)); choose([]); refresh();
  }
  function clear() {                            // an empty grid (the base stays): Undo brings it all back
    if (!LAY.rooms.length) return;
    mark(); Object.assign(LAY, {rooms: [], blocked: [], byways: [], wolves: [], gas: [], spawns: []}); choose([]); refresh();
  }
  function toggleList(name, key, on) { LAY[name] = LAY[name].filter(k => k !== key); if (on) LAY[name].push(key); }
  function clickEdge(e) {
    mark();
    if (e.kind === 'door') toggleList('blocked', e.key, true);
    else if (e.kind === 'blocked') { toggleList('blocked', e.key, false); toggleList('byways', e.key, true); }
    else if (e.kind === 'byway') { toggleList('byways', e.key, false); toggleList('blocked', e.key, false); }
    else if (e.kind === 'window') toggleList('wolves', e.key, true);
    else if (e.kind === 'wolf') toggleList('wolves', e.key, false);
    refresh();
  }
  /* Left-click: drag rooms and starting areas (new ones come from the list; dropped outside the rooms, one is
     removed). Right-click: a door (door → furniture → passage), a window (wild dogs) or elsewhere in a room (gas
     point). Removing a gas point works anywhere, even if its room is gone. */
  function down(ev) {
    help(false);
    if (!VIEW || (ev.button !== 0 && ev.button !== 2)) return;
    const [x, z] = toWorld(ev), [i, j] = cellOf(x, z);
    if (ev.button === 2) return place(x, z, i, j);
    const hit = 10 * tr.dpr / tr.s;              // only the "S" marker: the rest of the square still grabs the room
    const s = LAY.spawns.findIndex(p => Math.hypot(G * p[0] - x, G * p[1] - z) < hit);
    if (s >= 0) { DRAG = {s, at: [x, z], moved: false, cx: ev.clientX, cy: ev.clientY}; return; }
    const k = roomAt(i, j);
    if (k >= 0 && ev.shiftKey) {                 // Shift-click: adds the room to the selection, or takes it out
      const ks = chosen(); choose(ks.includes(k) ? ks.filter(x => x !== k) : [...ks, k]);
    } else if (k >= 0) {                         // a room (with the others selected with it, they all move)
      const ks = picked(k) && SET.length ? SET : [k], r = VIEW.rooms[k];
      if (!picked(k)) choose([k]);
      DRAG = {k, ks, di: i - r.i, dj: j - r.j, moved: false};
    } else {                                     // an empty spot: drag a box around rooms to select them
      DRAG = {box: [x, z], at: null, add: ev.shiftKey ? chosen() : []};
      if (!ev.shiftKey) choose([]);
    }
    renderSide(); draw();
  }
  function place(x, z, i, j) {
    let best = null;
    for (const e of VIEW.edges) if (e.toggle) { const d = Math.hypot(e.x - x, e.z - z); if (d < 1.2 && (!best || d < best.d)) best = {d, e}; }
    if (best) return clickEdge(best.e);
    const g = LAY.gas.findIndex(p => Math.hypot(p[0] - x, p[1] - z) < 1.3);
    if (g >= 0) { mark(); LAY.gas.splice(g, 1); }
    else if (roomAt(i, j) < 0) return;
    else if (full('gas', 1)) return;
    else { mark(); LAY.gas.push([G * i + (x >= G * i ? 1.5 : -1.5), G * j + (z >= G * j ? 1.5 : -1.5)]); }
    refresh();
  }
  function spawnTarget(at) {                    // the square a starting area dropped at `at` goes to, or null
    const [i, j] = cellOf(at[0], at[1]);
    if (roomAt(i, j) < 0 || LAY.spawns.some((p, k) => k !== DRAG.s && p[0] === i && p[1] === j)) return null;
    return [i, j];
  }
  function overCanvas(ev) {
    const r = cv.getBoundingClientRect();
    return ev.clientX >= r.left && ev.clientX < r.right && ev.clientY >= r.top && ev.clientY < r.bottom;
  }
  let MOUSE = null;                             // the square under the mouse, while it's on the grid
  function hover(ev) {                          // the name of the room under the mouse
    const tip = $('#sttip');
    MOUSE = VIEW && overCanvas(ev) && !browsing() ? cellOf(...toWorld(ev)) : null;
    const k = !DRAG && VIEW && overCanvas(ev) ? roomAt(...cellOf(...toWorld(ev))) : -1;
    if (k < 0) { tip.classList.remove('on'); return; }
    const r = cv.getBoundingClientRect();
    tip.textContent = `${k + 1} · ${roomName(VIEW.rooms[k].type)}`;
    tip.style.left = (ev.clientX - r.left + 14) + 'px'; tip.style.top = (ev.clientY - r.top + 16) + 'px';
    tip.classList.add('on');
  }
  function boxed() {                            // the rooms the selection box touches
    const [a, b] = [cellOf(...DRAG.box), cellOf(...DRAG.at)];
    const i0 = Math.min(a[0], b[0]), i1 = Math.max(a[0], b[0]), j0 = Math.min(a[1], b[1]), j1 = Math.max(a[1], b[1]);
    return VIEW.rooms.map((r, k) => r.i <= i1 && r.i + r.w - 1 >= i0 && r.j <= j1 && r.j + r.d - 1 >= j0 ? k : -1).filter(k => k >= 0);
  }
  function move(ev) {
    hover(ev);
    if (!DRAG) return;
    if (DRAG.box) { DRAG.at = toWorld(ev); choose([...DRAG.add, ...boxed()]); renderSide(); return draw(); }
    if (DRAG.s !== undefined) {
      if (!DRAG.moved && DRAG.cx !== undefined && Math.hypot(ev.clientX - DRAG.cx, ev.clientY - DRAG.cy) < 5) return;  // a click, not a drag
      DRAG.at = overCanvas(ev) ? toWorld(ev) : null; DRAG.moved = true; return draw();
    }
    const [x, z] = toWorld(ev), [i, j] = cellOf(x, z), r = VIEW.rooms[DRAG.k], ni = i - DRAG.di, nj = j - DRAG.dj;
    if (ni === r.i && nj === r.j) return;
    if (!DRAG.moved) { mark(); DRAG.c = contentsOf(DRAG.ks); forget(DRAG.c); }
    const di = ni - r.i, dj = nj - r.j, dx = G * di, dz = G * dj;
    carry(DRAG.c, (x, z) => [x + dx, z + dz]);
    for (const k of DRAG.ks) {
      const v = VIEW.rooms[k]; v.i += di; v.j += dj; v.x += dx; v.z += dz;
      LAY.rooms[k].i = v.i; LAY.rooms[k].j = v.j;
    }
    DRAG.moved = true; draw();
  }
  function up() {
    if (!DRAG) return;
    if (DRAG.box) { DRAG = null; renderSide(); return draw(); }
    const d = DRAG, c = d.s !== undefined && d.moved && d.at ? spawnTarget(d.at) : null;
    if (d.s !== undefined && d.moved) {
      if (d.s < 0 && c) { if (!full('spawns', 1)) { mark(); LAY.spawns.push(c); } }                                   // a new one, from the list
      else if (d.s >= 0 && !c && (!d.at || roomAt(...cellOf(d.at[0], d.at[1])) < 0)) {   // dropped outside the rooms
        mark(); LAY.spawns.splice(d.s, 1);
      } else if (d.s >= 0 && c && (c[0] !== LAY.spawns[d.s][0] || c[1] !== LAY.spawns[d.s][1])) { mark(); LAY.spawns[d.s] = c; }
      DRAG = null; return refresh();
    }
    if (d.s >= 0) { DRAG = null; choose([roomAt(...LAY.spawns[d.s])].filter(k => k >= 0)); renderSide(); return draw(); }   // clicked: selects its room
    DRAG = null;
    if (d.moved) return refresh();
    if (d.ks && d.ks.length > 1) { choose([d.k]); renderSide(); }        // a click on one of a group: just that one
    draw();
  }
  function help(on) {                           // the controls, over the map
    on = on === undefined ? !$('#sthelp').classList.contains('on') : on;
    $('#sthelp').classList.toggle('on', on); $('#sthelpb').classList.toggle('on', on);
  }
  function key(ev) {
    if (!$('#stage').classList.contains('on') || $('#ask').classList.contains('on')) return;
    if (ev.key === 'Escape' && $('#cdetail').classList.contains('on')) return closeDetails();
    if (ev.key === 'Escape' && $('#sthelp').classList.contains('on')) return help(false);
    if (/INPUT|SELECT|TEXTAREA/.test(ev.target.tagName)) return;
    if (browsing()) { if (ev.key === 'Escape') close(); return; }
    const k = ev.key.toLowerCase();
    if ((ev.ctrlKey || ev.metaKey) && (k === 'z' || k === 'y')) { ev.preventDefault(); return (k === 'y' || ev.shiftKey) ? redo() : undo(); }
    if ((ev.ctrlKey || ev.metaKey) && k === 'c') { ev.preventDefault(); return copy(); }
    if ((ev.ctrlKey || ev.metaKey) && k === 'v') { ev.preventDefault(); return paste(); }
    if ((ev.ctrlKey || ev.metaKey) && k === 'x') { ev.preventDefault(); return cut(); }
    if ((ev.ctrlKey || ev.metaKey) && k === 'd') { ev.preventDefault(); return duplicate(); }
    if (ev.ctrlKey || ev.metaKey || ev.altKey) return;
    const arrow = {ArrowLeft: [-1, 0], ArrowRight: [1, 0], ArrowUp: [0, 1], ArrowDown: [0, -1]}[ev.key];
    if (arrow) { ev.preventDefault(); return nudge(...arrow); }
    if (k === 'r') rotate();
    else if (ev.key === 'Delete' || ev.key === 'Backspace') remove();
    else if (ev.key === 'Escape') close();
  }

  /* ---------- header actions ---------- */
  /* The box at the top only opens templates: an original, as a new scenario not saved yet. It shows the original
     while that template is what's open; a saved scenario is its own thing, so then it shows nothing. */
  const showBase = () => { $('#stbase').value = LAY && !CUR_ID ? LAY.base : ''; };
  async function setBase(scene) {
    if (!await discard()) return showBase();
    const r = await api('stage_default', scene);
    if (r && !r.error) { CUR_ID = ''; choose([]); }
    if (take(r)) { renderHead(); fresh(); newView(); } else showBase();
  }
  function unload() {                           // nothing open
    CUR_ID = ''; LAY = null; VIEW = null; SAVED = null; PBASE = ''; UNDO = []; REDO = []; choose([]); DRAG = null;
    renderPalette(); renderHead(); renderSide(); renderUndo(); draw(); show3d('create'); $('#ststats').textContent = $('#ststats').title = '';
  }
  const newView = () => { if (ON3.create && V3.create) V3.create.reset(); };   // another scenario: the 3D camera starts again
  /* Opens a saved scenario. The one already open: with unsaved changes, it goes back to how it was saved (after
     asking); without, nothing happens. again: reload it anyway (Browse may have just updated it). */
  async function load(id, again) {
    if (!id || (id === CUR_ID && !again && !unsaved()) || !await discard()) return;
    const r = await api('stage_load', id);
    if (take(r)) { CUR_ID = id; choose([]); renderPalette(); renderHead(); fresh(); newView(); }
  }
  async function save() {
    if (!LAY) return;
    Object.assign(LAY, typed()); if (!LAY.desc) delete LAY.desc;
    const r = await api('stage_save', LAY, CUR_ID); if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts; CUR_ID = r.id; SAVED = state(); renderHead(); toast(r.msg);
  }
  async function saveCopy() {                   // what's on screen, as a new scenario: the one it came from stays as saved
    if (!CUR_ID) return;
    Object.assign(LAY, typed()); if (!LAY.desc) delete LAY.desc;
    const r = await api('stage_copy', LAY, CUR_ID); if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts; CUR_ID = r.id; LAY.name = r.name; renderHead(); fresh(); toast(r.msg);
  }
  async function del(id) {                      // the × of a stage in My scenarios
    const l = CAT.layouts.find(x => x.id === id);
    if (!l || !await ask(T('delete_q', {name: l.name}), T('delete'), T('cancel'))) return;
    const r = await api('stage_delete', id); if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts;
    if (id === CUR_ID) unload();                // the open one: the editor empties
    renderHead();
  }
  async function toggle(id, on) {
    const r = await api('stage_toggle', id, on); if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts; renderHead();
  }
  async function imp() {
    if (!await discard()) return;
    const r = await api('stage_import'); if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts; toast(r.msg); SAVED = null; await load(r.id);
  }
  async function exp() {
    if (!CUR_ID) return;
    const r = await api('stage_export', CUR_ID); if (!r) return; toast(r.error || r.msg);
  }

  /* ---------- publish (Create tab) ---------- */
  async function publish() {
    const l = CAT.layouts.find(x => x.id === CUR_ID);
    if (!l) return;                              // (the button is off while no saved scenario is open)
    if (unsaved()) return toast(T('cat_save_first'));
    if (VIEW && !VIEW.ok) return toast(T('cat_fix_first'));
    if (l.catalog !== 'own' && !await ask(T('cat_publish_q', {name: l.name}), T('cat_publish'), T('cancel'), true)) return;
    const b = $('#stpub'); b.disabled = true;
    try {
      const r = await api('catalog_publish', CUR_ID); if (!r) return; if (r.error) return toast(r.error);
      CAT.layouts = r.layouts; renderHead(); toast(r.msg); BR.stale = true;
    } finally { b.disabled = !CUR_ID; }
  }

  /* ---------- Browse tab: the scenario catalog ---------- */
  const BR = {sort: 'new', page: 0, pages: 1, total: 0, list: [], stale: true, busy: 0, timer: 0, open: null};
  const DL = '<svg viewBox="0 0 24 24"><path d="M12 4v12m0 0-5-5m5 5 5-5M5 20h14"/></svg>';
  const label = base => { const st = CAT.stages.find(s => s.scene === base); return st ? st.label : base; };
  const num = base => label(base).split(' · ')[0];
  const day = t => new Date(t * 1000).toLocaleDateString(document.documentElement.lang || undefined, {year: 'numeric', month: 'short', day: 'numeric'});
  /* A scenario's map, fitted to its own rooms (not the whole grid): floors and walls as in the editor, then doors,
     passages, wild dog entrances, front doors, gas points and starting areas. */
  function drawMap(c, m, big) {
    const dpr = window.devicePixelRatio || 1, rc = c.getBoundingClientRect();
    c.width = Math.max(40, rc.width * dpr); c.height = Math.max(40, rc.height * dpr);
    const g = c.getContext('2d'); g.clearRect(0, 0, c.width, c.height);
    if (!m || !m.rooms.length) return;
    let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9;
    for (const q of m.rooms) { x0 = Math.min(x0, G * q.i - 3); x1 = Math.max(x1, G * (q.i + q.w) - 3); z0 = Math.min(z0, G * q.j - 3); z1 = Math.max(z1, G * (q.j + q.d) - 3); }
    const pad = big ? 4 : 3, W = c.width, H = c.height;
    const s = Math.min(W / (x1 - x0 + 2 * pad), H / (z1 - z0 + 2 * pad));
    const ox = (W - s * (x1 - x0)) / 2, oy = (H - s * (z1 - z0)) / 2;
    const P = (x, z) => [ox + (x - x0) * s, oy + (z1 - z) * s];
    g.shadowColor = 'rgba(111,123,255,.45)'; g.shadowBlur = (big ? 18 : 10) * dpr;
    for (const q of m.rooms) { const t = CAT.types[q.type]; if (t) drawRoom(g, t, q.x, q.z, q.yaw, P, {floor: q.entrance ? COL.floorEnt : COL.floor, wall: COL.wall, lw: (big ? 1.7 : 1.1) * dpr}); }
    g.shadowBlur = 0;
    const lw = Math.max(1.5 * dpr, s * .55);
    const barAt = (x, z, len, color) => {
      const vert = Math.abs(Math.round(x)) % G !== 0, [a, b] = vert ? [P(x, z - len / 2), P(x, z + len / 2)] : [P(x - len / 2, z), P(x + len / 2, z)];
      g.beginPath(); g.moveTo(a[0], a[1]); g.lineTo(b[0], b[1]); g.strokeStyle = color; g.lineWidth = lw; g.lineCap = 'round'; g.stroke();
    };
    const dotAt = (x, z, r, color, label) => {
      const [px, pz] = P(x, z), rr = Math.max(r * dpr, s * r / 4.5);
      g.beginPath(); g.arc(px, pz, rr, 0, 7); g.fillStyle = color; g.fill();
      if (label && big) { g.fillStyle = '#07081a'; g.font = `700 ${Math.round(rr * 1.2)}px "Segoe UI",sans-serif`; g.textAlign = 'center'; g.textBaseline = 'middle'; g.fillText(label, px, pz + .5 * dpr); }
    };
    for (const e of m.edges) {
      if (e.kind === 'door' || e.kind === 'inner_door') barAt(e.x, e.z, e.kind === 'door' ? 2.2 : 1.6, COL.door);
      else if (e.kind === 'blocked' || e.kind === 'inner_blocked') barAt(e.x, e.z, e.kind === 'blocked' ? 2.2 : 1.6, COL.blocked);
      else if (e.kind === 'byway') { barAt(e.x, e.z, 2.2, COL.byway); dotAt(e.x, e.z, 2.4, COL.byway); }
      else if (e.kind === 'wolf') { barAt(e.x, e.z, 2.4, COL.wolf); dotAt(e.x, e.z, 2.6, COL.wolf, 'W'); }
      else if (e.kind === 'entrance') barAt(e.x, e.z, 3.2, COL.entrance);
    }
    for (const [x, z] of m.gas) dotAt(x, z, 2.4, COL.gas, 'G');
    for (const [i, j] of m.spawns) dotAt(G * i, G * j, 2.6, COL.spawn, 'S');
  }
  function action(e, inCard) {         // what you can do with a catalog scenario
    if (e.ok === false) return inCard ? '' : `<div class="cdnote">${esc(T('cat_broken'))}</div>`;
    if (e.state === 'have') return `<span class="chave">✓ ${esc(T('cat_have'))}</span>`;
    if (e.state === 'edited') return `<span class="cedit">${esc(T('cat_edited'))}</span>`;
    if (e.state === 'update') return `<button class="btn small cupd" data-get="${esc(e.id)}">${esc(T('cat_update'))}</button>`;
    return `<button class="btn small" data-get="${esc(e.id)}">${DL.replace('<svg', '<svg style="width:13px;height:13px;fill:none;stroke:currentColor;stroke-width:2.6;stroke-linecap:round;stroke-linejoin:round;vertical-align:-2px;margin-right:5px"')}${esc(T('cat_get'))}</button>`;
  }
  const byLine = e => esc(T('cat_by', {author: e.author}));
  const fromLine = e => e.based_on ? esc(T('cat_based_on', {name: e.based_on.name, author: e.based_on.author || '?'})) : '';
  function card(e) {
    const d = document.createElement('div'); d.className = 'ccard'; d.dataset.id = e.id;
    d.innerHTML = `<div class="cmap"><canvas></canvas><span class="cpill base" title="${esc(label(e.base))}">${esc(num(e.base))}</span>
      <span class="cpill dl" title="${esc(T('cat_downloads', {n: e.downloads}))}">${DL}${e.downloads}</span>
      ${e.mine ? `<span class="cpill mine">${esc(T('cat_yours'))}</span>` : ''}</div>
      <div class="cinfo"><div class="cname" title="${esc(e.name)}">${esc(e.name)}</div><div class="cby">${byLine(e)}</div>
      ${e.based_on ? `<div class="cfrom" title="${fromLine(e)}">${fromLine(e)}</div>` : ''}
      ${e.desc ? `<div class="cdesc" title="${esc(e.desc)}">${esc(e.desc)}</div>` : ''}
      <div class="cact">${action(e, true)}</div></div>`;
    d.onclick = ev => { const b = ev.target.closest('[data-get]'); if (b) { ev.stopPropagation(); get(b.dataset.get, b); } else details(e.id); };
    return d;
  }
  function renderBrowse() {
    const grid = $('#cgrid'); grid.innerHTML = '';
    BR.list.forEach((e, k) => { const c = card(e); c.style.animationDelay = Math.min(k % 24, 12) * 25 + 'ms'; grid.appendChild(c); });
    requestAnimationFrame(() => grid.querySelectorAll('.ccard').forEach(c => drawMap(c.querySelector('canvas'), (BR.list.find(e => e.id === c.dataset.id) || {}).map)));
    $('#cmore').parentElement.classList.toggle('on', BR.page + 1 < BR.pages);
    $('#ccount').textContent = BR.total ? T('cat_count', {n: BR.total}) : '';
  }
  function emptyState(text, spin) {
    const st = $('#cstate');
    st.innerHTML = spin ? `<div class="spinner"></div><div>${esc(text)}</div>`
      : `<svg class="cico" viewBox="0 0 48 48"><rect x="7" y="9" width="15" height="13" rx="2"/><rect x="26" y="9" width="15" height="21" rx="2"/><rect x="7" y="26" width="15" height="13" rx="2"/><path d="M30 39h7M33.5 35.5v7"/></svg><div>${esc(text)}</div>`;
    st.classList.toggle('on', !!text);
  }
  async function browse(reset) {
    if (reset) { BR.page = 0; BR.list = []; }
    const n = ++BR.busy, q = $('#cq').value.trim();
    if (!BR.list.length) { $('#cgrid').innerHTML = ''; $('#cmore').parentElement.classList.remove('on'); emptyState(T('cat_loading'), true); }
    $('#cmore').disabled = true;
    const r = await api('catalog_browse', BR.sort, q, $('#cbase').value, BR.page);
    if (n !== BR.busy) return;                       // a newer search went out meanwhile
    $('#cmore').disabled = false;
    if (!r || r.error) { emptyState(r ? r.error : T('err_unexpected', {err: '?'})); BR.stale = true; return; }
    BR.stale = false; BR.pages = r.pages; BR.total = r.total;
    BR.list = BR.page ? BR.list.concat(r.entries.filter(e => !BR.list.some(x => x.id === e.id))) : r.entries;
    emptyState(BR.list.length ? '' : T(q || $('#cbase').value ? 'cat_none_found' : 'cat_empty'));
    renderBrowse();
  }
  function more() { BR.page++; browse(false); }
  function search() { clearTimeout(BR.timer); BR.timer = setTimeout(() => browse(true), 350); }
  function sort(k) { BR.sort = k; $('#csnew').classList.toggle('on', k === 'new'); $('#cspop').classList.toggle('on', k === 'popular'); browse(true); }
  function tab(which) {
    const b = which === 'browse';
    $('.stagebox').classList.toggle('browse', b);
    $('#sttabc').classList.toggle('on', !b); $('#sttabb').classList.toggle('on', b);
    if (!b) { closeDetails(); return draw(); }
    $('#cq').placeholder = T('cat_search_ph');
    const cur = $('#cbase').value;
    $('#cbase').innerHTML = `<option value="">${esc(T('cat_all_bases'))}</option>` + CAT.stages.map(s => `<option value="${esc(s.scene)}">${esc(s.label)}</option>`).join('');
    $('#cbase').value = cur;
    if (BR.stale) browse(true); else renderBrowse();
  }
  function swap(e) {                                // a scenario's new state (after Get): in the list and on screen
    const k = BR.list.findIndex(x => x.id === e.id); if (k < 0) return;
    BR.list[k] = e;
    const old = $(`#cgrid .ccard[data-id="${CSS.escape(e.id)}"]`);
    if (old) { const c = card(e); c.style.animation = 'none'; old.replaceWith(c); drawMap(c.querySelector('canvas'), e.map); }
    if (BR.open === e.id) details(e.id);
  }
  async function get(id, btn) {
    if (btn) btn.disabled = true;
    const r = await api('catalog_get', id);
    if (btn) btn.disabled = false;
    if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts; renderHead(); toast(r.msg); swap(r.entry);
  }
  async function unpublish(id) {
    const e = BR.list.find(x => x.id === id); if (!e) return;
    if (!await ask(T('cat_remove_q', {name: e.name}), T('cat_remove'), T('cancel'))) return;
    const r = await api('catalog_remove', id); if (!r) return; if (r.error) return toast(r.error);
    CAT.layouts = r.layouts; renderHead(); toast(r.msg); closeDetails();
    BR.list = BR.list.filter(x => x.id !== id); BR.total = Math.max(0, BR.total - 1);
    if (!BR.list.length) emptyState(T('cat_empty'));
    renderBrowse();
  }
  async function openLocal(sid) { closeDetails(); tab('create'); await load(sid, true); }
  function details(id) {
    const e = BR.list.find(x => x.id === id); if (!e) return;
    BR.open = id;
    const side = $('#cdside');
    side.innerHTML = `<span class="cpill base">${esc(label(e.base))}</span><h2>${esc(e.name)}</h2>
      <div class="cby">${byLine(e)}</div>${e.based_on ? `<div class="cfrom">${fromLine(e)}</div>` : ''}
      ${e.desc ? `<div class="cddesc">${esc(e.desc)}</div>` : ''}
      <div class="cdfacts">${e.stats ? `<div>${esc(e.stats)}</div>` : ''}
        <div>${esc(T('cat_published_on', {date: day(e.published)}))}${e.updated !== e.published ? ' · ' + esc(T('cat_updated_on', {date: day(e.updated)})) : ''}</div>
        <div>${esc(T('cat_downloads', {n: e.downloads}))}</div></div>
      ${e.state === 'edited' && !e.mine ? `<div class="cdnote">${esc(T('cat_edited_hint'))}</div>` : ''}
      <div class="cdleg">${[['door', COL.door], ['blocked', COL.blocked], ['byway', COL.byway], ['wolf', COL.wolf], ['entrance', COL.entrance], ['gas', COL.gas], ['spawn', COL.spawn]]
        .map(([k, c]) => `<span><i style="background:${c}"></i>${esc(T('stage_l_' + k))}</span>`).join('')}</div>
      <div class="cdbtns">${e.state === 'have' && e.ok !== false ? action(e, false) : ''}
        ${e.state === 'get' || e.state === 'update' || e.ok === false ? action(e, false).replace('btn small', 'btn') : ''}
        ${e.local ? `<button class="btn ghost" data-open>${esc(T('cat_open'))}</button>` : ''}
        ${e.mine ? `<button class="btn ghost danger" data-rm>${esc(T('cat_remove'))}</button>` : ''}
        <button class="btn ghost" data-close>${esc(T('close'))}</button></div>`;
    const g = side.querySelector('[data-get]'); if (g) g.onclick = () => get(e.id, g);
    const o = side.querySelector('[data-open]'); if (o) o.onclick = () => openLocal(e.local);
    const rm = side.querySelector('[data-rm]'); if (rm) rm.onclick = () => unpublish(e.id);
    side.querySelector('[data-close]').onclick = closeDetails;
    $('#cdetail').classList.add('on');
    requestAnimationFrame(() => { drawMap($('#cdcv'), e.map, true); show3d('details'); if (ON3.details) V3.details.reset(); });
  }
  function closeDetails() { BR.open = null; $('#cdetail').classList.remove('on'); }
  const browsing = () => $('.stagebox').classList.contains('browse');

  /* ---------- open / close ---------- */
  async function open() {
    $('#stage').classList.add('on');
    if (CAT) { renderHead(); if (browsing()) tab('browse'); else draw(); return; }
    $('#stload').classList.add('on'); $('#stloadmsg').textContent = T('stage_reading', {pct: 0});
    const r = await api('stage_open');
    if (!r) { $('#stloadmsg').textContent = T('err_no_game'); return; }
    if (r.loading) return;                       // will notify with ui.stageReady
    CAT = r;
    if (!cv) {
      cv = $('#stcv'); ctx = cv.getContext('2d');
      $('#stspawn').onmousedown = ev => { if (ev.button !== 0 || !VIEW) return; ev.preventDefault(); DRAG = {s: -1, at: null, moved: false}; };  // a new starting area
      cv.addEventListener('mousedown', down); cv.addEventListener('contextmenu', ev => ev.preventDefault()); window.addEventListener('mousemove', move); window.addEventListener('mouseup', up);
      window.addEventListener('keydown', key); $('#stname').addEventListener('input', dirty); $('#stdesc').addEventListener('input', dirty); window.addEventListener('resize', () => {
        if (!$('#stage').classList.contains('on')) return;
        if (!browsing()) { draw(); return V3.create && ON3.create && V3.create.draw(); }
        if (BR.open) { const e = BR.list.find(x => x.id === BR.open); if (e) drawMap($('#cdcv'), e.map, true); if (V3.details && ON3.details) V3.details.draw(); }
        $('#cgrid').querySelectorAll('.ccard').forEach(c => drawMap(c.querySelector('canvas'), (BR.list.find(e => e.id === c.dataset.id) || {}).map));
      });
    }
    $('#stload').classList.remove('on');
    renderPalette(); renderHead(); renderSide(); draw();          // nothing open: pick one of yours or an original
  }
  function close() { closeDetails(); $('#stage').classList.remove('on'); }

  Object.assign(window.ui, {
    stageProgress(t) { $('#stloadmsg').textContent = t; },
    stageReady(err) { if (err) { $('#stload').classList.remove('on'); close(); toast(err); } else if ($('#stage').classList.contains('on')) open(); },
  });
  return {open, close, setBase, load, save, saveCopy, view3d, help, rotate, remove, clear, toggle, imp, exp, undo, redo, publish, tab, browse, more, search, sort,
    _state: () => ({LAY, VIEW, SEL}),
    _page: (x, z) => { const r = cv.getBoundingClientRect(); return [r.left + sx(x) / tr.dpr, r.top + sz(z) / tr.dpr]; }};
})();
