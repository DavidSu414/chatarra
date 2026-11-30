/* Chatarra — página del juego */
(() => {
  const $ = (s, r = document) => r.querySelector(s);
  const reduce = matchMedia('(prefers-reduced-motion: reduce)').matches;

  /* ------------------------------------------------------------ datos */
  const LEVELS = [
    { n: 1, name: 'Basurero de chatarra', short: 'Basurero', img: 'n1', boss: 'Compactador',
      desc: 'Montañas de desechos, grúas y prensas bajo una luna rosada. El nivel de aprendizaje: saltar fosos, disparar y recoger la primera arma especial.',
      chips: ['165 u de largo', '15 enemigos', 'Ratas y drones', 'Jefe: Compactador'] },
    { n: 2, name: 'Ciudad en ruinas', short: 'Ciudad', img: 'n2', boss: 'Araña Grúa',
      desc: 'Avenidas derrumbadas, edificios caídos y un puente roto bajo la noche azul. Aquí aparece el Mecha-Carrito, el vehículo blindado de R-07.',
      chips: ['180 u', '18 enemigos', 'Soldados y torretas', 'Mecha-Carrito', 'Jefe: Araña Grúa'] },
    { n: 3, name: 'Selva tóxica', short: 'Selva', img: 'n3', boss: 'Serpiente Taladro',
      desc: 'Vegetación mutante y niebla verde. Los insectos robot se esconden bajo tierra y los androides lanzallamas queman todo a su paso.',
      chips: ['195 u', '21 enemigos', 'Insectos y lanzallamas', 'Jefe: Serpiente Taladro'] },
    { n: 4, name: 'Base aérea', short: 'Base aérea', img: 'n4', boss: 'Halcón de Acero',
      desc: 'Pistas, hangares y torres de control. Bombarderos cruzan el cielo y los robots con escudo bloquean los disparos de frente.',
      chips: ['210 u', '24 enemigos', 'Bombarderos y escudos', 'Mecha-Carrito', 'Jefe: Halcón de Acero'] },
    { n: 5, name: 'Núcleo de NEXUS', short: 'Núcleo', img: 'n5', boss: 'NEXUS',
      desc: 'El interior de la IA: columnas de circuitos y luz violeta. Androides élite y copias oscuras de R-07 custodian a NEXUS y sus tres fases.',
      chips: ['225 u', '27 enemigos', 'Élite y copias oscuras', 'Jefe final: NEXUS'] },
  ];
  const BOSSES = [
    ['compactador', 'Compactador', 'Camión prensa: embiste, lanza chatarra en arco y crea ondas de choque.', 500, 1],
    ['arana', 'Araña Grúa', 'Barre con su gancho, hace caer escombros y llama soldados.', 800, 2],
    ['serpiente', 'Serpiente Taladro', 'Se entierra, emerge bajo tus pies y escupe ácido.', 1100, 3],
    ['halcon', 'Halcón de Acero', 'Ametralla en pasadas, lanza misiles y suelta bombas.', 1500, 4],
    ['nexus', 'NEXUS', 'Tres fases: ondas, rayo del núcleo y lluvia de escombros.', 2500, 5],
  ];
  const WEAPONS = [
    ['arma_canon', 'Cañón de brazo', '10 de daño · munición infinita'],
    ['arma_metralleta', 'Metralleta de tuercas', 'Ráfaga muy rápida · 200 balas'],
    ['arma_escopeta', 'Escopeta de vapor', '5 perdigones en abanico · 30'],
    ['arma_laser', 'Láser', 'Atraviesa enemigos · 60'],
    ['arma_lanzacohetes', 'Lanzacohetes imán', 'Teledirigido y explosivo · 12'],
  ];
  const ENEMIES = [
    ['rata_0', 'Rata mecánica', '10 de vida'], ['dron_0', 'Dron recolector', '20 de vida'],
    ['soldado_0', 'Soldado androide', '30 de vida'], ['torreta_0', 'Torreta', '50 de vida'],
    ['insecto_0', 'Insecto robot', '20 de vida'], ['lanzallamas_0', 'Lanzallamas', '50 de vida'],
    ['bombardero_0', 'Bombardero', '40 de vida'], ['escudo_0', 'Robot con escudo', '70 de vida'],
    ['elite_0', 'Androide élite', '90 de vida'], ['copia_run_0', 'Copia oscura', '120 de vida'],
  ];
  const GALLERY = ['menu', 'dificultad', 'mapa', 'carga', 'n1', 'n2', 'n3', 'n4', 'n5', 'vehiculo', 'compactador', 'arana', 'serpiente', 'halcon', 'nexus', 'pausa', 'opciones', 'victoria', 'gameover', 'creditos'];

  /* ------------------------------------------------------------ nav */
  const nav = $('#nav');
  const onScroll = () => nav.classList.toggle('solid', scrollY > 60);
  addEventListener('scroll', onScroll, { passive: true }); onScroll();
  document.querySelectorAll('.nav-links a').forEach(a => a.addEventListener('click', () => document.body.classList.remove('menu-open')));

  /* ------------------------------------------------------------ HERO */
  const layers = [...document.querySelectorAll('.layer')];
  const ground = $('#ground'), actors = $('#actors'), r07 = $('#r07'), flash = $('#flash');
  const fade = $('#fade'), sector = $('#sector');
  let lvl = 0, x = 0, mx = 0, my = 0, tmx = 0, tmy = 0;
  const bullets = [], enemies = [];

  // precarga de fondos
  LEVELS.forEach(L => ['cielo', 'lejos', 'medio', 'cerca'].forEach(k => { const i = new Image(); i.src = `assets/bg/nivel${L.n}_${k}.webp`; }));
  function setWorld(i) {
    const n = LEVELS[i].n;
    layers.forEach(l => l.style.backgroundImage = `url(assets/bg/nivel${n}_${l.dataset.l}.webp)`);
    ground.style.backgroundImage = `url(assets/bg/nivel${n}_suelo.png)`;
    sector.textContent = `Sector ${n} · ${LEVELS[i].name}`;
  }
  setWorld(0);
  if (!reduce) setInterval(() => {
    fade.classList.add('on');
    setTimeout(() => { lvl = (lvl + 1) % LEVELS.length; setWorld(lvl); enemies.splice(0).forEach(e => e.el.remove()); fade.classList.remove('on'); }, 650);
  }, 9000);

  addEventListener('mousemove', e => { tmx = e.clientX / innerWidth - .5; tmy = e.clientY / innerHeight - .5; });

  function shoot() {
    const rr = r07.getBoundingClientRect(), ar = actors.getBoundingClientRect();
    const b = document.createElement('div'); b.className = 'bullet';
    const bx = rr.left - ar.left + rr.width * .92, by = rr.top - ar.top + rr.height * .52;
    b.style.left = bx + 'px'; b.style.top = by + 'px';
    actors.appendChild(b); bullets.push({ el: b, x: bx, y: by });
    flash.classList.remove('on'); void flash.offsetWidth; flash.classList.add('on');
  }
  function spawn() {
    const kind = (lvl === 3 || Math.random() < .3) ? 'bombardero' : 'dron';
    const e = document.createElement('div'); e.className = 'enemy';
    e.style.backgroundImage = `url(assets/sprites/${kind}.png)`;
    actors.appendChild(e);
    const rr = r07.getBoundingClientRect(), ar = actors.getBoundingClientRect();
    const muzzle = rr.top - ar.top + rr.height * .52, ew = e.offsetWidth || 90;
    enemies.push({ el: e, x: actors.clientWidth + 60, base: muzzle - ew / 2 - 70 - Math.random() * 40, t: Math.random() * 6, hp: 3, v: 2 + Math.random() * 1.5 });
  }
  function boom(px, py) {
    const b = document.createElement('div'); b.className = 'boom';
    b.style.left = px + 'px'; b.style.top = py + 'px';
    actors.appendChild(b); setTimeout(() => b.remove(), 520);
    burst(px, py, 26);
  }

  // chispas
  const cv = $('#sparks'), cx = cv.getContext('2d');
  const parts = [];
  function sizeCanvas() { cv.width = innerWidth * devicePixelRatio; cv.height = innerHeight * devicePixelRatio; }
  sizeCanvas(); addEventListener('resize', sizeCanvas);
  function burst(px, py, n) {
    for (let i = 0; i < n; i++) { const a = Math.random() * Math.PI * 2, s = 2 + Math.random() * 6; parts.push({ x: px, y: py, vx: Math.cos(a) * s, vy: Math.sin(a) * s - 2, life: 1, g: .25, c: Math.random() < .5 ? '#ffd23a' : '#ff7a2e', r: 2 + Math.random() * 2 }); }
  }
  for (let i = 0; i < 40; i++) parts.push({ x: Math.random() * innerWidth, y: Math.random() * innerHeight, vx: -.3 - Math.random() * .5, vy: -.2 - Math.random() * .4, life: 9e9, g: 0, c: '#b89cff', r: 1 + Math.random() * 1.6, amb: 1 });

  let last = performance.now(), shotT = 0, burstN = 0, spawnT = 1.2, jumpT = 3;
  function frame(now) {
    const dt = Math.min(.05, (now - last) / 1000); last = now;
    x += dt * 260;
    mx += (tmx - mx) * .06; my += (tmy - my) * .06;
    layers.forEach(l => {
      const s = +l.dataset.speed;
      if (l.dataset.l !== 'cielo') l.style.backgroundPositionX = (-x * s) + 'px';
      l.style.transform = `translate(${-mx * 60 * (s + .05)}px, ${-my * 30 * (s + .05)}px)`;
    });
    ground.style.backgroundPositionX = (-x) + 'px';

    // disparos en ráfagas
    shotT -= dt;
    if (shotT <= 0) { shoot(); burstN++; shotT = burstN % 4 === 0 ? .7 : .13; }
    spawnT -= dt; if (spawnT <= 0 && enemies.length < 3) { spawn(); spawnT = 1.4 + Math.random() * 1.6; }
    jumpT -= dt; if (jumpT <= 0) { r07.classList.remove('jump'); void r07.offsetWidth; r07.classList.add('jump'); jumpT = 4 + Math.random() * 3; }

    const W = actors.clientWidth;
    for (let i = bullets.length - 1; i >= 0; i--) {
      const b = bullets[i]; b.x += dt * 1400; b.el.style.left = b.x + 'px';
      let hit = false;
      for (const e of enemies) {
        const ew = e.el.offsetWidth;
        if (b.x > e.x && b.x < e.x + ew && Math.abs(b.y - (e.y + ew / 2)) < ew * .45) {
          e.hp--; hit = true; e.el.classList.add('hit'); setTimeout(() => e.el.classList.remove('hit'), 60);
          burst(b.x, b.y, 5);
          break;
        }
      }
      if (hit || b.x > W + 40) { b.el.remove(); bullets.splice(i, 1); }
    }
    for (let i = enemies.length - 1; i >= 0; i--) {
      const e = enemies[i]; e.t += dt; e.x -= dt * 60 * e.v;
      e.y = e.base + Math.sin(e.t * 1.6) * 75;
      e.el.style.transform = `translate(${e.x}px, ${e.y}px)`;
      if (e.hp <= 0) { const w = e.el.offsetWidth; boom(e.x + w / 2, e.y + w / 2); e.el.remove(); enemies.splice(i, 1); }
      else if (e.x < -150) { e.el.remove(); enemies.splice(i, 1); }
    }

    cx.setTransform(devicePixelRatio, 0, 0, devicePixelRatio, 0, 0);
    cx.clearRect(0, 0, innerWidth, innerHeight);
    for (let i = parts.length - 1; i >= 0; i--) {
      const p = parts[i]; p.x += p.vx; p.y += p.vy; p.vy += p.g;
      if (p.amb) { if (p.x < -5) p.x = innerWidth + 5; if (p.y < -5) p.y = innerHeight + 5; cx.globalAlpha = .5; }
      else { p.life -= dt * 1.6; if (p.life <= 0) { parts.splice(i, 1); continue; } cx.globalAlpha = p.life; }
      cx.fillStyle = p.c; cx.beginPath(); cx.arc(p.x, p.y, p.r, 0, 7); cx.fill();
    }
    cx.globalAlpha = 1;
    if (heroVisible) requestAnimationFrame(frame); else running = false;
  }
  let heroVisible = true, running = false;
  const start = () => { if (!running && !reduce) { running = true; last = performance.now(); requestAnimationFrame(frame); } };
  new IntersectionObserver(([en]) => { heroVisible = en.isIntersecting; if (heroVisible) start(); }).observe($('.hero'));
  start();


  // texto escrito
  const phrases = ['R-07, el último robot libre, contra la IA que recicla robots.', 'Corre. Dispara. Rescata. Sobrevive.', '5 sectores · 5 jefes · 1 protocolo de libertad.', 'Juégalo gratis en tu navegador.'];
  const tag = $('#tag'); let pi = 0, ci = 0, del = false;
  (function type() {
    const p = phrases[pi];
    tag.textContent = p.slice(0, ci);
    if (!del && ci < p.length) { ci++; setTimeout(type, 38); }
    else if (!del) { del = true; setTimeout(type, 2200); }
    else if (ci > 0) { ci--; setTimeout(type, 16); }
    else { del = false; pi = (pi + 1) % phrases.length; setTimeout(type, 300); }
  })();

  /* ------------------------------------------------------------ trailer */
  // El trailer va en 5 partes (<3,5 MB cada una); se unen al acercarse a la sección.
  const vbox = $('#videoBox'), video = $('#trailerVideo'), VPARTS = 5;
  let vLoaded = false;
  async function loadTrailer() {
    if (vLoaded) return; vLoaded = true;
    try {
      const bufs = await Promise.all(Array.from({ length: VPARTS }, (_, i) =>
        fetch(`video/trailer.mp4.part${i + 1}`).then(r => { if (!r.ok) throw new Error(r.status); return r.arrayBuffer(); })));
      video.src = URL.createObjectURL(new Blob(bufs, { type: 'video/mp4' }));
    } catch (e) { vbox.classList.add('missing'); }
  }
  new IntersectionObserver(([en], o) => { if (en.isIntersecting) { loadTrailer(); o.disconnect(); } }, { rootMargin: '600px' }).observe(vbox);
  video.addEventListener('play', loadTrailer);

  /* ------------------------------------------------------------ juego */
  const gameBox = $('#gameBox'), closeBtn = $('#closeBtn');
  const coverHTML = $('#gameCover').outerHTML;
  function closeGame() {
    const f = gameBox.querySelector('iframe'); if (f) { f.src = 'about:blank'; f.remove(); }
    if (document.fullscreenElement) document.exitFullscreen().catch(() => {});
    if (!$('#gameCover')) { gameBox.insertAdjacentHTML('beforeend', coverHTML); $('#playBtn').addEventListener('click', startGame); }
    closeBtn.hidden = true;
  }
  closeBtn.addEventListener('click', closeGame);
  async function startGame() {
    let ok = true;
    try { ok = (await fetch('game/index.html', { method: 'HEAD', cache: 'no-store' })).ok; } catch (e) { ok = location.protocol === 'file:'; }
    if (!ok) { $('#gameMissing').hidden = false; return; }
    const f = document.createElement('iframe');
    f.src = 'game/index.html'; f.title = 'Chatarra: El último protocolo';
    f.allow = 'fullscreen; autoplay; gamepad'; f.allowFullscreen = true;
    $('#gameCover').remove(); gameBox.appendChild(f); closeBtn.hidden = false;
    f.addEventListener('load', () => f.focus());
  }
  $('#playBtn').addEventListener('click', startGame);
  $('#fsBtn').addEventListener('click', () => {
    if (document.fullscreenElement) document.exitFullscreen(); else gameBox.requestFullscreen?.();
    const f = gameBox.querySelector('iframe'); if (f) setTimeout(() => f.focus(), 200);
  });
  // que la página no haga scroll con espacio/flechas mientras se juega
  addEventListener('keydown', e => {
    if (document.activeElement && document.activeElement.tagName === 'IFRAME' && [' ', 'ArrowUp', 'ArrowDown'].includes(e.key)) e.preventDefault();
  });

  /* ------------------------------------------------------------ niveles */
  const tabs = $('#lvlTabs');
  function showLevel(i) {
    const L = LEVELS[i];
    tabs.querySelectorAll('button').forEach((b, j) => b.classList.toggle('on', i === j));
    const img = $('#lvlImg'); img.style.opacity = 0;
    setTimeout(() => { img.src = `assets/shots/${L.img}.webp`; img.alt = L.name; img.style.opacity = 1; }, 150);
    $('#lvlNum').textContent = `Nivel ${L.n}`;
    $('#lvlName').textContent = L.name;
    $('#lvlDesc').textContent = L.desc;
    $('#lvlChips').innerHTML = L.chips.map(c => `<span>${c}</span>`).join('');
  }
  LEVELS.forEach((L, i) => {
    const b = document.createElement('button');
    b.innerHTML = `<span>Nivel ${L.n}</span>${L.short}`;
    b.onclick = () => showLevel(i); tabs.appendChild(b);
  });
  showLevel(0);

  /* ------------------------------------------------------------ jefes, armas, enemigos, galería */
  $('#bosses').innerHTML = BOSSES.map(([f, n, d, hp, lv]) => `
    <div class="boss reveal" data-shot="${f}">
      <div class="bimg"><img src="assets/img/${f}_0.png" alt="${n}" loading="lazy"></div>
      <div class="binfo"><h4>${n}</h4><p>${d}</p><div class="hpbar"><i style="width:${hp / 25}%"></i></div><small>${hp} HP · Nivel ${lv}</small></div>
    </div>`).join('');
  $('#weapons').innerHTML = WEAPONS.map(([f, n, d]) => `<div class="weapon reveal"><img src="assets/img/${f}.png" alt="" loading="lazy"><h4>${n}</h4><p>${d}</p></div>`).join('');
  $('#enemies').innerHTML = ENEMIES.map(([f, n, d]) => `<div class="enemy-card reveal"><img src="assets/img/${f}.png" alt="" loading="lazy"><b>${n}</b><span>${d}</span></div>`).join('');
  $('#gallery').innerHTML = GALLERY.map(g => `<img class="reveal" src="assets/shots/${g}.webp" alt="Captura: ${g}" loading="lazy">`).join('');

  const lb = $('#lightbox');
  document.addEventListener('click', e => {
    const g = e.target.closest('.gallery img'); const bo = e.target.closest('.boss');
    if (g) { lb.querySelector('img').src = g.src; lb.classList.add('on'); }
    else if (bo) { lb.querySelector('img').src = `assets/shots/${bo.dataset.shot}.webp`; lb.classList.add('on'); }
  });
  addEventListener('keydown', e => { if (e.key === 'Escape') lb.classList.remove('on'); });

  /* ------------------------------------------------------------ aparición al hacer scroll */
  document.querySelectorAll('.title, .lead, .split > *, .lvl, .video-box, .game-box, .controls > div, .report > *').forEach(el => el.classList.add('reveal'));
  const io = new IntersectionObserver(es => es.forEach(en => { if (en.isIntersecting) { const t = en.target; t.classList.add('in'); io.unobserve(t); setTimeout(() => { t.style.transitionDelay = ''; }, 1000); } }), { threshold: .12 });
  document.querySelectorAll('.reveal').forEach((el, i) => { el.style.transitionDelay = (i % 5) * 60 + 'ms'; io.observe(el); });
})();
