// Wersja testowa. Po nowym buildzie: podmień pliki w pliki/ i popraw wersję, datę, rozmiar oraz sumę SHA-256.
const BUILD = { version: '0.1.0', date: '29 grudnia 2026' };
const DOWNLOADS = [
  {
    name: 'Windows', file: 'pliki/MarsColony-Windows.zip', size: '98 MB', type: 'ZIP',
    steps: ['Rozpakuj cały plik ZIP do dowolnego folderu.', 'Uruchom <b>MarsColony.exe</b>.', 'Gdy Windows ostrzeże przed nieznaną aplikacją, wybierz „Więcej informacji”, a potem „Uruchom mimo to”. Gra nie ma jeszcze podpisu cyfrowego.'],
    sha: 'ae7f0f30b0d25763e30b58e0de7181fe264f8f7517545957af2ac682074fc1c2',
  },
  {
    name: 'Linux', file: 'pliki/MarsColony-Linux.tar.gz', size: '107 MB', type: 'TAR.GZ',
    steps: ['Rozpakuj archiwum do dowolnego folderu.', 'Uruchom <b>MarsColony.x86_64</b>.', 'Jeśli plik się nie otwiera, zaznacz w jego właściwościach, że można go uruchamiać jako program.'],
    sha: 'ef9167d36a1d4fc2a619f942bb59f7652f83a6e69be6d8751b27389f25db7e74',
  },
];

const INTRO = [
  'Rok dwa tysiące trzydziesty piąty. Ludzkość od dekad patrzyła w czerwone niebo. Teraz w końcu wyrusza dalej niż kiedykolwiek.',
  'Czworo ochotników. Inżynierowie Ewa Kowalska i Adam Nowicki. Botanik Marek Zieliński. Lekarka Lena Fischer.',
  'Misja ARES-1. Ich zadanie: zbudować pierwszą stałą bazę na Marsie.',
  'Siedem miesięcy w ciasnym statku. Ziemia z każdym dniem maleje, aż zostaje z niej błękitna gwiazda.',
  'Zapasów mają na kilka tygodni. Resztę – tlen, wodę i jedzenie – muszą zdobyć na miejscu.',
  'A za nimi już lecą następni śmiałkowie. Statek ARES-2 z trojgiem astronautów jest w drodze.',
  'Lądowanie. Siedem minut, w których nikt na Ziemi nie może im pomóc.',
  'Tu, na pustej czerwonej równinie, zaczyna się kolonia. Mówi Kontrola Misji. ARES-1 – powodzenia.',
];

const BUILDINGS = [
  ['SolarPanels', 'Panele słoneczne', 'Prąd w dzień. Słabną w burzy i od kurzu.'],
  ['WaterExtractor', 'Ekstraktor wody', 'Wydobywa wodę z lodu w gruncie.'],
  ['OxygenGenerator', 'Generator tlenu', 'Robi tlen z wody, ale zjada dużo energii.'],
  ['Greenhouse', 'Szklarnia', 'Stałe plony, najlepsze pod okiem botanika.'],
  ['WindTurbine', 'Wiatrak', 'Działa w nocy, a w burzy najmocniej.'],
  ['RoverGarage', 'Garaż łazików', 'Łaziki zwożą rudę ze złóż wokół bazy.'],
  ['Workshop', 'Warsztat', 'Zamienia rudę w materiały budowlane.'],
  ['Mine', 'Kopalnia', 'Stoi w kraterze i wysyła rudę torami.'],
  ['ResearchCenter', 'Laboratorium', 'Drukuje części zamienne do napraw.'],
  ['DroneStation', 'Stacja dronów', 'Drony odkrywają złoża i znaleziska.'],
  ['Hotel', 'Hotel Mars', 'Turyści płacą, ale jedzą i oddychają.'],
  ['Dome', 'Kopuła', 'Pod szkłem stają prawdziwe domy.'],
];

const ACTS = [
  ['intro-7', 'Pierwsi', 'Czworo ludzi, rakieta i dwie kapsuły z zapasami. Baza musi stanąć na nogi przed przylotem ARES-2.'],
  ['landing', 'Rozbudowa', 'Kolonia rośnie, a z Ziemi lecą nowi ludzie. Potrzebne są centrum, łóżka i duże lądowisko.'],
  ['core', 'Tajemnice Marsa', 'Drony, wyprawy i laboratoria szukają cennych złóż oraz śladów dawnego życia.'],
  ['spaceport', 'Rachunek', 'Każdy lot kosztuje fortunę, a budżet się kończy. Kolonia musi zacząć na siebie zarabiać.'],
  ['quake', 'Niespokojna planeta', 'Złoża leżą daleko, a wiercenia obudziły coś głęboko pod powierzchnią.'],
  ['children', 'Pod kopułą', 'Szkło mocniejsze niż stal pozwala zbudować na Marsie prawdziwe miasto.'],
];
const $ = id => document.getElementById(id);
// Kto w systemie wyłączył animacje, dostaje spokojną wersję strony
const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
// Woła fn(true/false), gdy element wchodzi na ekran i z niego schodzi
const watch = (el, fn, threshold = 0) => new IntersectionObserver(es => fn(es.at(-1).isIntersecting), { threshold }).observe(el);
const once = (el, fn, threshold) => {
  const io = new IntersectionObserver(es => { if (es.at(-1).isIntersecting) { io.disconnect(); fn(); } }, { threshold });
  io.observe(el);
};

// Listy
$('build').innerHTML = BUILDINGS.map(([f, n, d]) =>
  `<li><img src="img/b-${f}.webp" width="720" height="720" loading="lazy" alt=""><h3>${n}</h3><p>${d}</p></li>`).join('');
$('strip').innerHTML = ACTS.map(([f, n, d]) =>
  `<li><img src="img/${f}.webp" width="960" height="540" loading="lazy" alt=""><h3>${n}</h3><p>${d}</p></li>`).join('');
$('plat').innerHTML = DOWNLOADS.map(d => `<li>
  <h3>${d.name}</h3>
  <p>Wersja ${BUILD.version} z ${BUILD.date}, 64-bit</p>
  <a class="btn" href="${d.file}?v=${d.sha.slice(0, 8)}" download>Pobierz ${d.type}, ${d.size}</a>
  <ol>${d.steps.map(s => `<li>${s}</li>`).join('')}</ol>
  <details><summary>Suma kontrolna SHA-256</summary><code>${d.sha}</code></details>
</li>`).join('');

// Portrety poza pierwszą czwórką (numery plików: 1 Adam, 7 Ewa, 16 Lena, 18 Marek)
$('rest').innerHTML = Array.from({ length: 30 }, (_, i) => i + 1).filter(i => ![1, 7, 16, 18].includes(i))
  .map(i => `<img src="img/p-${i}.webp" width="200" height="200" loading="lazy" alt="">`).join('');

// Intro z lektorem
const voice = new Audio();
let panel = 0, playing = false;
function label() {
  $('pPlay').textContent = playing ? 'Zatrzymaj' : panel === INTRO.length - 1 ? 'Odtwórz od początku' : 'Odtwórz z lektorem';
}
function speak() {
  voice.src = `audio/intro-${panel + 1}.mp3`;
  voice.play().catch(e => { if (e.name !== 'AbortError') { playing = false; label(); } });
}
// Powolny najazd na kadr, za każdym razem w inną stronę
const MOVES = [[-2, -1.5], [2, -1], [0, -2], [-2, 1], [2, 1.5], [1.5, -1.5], [0, 2], [-1.5, 0]];
let zoomAnim;
function zoom() {
  if (calm) return;
  zoomAnim?.cancel();
  const [x, y] = MOVES[panel];
  zoomAnim = $('pImg').animate([{ transform: 'scale(1.01)' }, { transform: `scale(1.13) translate(${x}%,${y}%)` }],
    { duration: 11000, easing: 'ease-out', fill: 'forwards' });
}
// Nowy kadr wchodzi pod stary, a stary znika
function swap(src) {
  if (!calm) {
    const old = $('pImg').cloneNode();
    old.removeAttribute('id');
    old.style.transform = getComputedStyle($('pImg')).transform;
    $('pBox').querySelectorAll('img:not(#pImg)').forEach(x => x.remove());
    $('pBox').append(old);
    old.animate([{ opacity: 1 }, { opacity: 0 }], { duration: 500, fill: 'forwards' }).onfinish = () => old.remove();
  }
  $('pImg').src = src;
}
function show(i) {
  if (i !== panel) swap(`img/intro-${i + 1}.webp`);
  panel = i;
  zoom();
  $('pTxt').textContent = INTRO[i];
  $('pNo').textContent = `Kadr ${i + 1} z ${INTRO.length}`;
  $('pPrev').disabled = i === 0;
  $('pNext').disabled = i === INTRO.length - 1;
  if (i + 1 < INTRO.length) new Image().src = `img/intro-${i + 2}.webp`;
  if (playing) speak();
  label();
}
function start() {
  playing = true;
  show(panel === INTRO.length - 1 ? 0 : panel);
}
function stop() { playing = false; voice.pause(); label(); }
voice.addEventListener('ended', () => panel < INTRO.length - 1 ? show(panel + 1) : stop());
$('pPlay').onclick = () => playing ? stop() : start();
$('pPrev').onclick = () => panel > 0 && show(panel - 1);
$('pNext').onclick = () => panel < INTRO.length - 1 && show(panel + 1);
$('heroPlay').addEventListener('click', () => { if (!playing) start(); });
$('pPrev').disabled = true;

once($('pBox'), () => { if (panel === 0) zoom(); }, .5);

// Decyzja: co zrobić ze statkiem (D1 w grze)
const RESULT = {
  dA: 'Odzyskujesz wszystkie materiały i części. Po statku nie zostaje żaden ślad.',
  dB: 'Tracisz około 40% materiałów. W zamian morale załogi rośnie trochę każdego sola, już do końca gry.',
};
for (const id of ['dA', 'dB']) $(id).onclick = () => {
  for (const x of ['dA', 'dB']) $(x).setAttribute('aria-pressed', x === id);
  $('out').textContent = RESULT[id];
};

// Akty: przewijanie przyciskami i strzałkami
const slide = d => $('strip').scrollBy({ left: d * ($('strip').firstElementChild.offsetWidth + 20), behavior: calm ? 'auto' : 'smooth' });
$('aPrev').onclick = () => slide(-1);
$('aNext').onclick = () => slide(1);
$('strip').addEventListener('keydown', e => {
  const d = { ArrowLeft: -1, ArrowRight: 1 }[e.key];
  if (d) { e.preventDefault(); slide(d); }
});

// Film z gry: ładuje się i gra dopiero na ekranie
const vid = $('vid');
let vidStopped = calm;
function playVid() {
  if (!vid.src) vid.src = innerWidth * devicePixelRatio > 1100 ? 'img/gra.mp4' : 'img/gra-960.mp4';
  vid.play().catch(() => {});
}
vid.onplay = () => { $('vidBtn').textContent = 'Zatrzymaj film'; };
vid.onpause = () => { $('vidBtn').textContent = 'Odtwórz film'; };
$('vidBtn').onclick = () => { vidStopped = !vid.paused; vid.paused ? playVid() : vid.pause(); };
watch(vid, on => { if (!on) vid.pause(); else if (!vidStopped) playVid(); }, .25);

// Powiększanie ekranów z gry
$('shots').addEventListener('click', e => {
  const a = e.target.closest('a');
  if (!a || e.ctrlKey || e.metaKey || e.shiftKey) return;
  e.preventDefault();
  $('zoomImg').src = a.href;
  $('zoomImg').alt = a.firstElementChild.alt;
  $('zoom').showModal();
});
$('zoom').addEventListener('click', e => { if (e.target === $('zoom')) $('zoom').close(); });

// Generator tlenu: przesuwana linia cięcia
function cut(v) {
  $('cut').style.setProperty('--p', `${v}%`);
  $('cutLine').setAttribute('x1', v + 5.93);
  $('cutLine').setAttribute('x2', v - 5.93);
}
let cutAuto = !calm;
$('cutR').value = 49;
cut(49);
$('cutR').addEventListener('input', e => { cutAuto = false; cut(+e.target.value); });
$('cutR').addEventListener('pointerdown', () => { cutAuto = false; });
once($('cut'), () => {
  let t0;
  const step = t => {
    if (!cutAuto) return;
    t0 ??= t;
    const k = Math.min(1, (t - t0) / 2600), v = 49 + Math.sin(k * Math.PI * 2) * 24 * (1 - k * .4);
    cut(v);
    $('cutR').value = v;
    if (k < 1) requestAnimationFrame(step);
  };
  requestAnimationFrame(step);
}, .6);

// Płótno na całym elemencie, w rozdzielczości ekranu (z limitem, żeby nie męczyć telefonów)
function canvasOn(box, max, onFit) {
  const c = document.createElement('canvas');
  c.setAttribute('aria-hidden', 'true');
  box.append(c);
  const fit = () => {
    const w = box.clientWidth, h = box.clientHeight, k = Math.min(devicePixelRatio, max / w);
    c.width = Math.round(w * k); c.height = Math.round(h * k);
    onFit?.();
  };
  fit();
  new ResizeObserver(fit).observe(box);
  return c;
}

// Trzęsienie ziemi: jeden wstrząs i sypiący się pył
if (!calm) once($('shake'), () => {
  const img = $('shake').querySelector('img'), N = 34;
  img.animate(Array.from({ length: N + 1 }, (_, i) => {
    const a = (1 - i / N) ** 1.5, s = i % 2 ? 1 : -1;
    return { transform: `scale(${1 + .045 * Math.min(1, a * 2)}) translate(${s * a * (.5 + Math.random() * .6)}%,${(Math.random() - .5) * a * 2.4}%) rotate(${s * a * .35}deg)` };
  }), { duration: 1900 });
  const c = canvasOn($('shake'), 1400), g = c.getContext('2d');
  const bits = Array.from({ length: 420 }, () => ({
    x: Math.random(), y: -Math.random() * .5, v: .12 + Math.random() * .4, r: Math.random() ** 3 * 5 + 1.2, d: Math.random() * .9, a: .4 + Math.random() * .5,
  }));
  let t0;
  const step = t => {
    t0 ??= t;
    const s = (t - t0) / 1000, k = c.width / 1000;
    g.clearRect(0, 0, c.width, c.height);
    for (const b of bits) {
      const q = s - b.d;
      if (q < 0) continue;
      const y = b.y + b.v * q + .16 * q * q;
      g.globalAlpha = b.a * Math.max(0, Math.min(1, 4.2 - s));
      g.fillStyle = b.r > 2.4 ? '#7a3216' : '#f0b27a';
      g.beginPath();
      g.ellipse((b.x + Math.sin(q * 2 + b.d * 9) * .004) * c.width, y * c.height, b.r * k * .45, b.r * k * .7, b.d, 0, 7);
      g.fill();
    }
    if (s < 4.2) requestAnimationFrame(step); else c.remove();
  };
  requestAnimationFrame(step);
}, .45);

// Pierwszy ekran: astronauci, rakieta i góry przesuwają się z różną prędkością za myszką.
// Głębię podaje hero-depth.webp (im jaśniejszy czerwony, tym bliżej). Bez myszki zostaje zwykły obraz.
async function hero() {
  let wake = () => {};
  const box = $('heroPic'), img = box.querySelector('img'), depth = new Image();
  depth.src = 'img/hero-depth.webp';
  await Promise.all([img.decode(), depth.decode()]);
  const c = canvasOn(box, 2560, () => wake()), gl = c.getContext('webgl', { alpha: false, antialias: false });
  if (!gl) return c.remove();
  const prog = gl.createProgram();
  const add = (type, src) => { const s = gl.createShader(type); gl.shaderSource(s, src); gl.compileShader(s); gl.attachShader(prog, s); };
  add(gl.VERTEX_SHADER, 'attribute vec2 p;varying vec2 v;void main(){v=vec2(p.x+1.,1.-p.y)*.5;gl_Position=vec4(p,0.,1.);}');
  add(gl.FRAGMENT_SHADER, `precision highp float;
varying vec2 v;uniform sampler2D img,dep;uniform vec4 crop;uniform vec2 m;uniform float z;
void main(){
  vec2 u=(crop.xy+v*crop.zw-.5)*z+.5;
  float d=texture2D(dep,u).r;
  d=texture2D(dep,u-m*(d-.3)).r;
  gl_FragColor=vec4(texture2D(img,u-m*(d-.3)).rgb,1.);
}`);
  gl.linkProgram(prog);
  if (!gl.getProgramParameter(prog, gl.LINK_STATUS)) return c.remove();
  gl.useProgram(prog);
  gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
  gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
  const loc = gl.getAttribLocation(prog, 'p');
  gl.enableVertexAttribArray(loc);
  gl.vertexAttribPointer(loc, 2, gl.FLOAT, false, 0, 0);
  const U = n => gl.getUniformLocation(prog, n);
  [img, depth].forEach((src, i) => {
    gl.activeTexture(gl.TEXTURE0 + i);
    gl.bindTexture(gl.TEXTURE_2D, gl.createTexture());
    for (const w of [gl.TEXTURE_WRAP_S, gl.TEXTURE_WRAP_T]) gl.texParameteri(gl.TEXTURE_2D, w, gl.CLAMP_TO_EDGE);
    gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR);
    gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGB, gl.RGB, gl.UNSIGNED_BYTE, src);
  });
  gl.uniform1i(U('img'), 0);
  gl.uniform1i(U('dep'), 1);
  const uCrop = U('crop'), uM = U('m'), uZ = U('z');

  c.addEventListener('webglcontextlost', () => c.remove());
  // px, py: cel (pozycja myszki), mx, my: płynnie dogania cel, z: lekkie zbliżenie, żeby nie było widać brzegów
  let mx = 0, my = 0, px = 0, py = 0, z = 1, moved = false, busy = false;
  const frame = () => {
    mx += (px - mx) * .06;
    my += (py - my) * .06;
    if (moved) z += (.98 - z) * .06;
    // To samo kadrowanie co object-fit: cover
    const W = c.width, H = c.height, ir = img.naturalWidth / img.naturalHeight, r = W / H;
    const cw = Math.min(1, r / ir), ch = Math.min(1, ir / r);
    const [ox, oy] = getComputedStyle(img).objectPosition.split(' ').map(s => parseFloat(s) / 100);
    gl.viewport(0, 0, W, H);
    gl.uniform4f(uCrop, (1 - cw) * ox, (1 - ch) * oy, cw, ch);
    gl.uniform2f(uM, -mx * .014 * cw, -my * .006 * ch);
    gl.uniform1f(uZ, z);
    gl.drawArrays(gl.TRIANGLES, 0, 3);
    // Gdy myszka stoi, nic nie liczymy
    busy = Math.abs(px - mx) + Math.abs(py - my) > .002 || (moved && z > .9801);
    if (busy) requestAnimationFrame(frame);
  };
  wake = () => { if (!busy) { busy = true; requestAnimationFrame(frame); } };
  $('start').addEventListener('pointermove', e => {
    if (e.pointerType !== 'mouse') return;
    px = e.clientX / innerWidth * 2 - 1;
    py = e.clientY / innerHeight * 2 - 1;
    moved = true;
    wake();
  });
  $('start').addEventListener('pointerleave', () => { px = py = 0; wake(); });
  wake();
}
// Startuje przy pierwszym ruchu myszką, więc telefony niczego nie pobierają
if (!calm) $('start').addEventListener('pointermove', function first(e) {
  if (e.pointerType !== 'mouse') return;
  $('start').removeEventListener('pointermove', first);
  hero().catch(() => {});
});

// Zgłoszenia od testerów: formularz wysyła je do n8n (workflow „Mars Colony – zgłoszenia ze strony”).
const REPORT_URL = 'https://eve311-20311.mikrus.cloud/webhook/mars-colony-zgloszenie';
const form = $('report');
if (/Linux/.test(navigator.userAgent) && !/Android/.test(navigator.userAgent)) $('rSystem').value = 'Linux';
function fail(text, field) {
  $('rErr').textContent = text;
  if (field) { field.setAttribute('aria-invalid', 'true'); field.focus(); }
}
form.addEventListener('input', e => { e.target.removeAttribute('aria-invalid'); $('rErr').textContent = ''; });
form.addEventListener('submit', async e => {
  e.preventDefault();
  $('rErr').textContent = '';
  if ($('rOpis').value.trim().length < 10) return fail('Opisz sprawę w co najmniej kilku słowach.', $('rOpis'));
  if (!$('rEmail').checkValidity()) return fail('Ten adres e-mail wygląda na niepełny. Popraw go albo zostaw pole puste.', $('rEmail'));
  $('rSend').disabled = true;
  $('rSend').textContent = 'Wysyłam…';
  try {
    const body = new URLSearchParams(new FormData(form));
    body.set('wersja', BUILD.version);
    const r = await fetch(REPORT_URL, { method: 'POST', body, signal: AbortSignal.timeout(15000) });
    // n8n odpowiada {"ok":true} dopiero po zapisaniu zgłoszenia
    if (!r.ok || !(await r.json()).ok) throw new Error(r.status);
    $('rOpis').value = '';
    $('rMiejsce').value = '';
    form.hidden = true;
    $('rDone').hidden = false;
    $('rDone').focus();
  } catch {
    fail('Nie udało się wysłać zgłoszenia. Twój tekst został w formularzu, spróbuj ponownie za chwilę.');
  }
  $('rSend').disabled = false;
  $('rSend').textContent = 'Wyślij zgłoszenie';
});
$('rAgain').onclick = () => { $('rDone').hidden = true; form.hidden = false; $('rOpis').focus(); };
