// A schematic of the fictional town. No coordinates or drive footage are embedded here.
export const contactMap = `
<svg viewBox="0 0 440 288" aria-hidden="true" xmlns="http://www.w3.org/2000/svg">
  <defs>
    <pattern id="blocks" width="51" height="39" patternUnits="userSpaceOnUse" patternTransform="rotate(-12)">
      <rect x="2" y="2" width="30" height="15" rx="2" fill="#28455a"/>
      <rect x="2" y="20" width="30" height="16" rx="2" fill="#1b374c"/>
      <rect x="35" y="2" width="14" height="34" rx="3" fill="#22445b"/>
    </pattern>
    <linearGradient id="coast" x1="0" x2="1" y1="0" y2="1">
      <stop stop-color="#154457"/><stop offset="1" stop-color="#082131"/>
    </linearGradient>
    <g id="shop" stroke="#b6e6e9" fill="#122838" stroke-width="1.6" stroke-linejoin="round">
      <path d="M-9 0v9H9V0M-8-9H8L12-2Q11 4 6 0Q3 4 0 0Q-3 4-6 0Q-11 4-12-2ZM-3 9V4H3V9"/>
    </g>
  </defs>
  <rect width="440" height="288" fill="url(#coast)"/>
  <path d="M-5 0H370Q309 67 342 92T326 148Q265 185 343 227L332 288H0Z" fill="url(#blocks)" stroke="#508395" stroke-width="2"/>
  <path d="M420 0Q348 55 386 100T375 165Q325 209 421 268L440 290V0" fill="#24495a" stroke="#6293a1" stroke-width="2"/>
  <g stroke="#61869a" fill="none" stroke-width="3" opacity=".75">
    <path d="M-6 107L365 30M50 18L103 283M140 12L195 280M238 19L294 278M0 249L329 181Q366 175 372 198T440 241M0 187L325 119"/>
    <path d="M3 139L159 107Q192 100 196 131L228 284M111 21L130 111M35 224L86 213M321 31L298 75L324 126" stroke-width="1.5"/>
  </g>
  <g fill="#1a3749" stroke="#507b90"><circle cx="273" cy="78" r="18"/><circle cx="378" cy="195" r="21"/><circle cx="70" cy="208" r="18"/></g>
  <use href="#shop" x="273" y="78"/><use href="#shop" x="70" y="208"/>
  <path d="M370 197Q370 187 383 184Q384 196 374 200L370 197ZM370 197L365 196L370 191M374 200V205L379 199M369 200L365 204M378 189L375 192" stroke="#bce4e8" stroke-width="1.7" fill="none"/>
  <path d="M208 205L195 145L77 170L62 94" stroke="#112833" fill="none" stroke-width="10" stroke-linejoin="round"/>
  <path class="contact-route" d="M208 205L195 145L77 170L62 94" stroke="#ffd18a" fill="none" stroke-width="4" stroke-linejoin="round" stroke-linecap="round"/>
  <circle cx="208" cy="205" r="20" fill="#0f2736" stroke="#89edeb" stroke-width="2"/>
  <path d="M196 205L208 194L220 205M200 202V214H216V202M207 214V208H211V214" fill="none" stroke="#a9ffff" stroke-width="2"/>
  <circle cx="62" cy="94" r="37" fill="#ffd18a" opacity=".16"/>
  <circle cx="62" cy="94" r="28" fill="#162431" stroke="#ffd18a" stroke-width="2"/>
  <g stroke="#ffd18a" stroke-width="2" fill="none" stroke-linejoin="round">
    <path d="M48 106V94L62 85L76 94V106ZM58 106V98H66V106M62 85V76L71 79L62 81M52 96V101M72 96V101"/>
  </g>
  <g font-family="system-ui,sans-serif" font-weight="700">
    <rect width="137" height="47" x="93" y="68" rx="5" fill="#081927"/>
    <text x="105" y="85" fill="#ffd18a" font-size="11" letter-spacing="1">CLOSEST SIGNAL</text>
    <text x="105" y="105" fill="#fff" font-size="18">Preschool</text>
    <rect width="65" height="25" x="232" y="193" fill="#081927" rx="4"/>
    <text x="244" y="210" fill="#acfcfa" font-size="14">Home</text>
    <rect width="440" height="35" fill="#071420" y="253"/>
    <text x="20" y="275" font-size="12" letter-spacing="2" fill="#a1d5e1">NEXT</text>
    <text x="82" y="276" font-size="16" fill="#fff">Space Blocks</text>
    <path d="M383 270L393 270L398 263L404 278L410 270H423" stroke="#ffd18a" stroke-width="2" fill="none"/>
  </g>
</svg>`;
