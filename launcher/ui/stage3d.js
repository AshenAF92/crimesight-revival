/* CRIMESIGHT Revival - scenario creator: the 3D preview (a block model you can turn around).
   Drawn from the same room shapes as the flat map (floors, walls raised from their outline, the parts of the floor
   you can't walk on as low blocks) plus doors, furniture, passages, wild dog windows, the front door, gas points and
   starting areas. WebGL with a depth buffer (each pixel shows what is really in front, so nothing flickers as it
   turns); the G / S / W / ? pins go on a 2D layer above it. No 3D library and nothing from the game besides those
   shapes. Drag to turn it, the wheel zooms, a double-click puts the camera back.
     S3D.create(canvas, types) -> {show(map), draw(), reset()}   map: {rooms, edges, spawns, gas} as the flat map's */
window.S3D = (() => {
  const G = 6, WALL = 2.6, BLOCK = 0.9, HALF_FOV = 0.42, NEAR = 0.5, FAR = 1500;
  const C = {floor: [54, 60, 128], floorEnt: [44, 97, 112], block: [40, 44, 104], wall: [150, 156, 225], cap: [214, 218, 255],
    door: [255, 179, 71], blocked: [138, 143, 184], byway: [224, 77, 255], window: [79, 227, 255], wolf: [255, 106, 61],
    entrance: [125, 255, 176], gas: [200, 255, 90], spawn: [255, 255, 255]};
  const LIGHT = (() => { const l = [0.55, 0.83]; const n = Math.hypot(...l); return [l[0] / n, l[1] / n]; })();
  const rot = (lx, lz, yaw) => { const a = yaw * Math.PI / 180, c = Math.cos(a), s = Math.sin(a); return [lx * c + lz * s, -lx * s + lz * c]; };
  const rgb = (c, a = 1) => `rgba(${c[0]},${c[1]},${c[2]},${a})`;

  /* ---------- the model: triangles in the world (x, height, z), each vertex with its colour ---------- */
  function outlineOf(polys) {                  // the edges of a set of polygons that only one of them has
    const seen = new Map(), key = (a, b) => a.map(v => v.toFixed(2)).join() + '|' + b.map(v => v.toFixed(2)).join();
    for (const t of polys) for (let i = 0; i < t.length; i++) { const a = t[i], b = t[(i + 1) % t.length];
      const k = key(a, b), r = key(b, a);
      if (seen.has(r)) seen.delete(r); else seen.set(k, [a, b]);
    }
    return [...seen.values()];
  }
  /* Furniture trimmed to the room's floor: the game's shapes reach a little past the wall line (a few cm, at
     times more), which a wall with no thickness can't hide. Each room type once, in its own coordinates. */
  const TRIMMED = new Map();
  function clip(poly, t) {                     // the part of a convex polygon inside a triangle (Sutherland-Hodgman)
    const area = (t[1][0] - t[0][0]) * (t[2][1] - t[0][1]) - (t[2][0] - t[0][0]) * (t[1][1] - t[0][1]), s = area >= 0 ? 1 : -1;
    for (let k = 0; k < 3 && poly.length; k++) {
      const a = t[k], b = t[(k + 1) % 3], side = p => s * ((b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0]));
      const out = [];
      for (let i = 0; i < poly.length; i++) {
        const p = poly[i], q = poly[(i + 1) % poly.length], sp = side(p), sq = side(q);
        if (sp >= 0) out.push(p);
        if ((sp >= 0) !== (sq >= 0)) { const u = sp / (sp - sq); out.push([p[0] + u * (q[0] - p[0]), p[1] + u * (q[1] - p[1])]); }
      }
      poly = out;
    }
    return poly;
  }
  function trimmed(type, t) {
    if (TRIMMED.has(type)) return TRIMMED.get(type);
    const tris = l => l.map(f => [[f[0], f[1]], [f[2], f[3]], [f[4], f[5]]]);
    const box = q => [Math.min(...q.map(v => v[0])), Math.max(...q.map(v => v[0])), Math.min(...q.map(v => v[1])), Math.max(...q.map(v => v[1]))];
    const floor = tris(t.floor).map(q => ({q, b: box(q)})), out = [];
    for (const blk of tris(t.block)) {
      const b = box(blk);
      for (const f of floor) {
        if (f.b[0] > b[1] || f.b[1] < b[0] || f.b[2] > b[3] || f.b[3] < b[2]) continue;
        const piece = clip(blk, f.q);
        let a = 0; for (let i = 0; i < piece.length; i++) { const p = piece[i], q = piece[(i + 1) % piece.length]; a += p[0] * q[1] - q[0] * p[1]; }
        if (piece.length >= 3 && Math.abs(a) > 1e-4) out.push(piece);
      }
    }
    TRIMMED.set(type, out); return out;
  }
  function onWall(a, b, segs) {                // the edge a-b lies along one of the walls (same line, overlapping)
    for (const [p, q] of segs) {
      const dx = q[0] - p[0], dz = q[1] - p[1], n = Math.hypot(dx, dz); if (n < 1e-6) continue;
      const off = v => Math.abs((v[0] - p[0]) * dz - (v[1] - p[1]) * dx) / n, along = v => ((v[0] - p[0]) * dx + (v[1] - p[1]) * dz) / n;
      if (off(a) > 0.05 || off(b) > 0.05) continue;
      const lo = Math.min(along(a), along(b)), hi = Math.max(along(a), along(b));
      if (hi > 0.02 && lo < n - 0.02) return true;
    }
    return false;
  }
  function build(m, types) {
    const solid = {p: [], c: []}, glass = {p: [], c: []}, lines = {p: [], c: []}, marks = [];
    let x0 = 1e9, x1 = -1e9, z0 = 1e9, z1 = -1e9;
    const fit = [];                              // the rooms' corners, top and bottom: what the camera fits at the start
    const tri = (to, a, b, c, col, alpha = 1) => {
      for (const v of [a, b, c]) { to.p.push(v[0], v[1], v[2]); to.c.push(col[0] / 255, col[1] / 255, col[2] / 255, alpha); }
    };
    const poly = (pts, col, alpha = 1) => { for (let k = 1; k + 1 < pts.length; k++) tri(alpha < 1 ? glass : solid, pts[0], pts[k], pts[k + 1], col, alpha); };
    const lit = (col, k) => col.map(v => Math.min(255, v * k));
    const wallShade = (a, b) => {            // walls facing the light are brighter (both sides: they're thin)
      const nx = b[1] - a[1], nz = a[0] - b[0], n = Math.hypot(nx, nz) || 1;
      return 0.55 + 0.45 * Math.abs((nx * LIGHT[0] + nz * LIGHT[1]) / n);
    };
    const side = (a, b, y0, y1, col, alpha = 1) => poly([[a[0], y0, a[1]], [b[0], y0, b[1]], [b[0], y1, b[1]], [a[0], y1, a[1]]], lit(col, wallShade(a, b)), alpha);
    for (const r of m.rooms) {
      const t = types[r.type]; if (!t) continue;
      const W = (lx, lz) => { const [x, z] = rot(lx, lz, r.yaw); return [r.x + x, r.z + z]; };
      const tri2 = f => [W(f[0], f[1]), W(f[2], f[3]), W(f[4], f[5])];
      for (const f of t.floor) poly(tri2(f).map(([x, z]) => [x, 0, z]), r.entrance ? C.floorEnt : C.floor);
      const blocks = trimmed(r.type, t).map(pc => pc.map(([x, z]) => W(x, z)));   // what you can't walk on: low blocks
      for (const b of blocks) poly(b.map(([x, z]) => [x, BLOCK, z]), lit(C.block, 1.15));
      const wallSegs = t.outline.map(e => [W(e[0], e[1]), W(e[2], e[3])]);
      for (const [a, b] of outlineOf(blocks)) if (!onWall(a, b, wallSegs)) side(a, b, 0, BLOCK, C.block);
      for (const e of t.outline) {             // a wall: its face, and a thin lit cap on top
        const a = W(e[0], e[1]), b = W(e[2], e[3]);
        side(a, b, 0, WALL, C.wall);
        const dx = b[0] - a[0], dz = b[1] - a[1], n = Math.hypot(dx, dz) || 1, ox = -dz / n * .07, oz = dx / n * .07;
        poly([[a[0] - ox, WALL, a[1] - oz], [b[0] - ox, WALL, b[1] - oz], [b[0] + ox, WALL, b[1] + oz], [a[0] + ox, WALL, a[1] + oz]], C.cap);
      }
      for (const x of [G * r.i - 3, G * (r.i + r.w) - 3]) for (const z of [G * r.j - 3, G * (r.j + r.d) - 3]) fit.push([x, 0, z], [x, WALL, z]);
      x0 = Math.min(x0, G * r.i - 3); x1 = Math.max(x1, G * (r.i + r.w) - 3); z0 = Math.min(z0, G * r.j - 3); z1 = Math.max(z1, G * (r.j + r.d) - 3);
    }
    // a doorway's piece: a box across the wall it sits on (vertical edge: it runs along z)
    const corners = (e, len, deep) => {
      const vert = Math.abs(Math.round(e.x)) % G !== 0, hx = vert ? deep / 2 : len / 2, hz = vert ? len / 2 : deep / 2;
      return [[e.x - hx, e.z - hz], [e.x + hx, e.z - hz], [e.x + hx, e.z + hz], [e.x - hx, e.z + hz]];
    };
    const box = (e, len, deep, y0, y1, col, alpha = 1, label) => {
      const c = corners(e, len, deep);
      poly(c.map(([x, z]) => [x, y1, z]), lit(col, 1.15), alpha);
      for (let k = 0; k < 4; k++) side(c[k], c[(k + 1) % 4], y0, y1, col, alpha);
      if (label) marks.push({x: e.x, y: y1 + 0.9, z: e.z, color: col, label});
    };
    const strip = (e, len, deep, col, alpha) => poly(corners(e, len, deep).map(([x, z]) => [x, 0.03, z]), col, alpha);
    for (const e of m.edges) {
      if (e.kind === 'door' || e.kind === 'inner_door') strip(e, e.kind === 'door' ? 2.2 : 1.6, 0.7, C.door, 1);
      else if (e.kind === 'blocked' || e.kind === 'inner_blocked') box(e, e.kind === 'blocked' ? 2.2 : 1.6, 0.7, 0, 1.8, C.blocked);
      else if (e.kind === 'byway') box(e, 2.2, 0.5, 0, 2.3, C.byway, 0.55, '?');
      else if (e.kind === 'window') box(e, 2.0, 0.35, 1.0, 2.0, C.window, 0.8);
      else if (e.kind === 'wolf') box(e, 2.4, 0.45, 0.4, 2.3, C.wolf, 0.85, 'W');
      else if (e.kind === 'entrance') { box(e, 3.4, 0.5, 0, WALL + 0.4, C.entrance, 0.5); strip(e, 3.4, 1.4, C.entrance, 0.9); }
    }
    for (const [i, j] of m.spawns) {           // a starting area: a soft square on the floor with an outline, and its pin
      const q = [[G * i - 2.2, G * j - 2.2], [G * i + 2.2, G * j - 2.2], [G * i + 2.2, G * j + 2.2], [G * i - 2.2, G * j + 2.2]];
      poly(q.map(([x, z]) => [x, 0.02, z]), C.spawn, 0.13);
      for (let k = 0; k < 4; k++) { const a = q[k], b = q[(k + 1) % 4]; lines.p.push(a[0], 0.05, a[1], b[0], 0.05, b[1]); lines.c.push(1, 1, 1, .75, 1, 1, 1, .75); }
      marks.push({x: G * i, y: 1.4, z: G * j, color: C.spawn, label: 'S', stalk: true});
    }
    for (const [x, z] of m.gas) marks.push({x, y: 1.2, z, color: C.gas, label: 'G', stalk: true});
    if (x0 > x1) { x0 = -3; x1 = 3; z0 = -3; z1 = 3; }
    for (let x = x0 - G; x <= x1 + G + .1; x += G) { lines.p.push(x, -0.02, z0 - G, x, -0.02, z1 + G); lines.c.push(.59, .63, 1, .4, .59, .63, 1, .4); }
    for (let z = z0 - G; z <= z1 + G + .1; z += G) { lines.p.push(x0 - G, -0.02, z, x1 + G, -0.02, z); lines.c.push(.59, .63, 1, .4, .59, .63, 1, .4); }
    if (!fit.length) fit.push([x0, 0, z0], [x1, 0, z1]);
    return {solid, glass, lines, marks, fit, box: [x0, x1, z0, z1]};
  }

  /* ---------- the camera ---------- */
  function basis(cam) {
    const cy = Math.cos(cam.yaw), sy = Math.sin(cam.yaw), cp = Math.cos(cam.pitch), sp = Math.sin(cam.pitch);
    const eye = [cam.tx - sy * cp * cam.dist, sp * cam.dist, cam.tz - cy * cp * cam.dist];
    const R = [cy, 0, -sy], F = [sy * cp, -sp, cy * cp], U = [F[1] * R[2] - F[2] * R[1], F[2] * R[0] - F[0] * R[2], F[0] * R[1] - F[1] * R[0]];
    return {eye, R, U, F};
  }
  function projector(cam, W, H) {              // world point -> [screen x, screen y, depth] (null behind the camera)
    const {eye, R, U, F} = basis(cam), f = (H / 2) / Math.tan(HALF_FOV), mx = W / 2, my = H / 2;
    return ([x, y, z]) => {
      const dx = x - eye[0], dy = y - eye[1], dz = z - eye[2], d = dx * F[0] + dy * F[1] + dz * F[2];
      if (d < NEAR) return null;
      return [mx + f * (dx * R[0] + dy * R[1] + dz * R[2]) / d, my - f * (dx * U[0] + dy * U[1] + dz * U[2]) / d, d];
    };
  }

  /* ---------- WebGL ---------- */
  const VS = `attribute vec3 p; attribute vec4 c; uniform vec3 eye, R, U, F; uniform vec2 k; varying vec4 vc;
    void main() { vec3 q = p - eye; float d = dot(q, F);
      gl_Position = vec4(k.x * dot(q, R), k.y * dot(q, U), ${((FAR + NEAR) / (FAR - NEAR)).toFixed(6)} * d - ${(2 * FAR * NEAR / (FAR - NEAR)).toFixed(6)}, d);
      vc = c; }`;
  const FS = `precision mediump float; varying vec4 vc; void main() { gl_FragColor = vc; }`;
  function program(gl) {
    const sh = (type, src) => { const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s); return s; };
    const pr = gl.createProgram();
    gl.attachShader(pr, sh(gl.VERTEX_SHADER, VS)); gl.attachShader(pr, sh(gl.FRAGMENT_SHADER, FS)); gl.linkProgram(pr);
    return gl.getProgramParameter(pr, gl.LINK_STATUS) ? pr : null;
  }

  function create(cv, types) {
    const gl = cv.getContext('webgl', {antialias: true, alpha: true, premultipliedAlpha: false});
    const over = document.createElement('canvas'); over.className = 'v3o'; cv.after(over);   // the pins, above the model
    const ctx = over.getContext('2d');
    const pr = gl && program(gl);
    let scene = null, cam = null, drag = null, bufs = null;
    if (!pr) {                                  // no 3D on this PC (graphics driver): say so instead of a blank view
      const note = document.createElement('div'); note.className = 'v3none'; note.textContent = T('stage_3d_none'); cv.after(note);
    }
    const loc = pr && {p: gl.getAttribLocation(pr, 'p'), c: gl.getAttribLocation(pr, 'c'),
      eye: gl.getUniformLocation(pr, 'eye'), R: gl.getUniformLocation(pr, 'R'), U: gl.getUniformLocation(pr, 'U'),
      F: gl.getUniformLocation(pr, 'F'), k: gl.getUniformLocation(pr, 'k')};
    function upload() {
      if (!pr) return;
      const one = part => {
        const b = {pos: gl.createBuffer(), col: gl.createBuffer(), n: part.p.length / 3};
        gl.bindBuffer(gl.ARRAY_BUFFER, b.pos); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(part.p), gl.STATIC_DRAW);
        gl.bindBuffer(gl.ARRAY_BUFFER, b.col); gl.bufferData(gl.ARRAY_BUFFER, new Float32Array(part.c), gl.STATIC_DRAW);
        return b;
      };
      if (bufs) for (const b of Object.values(bufs)) { gl.deleteBuffer(b.pos); gl.deleteBuffer(b.col); }
      bufs = {solid: one(scene.solid), glass: one(scene.glass), lines: one(scene.lines)};
    }
    function home() {                            // the camera's start: close enough that the whole model just fits
      const [x0, x1, z0, z1] = scene.box, rc = cv.getBoundingClientRect(), W = rc.width || 600, H = rc.height || 400;
      const c = {tx: (x0 + x1) / 2, tz: (z0 + z1) / 2, yaw: -0.5, pitch: 0.72, dist: 20};
      const pts = scene.fit;
      const fits = d => { const P = projector(Object.assign({}, c, {dist: d}), W, H);
        return pts.every(q => { const p = P(q); return p && p[0] > W * .04 && p[0] < W * .96 && p[1] > H * .09 && p[1] < H * .91; }); };
      let lo = 8, hi = 400;
      for (let k = 0; k < 30; k++) { const m = (lo + hi) / 2; if (fits(m)) hi = m; else lo = m; }
      c.dist = hi; return c;
    }
    function show(m) { scene = build(m, types); upload(); if (!cam) cam = home(); draw(); }
    function reset() { if (scene) { cam = home(); draw(); } }
    function draw() {
      const dpr = window.devicePixelRatio || 1, rc = cv.getBoundingClientRect();
      const W = Math.max(40, Math.round(rc.width * dpr)), H = Math.max(40, Math.round(rc.height * dpr));
      for (const c of [cv, over]) if (c.width !== W || c.height !== H) { c.width = W; c.height = H; }
      ctx.clearRect(0, 0, W, H);
      if (!scene || !pr) return;
      // the model
      gl.viewport(0, 0, W, H); gl.clearColor(0.016, 0.02, 0.07, 1);   // solid, like the panel: see-through lines blend right on it
      gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
      gl.useProgram(pr); gl.enable(gl.DEPTH_TEST); gl.depthFunc(gl.LEQUAL);
      const {eye, R, U, F} = basis(cam);
      gl.uniform3fv(loc.eye, eye); gl.uniform3fv(loc.R, R); gl.uniform3fv(loc.U, U); gl.uniform3fv(loc.F, F);
      const t = Math.tan(HALF_FOV); gl.uniform2f(loc.k, H / W / t, 1 / t);
      const run = (b, mode) => {
        if (!b.n) return;
        gl.bindBuffer(gl.ARRAY_BUFFER, b.pos); gl.enableVertexAttribArray(loc.p); gl.vertexAttribPointer(loc.p, 3, gl.FLOAT, false, 0, 0);
        gl.bindBuffer(gl.ARRAY_BUFFER, b.col); gl.enableVertexAttribArray(loc.c); gl.vertexAttribPointer(loc.c, 4, gl.FLOAT, false, 0, 0);
        gl.drawArrays(mode, 0, b.n);
      };
      gl.disable(gl.BLEND); gl.depthMask(true); run(bufs.solid, gl.TRIANGLES);
      gl.enable(gl.BLEND); gl.blendFunc(gl.SRC_ALPHA, gl.ONE_MINUS_SRC_ALPHA);
      gl.depthMask(false); run(bufs.lines, gl.LINES); run(bufs.glass, gl.TRIANGLES); gl.depthMask(true);
      // the pins, nearest last
      const proj = projector(cam, W, H), f = (H / 2) / Math.tan(HALF_FOV);
      const pins = scene.marks.map(mk => ({mk, p: proj([mk.x, mk.y, mk.z]), base: proj([mk.x, 0, mk.z])})).filter(x => x.p).sort((a, b) => b.p[2] - a.p[2]);
      for (const {mk, p, base} of pins) {
        const r = Math.max(5 * dpr, f * 0.55 / p[2]);
        if (mk.stalk && base) { ctx.beginPath(); ctx.moveTo(base[0], base[1]); ctx.lineTo(p[0], p[1]); ctx.strokeStyle = rgb(mk.color, .7); ctx.lineWidth = 1.5 * dpr; ctx.stroke(); }
        ctx.shadowColor = rgb(mk.color, .8); ctx.shadowBlur = 10 * dpr;
        ctx.beginPath(); ctx.arc(p[0], p[1], r, 0, 7); ctx.fillStyle = rgb(mk.color); ctx.fill(); ctx.shadowBlur = 0;
        ctx.fillStyle = mk.color === C.byway || mk.color === C.wolf ? '#fff' : '#07081a';
        ctx.font = `700 ${Math.round(r * 1.2)}px "Segoe UI",sans-serif`; ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
        ctx.fillText(mk.label, p[0], p[1] + .5 * dpr);
      }
    }
    // turning and zooming
    cv.addEventListener('mousedown', ev => { if (ev.button === 0) { drag = {x: ev.clientX, y: ev.clientY}; ev.preventDefault(); } });
    window.addEventListener('mousemove', ev => {
      if (!drag || !cam) return;
      cam.yaw += (ev.clientX - drag.x) * 0.009;
      cam.pitch = Math.min(1.45, Math.max(0.12, cam.pitch + (ev.clientY - drag.y) * 0.007));
      drag = {x: ev.clientX, y: ev.clientY}; draw();
    });
    window.addEventListener('mouseup', () => { drag = null; });
    cv.addEventListener('wheel', ev => {
      if (!cam) return; ev.preventDefault();
      const [x0, x1, z0, z1] = scene.box, size = Math.max(x1 - x0, z1 - z0, 12);
      cam.dist = Math.min(size * 4, Math.max(8, cam.dist * (ev.deltaY > 0 ? 1.12 : 1 / 1.12))); draw();
    }, {passive: false});
    cv.addEventListener('dblclick', reset);
    return {show, draw, reset};
  }
  return {create};
})();
