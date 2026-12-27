/** Suit studies for the First Contact cards. No likeness data or external SVG resources.
 * The three colours in each enamel are a rim, a midtone and a shaded edge.
 * Lyla's pearl finish is deliberately provisional. */
const finishes = {
  paul:  ['#76879c', '#263447', '#070c15', '#ff394a', '#ffb9a5'],
  maria: ['#f6eaff', '#9a70df', '#462477', '#e6aaff', '#fff7fe'],
  luke:  ['#b3e5ff', '#317dcb', '#112c71', '#ff6055', '#c6f4ff'],
  luna:  ['#fff1ed', '#ef669d', '#8b205f', '#ff9abf', '#ffefbb'],
  lyla:  ['#ffffff', '#c2d3e3', '#526786', '#82edff', '#efffff'],
} as const;

type Suit = keyof typeof finishes;
const pair = (art: string) => art + `<g transform="translate(128 0) scale(-1 1)">${art}</g>`;

/** Returns decoration only. The containing card owns the name and ability label. */
export function suitArt(id: string): string {
  if (!Object.hasOwn(finishes, id)) return '';
  const suit = id as Suit;
  const [rim, shell, shade, glow, light] = finishes[suit];
  const key = `contact-${suit}-`;
  const ink = '#071421', steel = '#31485e';
  const fill = (name: string) => `url(#${key}${name})`;
  const enamel = fill('paint'), glass = fill('glass'), alloy = fill('metal');
  const path = (d: string, color = enamel, stroke = ink, width = 1.3) =>
    `<path d="${d}" fill="${color}" stroke="${stroke}" stroke-width="${width}"/>`;
  const seam = (d: string, color: string = glow, w = 1.7) => path(d, 'none', color, w);
  const dot = (x: number, y: number, r: number, color: string, border = ink, w = 1) =>
    `<circle cx="${x}" cy="${y}" r="${r}" fill="${color}" stroke="${border}" stroke-width="${w}"/>`;
  const defs = `<defs>
    <linearGradient id="${key}paint" x1="0" y1="0" x2=".8" y2="1">
      <stop stop-color="${rim}"/><stop offset=".18" stop-color="${shell}"/>
      <stop offset=".62" stop-color="${shade}"/><stop offset="1" stop-color="${shell}"/>
    </linearGradient>
    <linearGradient id="${key}metal" x1="0" y1="0" x2=".9" y2=".6">
      <stop stop-color="#dcefff"/><stop offset=".28" stop-color="#7591aa"/>
      <stop offset=".72" stop-color="#263c52"/><stop offset="1" stop-color="#0d2033"/>
    </linearGradient>
    <linearGradient id="${key}glass" x1=".4" y1="0" x2=".6" y2="1">
      <stop stop-color="${rim}"/><stop offset=".16" stop-color="#355a77"/>
      <stop offset=".5" stop-color="#081528"/><stop offset=".87" stop-color="#020916"/>
      <stop offset="1" stop-color="${glow}"/>
    </linearGradient>
    <radialGradient id="${key}halo">
      <stop stop-color="${glow}" stop-opacity=".21"/><stop offset="1" stop-color="${glow}" stop-opacity="0"/>
    </radialGradient>
  </defs>`;

  const heavy = suit === 'paul', healer = suit === 'maria', climber = suit === 'luke';
  const goo = suit === 'luna', scout = suit === 'lyla';
  const small = goo || scout;
  let pack = '', arms = '', face = '', crest = '';
  if (heavy) {
    // Raised shoulder shells, safety striping, articulated load-bearing gloves.
    pack = pair(path('M29 67V32L36 26H42L47 52Z', steel) + seam('M32 40V32L36 29'));
    arms = pair(
      path('M39 48L24 52 20 79 25 89 38 83 42 63Z', steel) +
      path('M16 65L19 46 26 38H40L50 55 36 64 27 68Z') +
      seam('M19 57L22 47 28 42H38', rim, 1.35) +
      seam('M18 61L27 64 42 56', glow, 2.5) +
      path('M20 69L33 70 32 78 19 80Z') +
      path('M12 83L20 78 34 81 34 94 28 109 13 105 10 98Z') +
      seam('M14 100L15 86 21 82', glow, 2.5) +
      seam('M23 86L30 87M22 91L29 92M21 96L27 97', rim, 1.2) +
      path('M15 105L29 108 32 117 25 124 13 119 12 112Z', alloy) +
      seam('M17 111L16 117M21 112L20 119M25 113L24 120', ink, 1.4)
    );
    face = path('M45 25L47 13 54 7 71 6 80 12 83 26 77 39 67 44H60L49 36Z') +
      seam('M48 20L51 13 59 9H69', rim, 1.6) +
      path('M47 21L64 24 81 21 78 31 70 34 58 34 50 31Z', glass) +
      seam('M49 25L59 28H69L79 25', glow, 3.4) +
      seam('M53 26L60 28H68L75 26', light, 1.15) +
      pair(path('M49 30L57 34 60 42 53 38Z', steel) + seam('M51 33L55 36', glow, 1.2)) +
      path('M59 35H69L67 41H61Z', ink);
    crest = path('M54 67L64 60 74 67 71 76 64 81 57 76Z', ink, glow, 1.7) +
      seam('M59 72L64 67 69 72M64 68V75', light, 2.6);
  } else if (healer) {
    const companion = path('M3 44Q6 35 15 36L25 40 21 47Q13 54 7 47Z', enamel, rim, 1) +
      path('M4 43Q7 36 14 39L19 44 12 45Z', glass) + dot(11, 42, 2, light, glow) +
      path('M18 46Q31 40 29 30L19 35 14 39Z', rim) + seam('M11 52L12 55', glow);
    pack = pair(companion +
      path('M31 60Q9 80 24 119L41 103 47 69Z', shade, shell) +
      seam('M26 77Q19 95 25 108', glow, 1.5));
    arms = pair(
      path('M31 54Q27 65 29 81L17 99 24 106 38 88 44 60Z', steel) +
      path('M28 68Q20 53 36 44 47 40 48 54L42 66Z') +
      seam('M28 61Q30 48 40 47', rim, 2) + seam('M30 65L41 62', light) +
      dot(32, 81, 5, shade, rim) + path('M28 84Q17 87 13 103L23 108Q32 99 34 87Z') +
      seam('M28 87Q20 94 18 101', light, 2.2) +
      path('M14 103L21 108 19 116 10 118 8 115Z', alloy)
    );
    face = path('M43 24Q43 5 64 5T85 24L81 36 71 44H57L47 36Z') +
      path('M46 26Q47 13 64 13T82 26Q79 39 64 40T46 26Z', glass, rim) +
      seam('M50 23Q52 17 60 17', '#ffffff', 2) +
      pair(dot(45, 30, 4.5, shell, shade) + dot(45, 30, 2, light, glow)) +
      seam('M56 34Q63 37 72 34', glow, 1.2);
    crest = dot(64, 70, 11, shade, glow, 1.5) +
      path('M61 63H67V67H71V73H67V77H61V73H57V67H61Z', light, 'none');
  } else if (climber) {
    // Four folding grapple arms with separate elbow bearings and opposing grips.
    const brass = '#dba85a';
    pack = pair(
      path('M47 67L20 40 9 43 11 36 24 32 50 54ZM44 70L9 95 14 126 21 123 18 98 48 80Z', brass) +
      path('M20 37L7 19 11 11 25 33Z', alloy) + path('M13 122L6 132 9 143 19 124Z', alloy) +
      seam('M44 59L21 37 11 20M42 75L14 96 18 121', '#fff2b0', 1.5) +
      dot(21, 37, 5.3, brass) + dot(21, 37, 2.4, steel) + dot(14, 96, 4.4, brass) +
      path('M7 21L2 12 8 3 7 12 12 17 17 12 16 6 21 13 13 21Z', brass) +
      path('M8 137L4 147 9 157 10 149 14 144 20 149 22 155 23 146 16 138Z', brass)
    );
    arms = pair(path('M39 52L28 65 27 83 19 109 27 113 37 86 44 69Z', steel) +
      path('M27 64L34 49 42 47 47 56 38 72Z') + seam('M32 62L36 54 42 53', glow, 3) +
      dot(31, 84, 4.5, alloy) +
      path('M26 86L36 91 28 108 19 105Z', '#b93c42') +
      dot(27, 98, 4, glass, light) + seam('M26 98L23 102', light) +
      path('M19 105L27 109 25 119 17 118 14 113Z'));
    face = path('M42 26Q41 5 64 5T86 26L81 40 68 48H60L47 40Z') +
      path('M44 23L53 19 75 19 84 23 78 35 64 40 50 35Z', glass) +
      seam('M46 22L53 18H75L82 22', glow, 2.7) +
      seam('M49 27L58 29 64 33 70 29 79 27', light, 3.1) +
      pair(path('M44 22L40 25 41 34 47 37Z', '#bd3846'));
    crest = path('M53 74L64 59 75 74 68 72 64 79 60 72Z', glow, ink, 2) + seam('M60 69L64 64 68 69', light);
  } else if (goo) {
    pack = pair(
      path('M44 54Q17 44 17 72V91Q19 106 38 98L48 82Z', shade, rim) +
      path('M22 62Q27 56 35 61V91Q30 94 22 90Z', glass, shell) +
      path('M22 72Q25 66 33 70V90H22Z', glow) + dot(26, 76, 2, light, 'none')
    );
    arms = pair(
      path('M40 62L30 74 35 92 33 111H42L48 80Z', steel) +
      path('M23 73Q21 57 36 56T48 75L36 82Q27 83 23 73Z') +
      seam('M27 69Q29 60 36 61', rim, 2.4) +
      path('M24 89Q31 81 41 90L37 107 17 108Z') +
      dot(25, 109, 10.8, alloy, rim) + dot(25, 109, 7, ink, glow, 1.7) + dot(25, 109, 4, glow) +
      path('M20 122Q12 132 20 134Q28 133 20 122Z', glow, rim) + dot(13, 120, 2, light)
    );
    face = dot(64, 31, 26, enamel, rim, 1.3) +
      path('M41 29Q41 12 64 12T87 29Q87 49 64 49T41 29Z', glass, shade) +
      seam('M47 24Q50 17 59 17', '#fff4ed', 3.2) +
      pair(dot(40, 36, 5.4, shell, rim) + dot(40, 36, 2, light, shade)) +
      seam('M55 46Q63 50 73 46', glow, 1.4);
    crest = path('M64 66Q47 86 64 87Q81 86 64 66Z', light, shade) + dot(60, 80, 2, rim, shell);
  } else {
    const scan = seam('M91 111L105 62 124 80Z', '#56bfd9', .9) +
      path('M98 58L120 63 117 85 95 80Z', '#1d506d', glow) +
      path('M102 74L107 69 111 75 115 73 115 78Z', light, 'none') + dot(113, 68, 2.3, light) +
      path('M98 51L120 56 117 76 95 71Z', 'none', light, 1);
    pack = scan +
      path('M17 50L5 38Q22 34 22 48L26 35Q39 35 29 51Z', '#a6effd', steel) +
      dot(22, 51, 7.5, glass, rim) + dot(22, 51, 3.5, glow) +
      seam('M22 61V65M22 69V71', glow);
    arms = pair(path('M36 68Q29 72 31 92L28 112H37L45 82Z', steel) +
      path('M30 78L35 61 44 58 49 71 41 81Z') +
      path('M28 91L40 94 37 114 25 112Z') +
      seam('M29 98L37 100M28 103L36 105', glow, 2) +
      path('M25 111L37 114 35 122 29 125 23 121Z', alloy));
    face = path('M37 28Q36 6 64 6T91 28L85 46 72 54H56L43 46Z') +
      path('M39 26Q45 14 64 14T89 26L85 41Q64 53 43 41Z', glass, steel) +
      seam('M43 27Q63 23 85 27', glow, 2) + dot(74, 32, 8, 'none', glow, 1.7) +
      dot(74, 32, 3.3, light, 'none') + seam('M46 35H58M46 38H54', '#65aed5', 1.1) +
      pair(path('M37 27L33 30 35 41 41 43Z', alloy));
    crest = path('M64 66L74 76 64 86 54 76Z', ink, glow, 1.5) +
      path('M64 71L69 76 64 81 59 76Z', light, 'none');
  }

  // Shorter legs and a lower shoulder line for the youngest two suits.
  const legs = pair(
    path('M42 107L62 111 57 139 55 174 36 175 37 144 36 137Z', ink) +
    path('M41 108L60 113 54 137 40 140 37 132Z') +
    seam('M43 116L41 128 44 134', climber ? glow : rim, 1.6) +
    path('M38 138L48 134 56 140 54 147 42 150 36 145Z', alloy) +
    path('M36 147L48 151 55 147 53 172 33 174Z') +
    seam('M41 153L39 166 46 169', glow, 2.3) +
    path('M35 170L52 173 54 184 48 187H26L27 180Z', alloy) +
    seam('M29 183H48', heavy ? glow : light, 2.4)
  );
  const chest = pair(
    path('M64 42L49 43 33 54 43 82 46 103 40 109 52 118 64 122Z', steel) +
    path('M64 51L50 43 38 49 42 73 63 87Z') +
    seam('M42 51L52 55 59 63', heavy || climber ? glow : light, 2.8) +
    path('M44 78L63 88 62 95 45 88Z') +
    path('M46 91L63 98 63 105 46 100Z') +
    path('M45 102L63 107V116L43 109Z', alloy) +
    seam('M49 105L56 107', glow, 1.7)
  );
  const torsoScale = heavy ? 'translate(-9 0) scale(1.14 1)' : healer ? 'translate(4.48 0) scale(.93 1)' :
    small ? 'translate(0 12) scale(1 .97)' : 'translate(2.56 5) scale(.96 .97)';
  const legScale = small ? 'translate(1.92 26) scale(.97 .86)' : heavy ? 'translate(-6.4 0) scale(1.1 1)' : '';
  return `<svg xmlns="http://www.w3.org/2000/svg" width="100%" height="100%" viewBox="0 0 128 192"
    aria-hidden="true" focusable="false" stroke-linejoin="round" stroke-linecap="round">
    ${defs}
    <ellipse cx="64" cy="92" rx="64" ry="93" fill="${fill('halo')}"/>
    <ellipse cx="64" cy="186" rx="51" ry="4" fill="${ink}" opacity=".66"/>
    ${pack}
    <g transform="${legScale}">${legs}</g>
    <g transform="${torsoScale}">${chest}</g>
    ${arms}${crest}${face}
  </svg>`;
}
