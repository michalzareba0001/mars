// Wersja testowa. Po nowym buildzie: podmień pliki w pliki/ i popraw wersję, datę, rozmiar oraz sumę SHA-256.
const BUILD = { version: '0.1.0', date: '29 grudnia 2026' };
const DOWNLOADS = [
  {
    name: 'Windows', file: 'pliki/MarsColony-Windows.zip', size: '98 MB', type: 'ZIP',
    steps: ['Rozpakuj cały plik ZIP do dowolnego folderu.', 'Uruchom <b>MarsColony.exe</b>.', 'Gdy Windows ostrzeże przed nieznaną aplikacją, wybierz „Więcej informacji”, a potem „Uruchom mimo to”. Gra nie ma jeszcze podpisu cyfrowego.'],
    sha: 'f538609f15ec4762855a44e66afc7edbc40e928e80dbbd77509b9035fbd5bfe5',
  },
  {
    name: 'Linux', file: 'pliki/MarsColony-Linux.tar.gz', size: '107 MB', type: 'TAR.GZ',
    steps: ['Rozpakuj archiwum do dowolnego folderu.', 'Uruchom <b>MarsColony.x86_64</b>.', 'Jeśli plik się nie otwiera, zaznacz w jego właściwościach, że można go uruchamiać jako program.'],
    sha: '4e0a29422ba50aabcb3544ce2d1497cfe21584dae8492212f4a1c3518114dd38',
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

// Listy
$('build').innerHTML = BUILDINGS.map(([f, n, d]) =>
  `<li><img src="img/b-${f}.webp" width="720" height="720" loading="lazy" alt=""><h3>${n}</h3><p>${d}</p></li>`).join('');
$('strip').innerHTML = ACTS.map(([f, n, d]) =>
  `<li><img src="img/${f}.webp" width="960" height="540" loading="lazy" alt=""><h3>${n}</h3><p>${d}</p></li>`).join('');
$('plat').innerHTML = DOWNLOADS.map(d => `<li>
  <h3>${d.name}</h3>
  <p>Wersja ${BUILD.version} z ${BUILD.date}, 64-bit</p>
  <a class="btn" href="${d.file}" download>Pobierz ${d.type}, ${d.size}</a>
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
function show(i) {
  panel = i;
  $('pImg').src = `img/intro-${i + 1}.webp`;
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

// Decyzja: gość ponad limit hotelu
const RESULT = {
  dA: 'Dostajesz od razu 60 mln Funduszy. VIP zużywa jednak tyle jedzenia, wody i tlenu, co trzech zwykłych gości.',
  dB: 'W bazie jest spokój, ale miliarder obraża się w mediach. Poparcie Ziemi spada o 3%.',
};
for (const id of ['dA', 'dB']) $(id).onclick = () => {
  for (const x of ['dA', 'dB']) $(x).setAttribute('aria-pressed', x === id);
  $('out').textContent = RESULT[id];
};

// Akty: przewijanie przyciskami i strzałkami
const calm = matchMedia('(prefers-reduced-motion: reduce)').matches;
const slide = d => $('strip').scrollBy({ left: d * ($('strip').firstElementChild.offsetWidth + 20), behavior: calm ? 'auto' : 'smooth' });
$('aPrev').onclick = () => slide(-1);
$('aNext').onclick = () => slide(1);
$('strip').addEventListener('keydown', e => {
  const d = { ArrowLeft: -1, ArrowRight: 1 }[e.key];
  if (d) { e.preventDefault(); slide(d); }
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
