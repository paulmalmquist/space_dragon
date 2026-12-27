# Create the private, portable review only after the native rehearsal succeeds.
# No remote resources, logs, device names, input paths or user saves go into it.
[CmdletBinding()]
param(
  [Parameter(Mandatory)][string]$Evidence,
  [Parameter(Mandatory)][string]$UnityVersion
)
$ErrorActionPreference = 'Stop'
$Evidence = (Resolve-Path -LiteralPath $Evidence).Path
$reportFile = Join-Path $Evidence 'journey.json'
$report = Get-Content -LiteralPath $reportFile -Raw -Encoding UTF8 | ConvertFrom-Json
if ($report.success -isnot [bool] -or -not $report.success -or [int]$report.ticks -le 0 -or
    [double]$report.parkedDistance -lt 1000 -or [double]::IsNaN($report.parkedDistance) -or
    [double]::IsInfinity($report.parkedDistance) -or $report.visited -isnot [array] -or
    $report.visited.Count -ne 3 -or ($report.visited -join ',') -cne 'home,leg-1,leg-2') {
  throw "The native journey report lacks a successful drive through both checkpoints. Inspect $Evidence."
}
$guid = [guid]::Empty
if ($report.unityVersion -cne $UnityVersion -or -not [guid]::TryParse($report.buildGuid, [ref]$guid) -or $guid -eq [guid]::Empty) {
  throw "Missing build ID or mismatched Unity version in $reportFile."
}

# Each row is the original PNG stem, scene name, control cue and visual check.
$shots = @(
  @('hall', 'Downstairs hall', 'Hold W to walk', 'Check the view through the front door and the light on the floor.'),
  @('threshold', 'Front door', 'Space or F to open', 'Is there enough room to walk past the swinging door?'),
  @('driveway', 'Driveway', 'Hold W to approach', 'Check the van, tire shadows and the edge of the path.'),
  @('boarding', 'Driver door', 'Space or F to board', 'Check the open door, wheel, dark screens and bottle before the driver sits down.'),
  @('road', 'On the road', 'At the stop sign, release W and press it again', 'Check the lit speed display and mirror. The dash toy should clear the road view.'),
  @('neighborhood', 'Neighborhood', 'Hold W to follow the route', 'Do the homes, people and passing cars feel grounded?'),
  @('approach', 'Home Depot approach', 'S to brake', 'Can you recognize the store before the prompt appears?'),
  @('turn-in', 'Store driveway', 'Drag to look around', 'Check the curb cut and the continuous view from Jog into the parking lot.'),
  @('parking', 'Parking bay', 'F to park when stopped', 'Check the approach angle and clearance beside the van.'),
  @('crossing', 'Pedestrian crossing', 'W to cross the lot', 'Can you find the garden entrance from the parking space?'),
  @('nursery', 'Garden center', 'Space to follow the signal', 'Look for shade, plant tables and a clear path into the covered aisle.'),
  @('aisle', 'Aisle 55', 'Space or F to collect', 'Does the fragment stand out above the yellow gravel bags?'),
  @('recovered', 'Piece recovered', 'Wait a second, then press Space or F to turn back', 'Has the fragment left the shelf? Look for the confirmation.'),
  @('exit', 'Garden exit', 'W / S to walk or Space / F for assist', 'Is the parked van visible from the nursery? Look for a clear route through the lot.'),
  @('reboarding', 'Getting back in', 'Space or F at the van to climb in', 'Check the clearance between the camera and the open door.'),
  @('lot-exit', 'Leaving the bay', 'Drag to look around', 'Check parked car clearance and the turn back to Jog Road.'),
  @('returned', 'Back in the van', 'Q and E to look around', 'Compare this view with the store approach. The van should be back in place.')
)

$seen = @{}
$dimensions = ''
$cards = New-Object System.Text.StringBuilder
$invariant = [Globalization.CultureInfo]::InvariantCulture
$build = $guid.ToString('N')
$version = [Net.WebUtility]::HtmlEncode($UnityVersion)
$distance = ([double]$report.parkedDistance).ToString('N1',$invariant)
$ticks = ([int]$report.ticks).ToString('N0',$invariant)
$stamp = (Get-Item -LiteralPath $reportFile).LastWriteTimeUtc.ToString('dd MMM yyyy  HH:mm',$invariant)
$count = $shots.Count

function Read-PngDimension([byte[]]$Data, [int]$Offset) {
  [Net.IPAddress]::NetworkToHostOrder([BitConverter]::ToInt32($Data,$Offset))
}
for ($i=0; $i -lt $shots.Count; $i++) {
  $stem,$label,$control,$focus = $shots[$i]
  $file = Join-Path $Evidence "$stem.png"
  $bytes = [IO.File]::ReadAllBytes($file)
  if ($bytes.Length -lt 1024 -or
      [BitConverter]::ToString($bytes,0,16) -ne '89-50-4E-47-0D-0A-1A-0A-00-00-00-0D-49-48-44-52' -or
      [BitConverter]::ToString($bytes,($bytes.Length-12),12) -ne '00-00-00-00-49-45-4E-44-AE-42-60-82') {
    throw "The player produced an invalid screenshot at $file."
  }
  $width = Read-PngDimension $bytes 16
  $height = Read-PngDimension $bytes 20
  if ($width -le 0 -or $height -le 0 -or ($dimensions -and $dimensions -ne "$width x $height")) {
    throw "Invalid or inconsistent capture dimensions at $file."
  }
  $dimensions = "$width x $height"
  $hash = (Get-FileHash -LiteralPath $file -Algorithm SHA256).Hash
  # The parked return view can legitimately be identical to the approach.
  if ($seen.ContainsKey($hash) -and -not ($stem -eq 'returned' -and $seen[$hash] -eq 'approach')) {
    throw "Repeated images for $($seen[$hash]) and $stem. Review $Evidence."
  }
  $seen[$hash] = $stem
  $number = ($i+1).ToString('D2')
  $caption = [Net.WebUtility]::HtmlEncode($label)
  $keys = [Net.WebUtility]::HtmlEncode($control)
  $prompt = [Net.WebUtility]::HtmlEncode($focus)
  $image = [Convert]::ToBase64String($bytes)
  [void]$cards.AppendLine(@"
<button class="shot" type="button" data-id="$stem" data-cue="$keys" data-focus="$prompt" aria-label="Enlarge $caption">
  <img alt="$caption" src="data:image/png;base64,$image" width="$width" height="$height">
  <span><small>$number</small>$caption</span>
</button>
"@)
}

# Only the whitelisted metrics above and fixed editorial strings reach the HTML.
# Single-quoted here-strings leave client-side JavaScript untouched by PowerShell.
$start = @'
<!doctype html>
<html lang="en"><head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; img-src data:; style-src 'unsafe-inline'; script-src 'unsafe-inline'; base-uri 'none'; form-action 'none'">
<title>Home to Home Depot | Space Dragon</title>
<style>
*{box-sizing:border-box}
:root{color-scheme:dark;--ink:#f4f5f1;--dim:#a3b1bb;--mint:#87e3c7;--line:#293944}
body{margin:0;color:var(--ink);background:#0c131b;font:15px/1.5 "Segoe UI",system-ui,sans-serif}
body:has(dialog[open]){overflow:hidden}
main{margin:auto;width:min(1540px,94%)}
header,footer,.intro,.metrics,.controls,.top,.tally{display:flex;align-items:center;gap:18px;flex-wrap:wrap}
header,footer,.intro,.top{justify-content:space-between}
header,footer{padding:16px 0;color:var(--dim);font-size:13px}
header{border-bottom:1px solid var(--line)}
footer{border-top:1px solid var(--line);margin-top:24px;align-items:baseline}
.brand,small,.index,.build{font:600 12px/1.4 Consolas,ui-monospace,monospace;letter-spacing:.06em}
.brand{display:flex;align-items:center;color:var(--ink);letter-spacing:.14em;gap:9px;font-size:14px}
.intro{padding:24px 0 20px}
h1,h2,p{margin:0}
h1{font-size:clamp(27px,3.2vw,50px);font-weight:620;letter-spacing:-.045em;line-height:1.14}
.sub{font-size:14px;color:var(--dim);margin-top:8px}
.metrics{gap:26px}
.metrics b{display:block;font-size:23px;font-weight:570;letter-spacing:-.04em;font-variant-numeric:tabular-nums}
.metrics span{font-size:13px;color:var(--dim)}
.tally{gap:12px 20px;background:#111f27;border-radius:8px;padding:12px 16px;margin-bottom:16px;color:#d5e4e8;font-size:13px}
.tally b{color:var(--mint);font-weight:600}
.tally span:before{content:"\2713";margin-right:6px;color:var(--mint)}
.gallery{display:grid;grid-template-columns:repeat(5,minmax(0,1fr));gap:14px}
button,a{color:inherit;font:inherit}
button{cursor:pointer;border:0;padding:0}
.shot{position:relative;display:flex;flex-direction:column;background:#16222c;border-radius:8px;overflow:hidden;text-align:left}
.shot img{width:100%;height:auto;display:block;aspect-ratio:var(--aspect);object-fit:contain}
.shot span{display:flex;gap:10px;align-items:baseline;padding:9px 13px;font-size:14px;font-weight:550}
small,.index{color:var(--mint)}
.shot:after{content:"\2197";position:absolute;right:11px;top:10px;padding:2px 8px;font-size:16px;background:#0c131bdf;border-radius:4px;opacity:0}
.shot:hover:after,.shot:focus-visible:after{opacity:1}
.shot:hover{background:#243541}
:focus-visible{outline:3px solid var(--mint);outline-offset:3px}
.build{letter-spacing:0;overflow-wrap:anywhere}
dialog{width:min(96vw,1450px);max-width:none;max-height:96dvh;border:1px solid #415864;padding:16px 20px 20px;border-radius:12px;background:#101b24;color:var(--ink)}
dialog::backdrop{background:#03070bee}
.top{gap:8px;margin-bottom:12px}
h2{font-size:clamp(18px,2vw,25px);letter-spacing:-.025em;font-weight:600;display:inline-block;vertical-align:middle}
.index{margin-right:14px}
.controls{gap:7px}
.controls button,.controls a{padding:8px 14px;border-radius:6px;text-decoration:none;font-size:14px;background:#243541}
#prev,#next{font-size:19px;min-width:44px;line-height:21px}
.controls button:hover,.controls a:hover{background:#354c59}
.frame{max-height:68vh;overflow:auto;background:#080e14;border-radius:5px}
#scale{display:block;width:100%;background:none;cursor:zoom-in;margin:auto}
#scale:focus-visible{outline-offset:-3px}
#view{width:100%;height:auto;max-height:68vh;object-fit:contain;display:block}
#scale[aria-pressed=true]{width:max-content;cursor:zoom-out}
#scale[aria-pressed=true] img{width:auto;max-height:none}
#cue{display:inline-block;color:#071b20;background:var(--mint);font-size:13px;border-radius:5px;padding:4px 9px;margin:14px 9px 0 0;font-weight:600}
#prompt{display:inline;margin-top:14px}
@media(max-width:1100px){.gallery{grid-template-columns:repeat(3,minmax(0,1fr))}.metrics{gap:16px}.intro{gap:12px}.metrics b{font-size:20px}}
@media(max-width:680px){.gallery{grid-template-columns:repeat(2,minmax(0,1fr));gap:10px}.shot:first-child{grid-column:span 2}.shot span{padding:8px;gap:6px;font-size:13px}.tally{gap:6px 12px;font-size:12px}.tally b{width:100%}header{gap:5px}.metrics{justify-content:space-between;width:100%}dialog{padding:12px}.controls button,.controls a{padding:9px 11px}#prompt{display:block;margin-top:8px}}
</style>
</head><body><main>
<header>
<div class="brand"><svg width="28" height="24" viewBox="0 0 32 27" fill="#87e3c7" aria-hidden="true"><path d="M1 5l10 3 5 8 5-8 10-3-6 10-9 10-9-10z"/><path d="M16 2l4 4-4 6-4-6z" fill="#fff"/></svg>SPACE DRAGON</div>
'@
$summary = @"
<div>Unity $version &nbsp; / &nbsp; Windows &nbsp; / &nbsp; $stamp UTC</div>
</header>
<section class="intro">
<div><h1>Home to Home Depot</h1><p class="sub">Select a frame, then click again for full resolution. Use the arrow keys to browse.</p></div>
<div class="metrics">
<div><b>$distance m</b><span>Road distance</span></div>
<div><b>$count</b><span>Captures</span></div>
<div><b>$width &times; $height</b><span>Resolution</span></div>
</div></section>
<div class="tally"><b>Player checks passed</b><span>Two checkpoints</span><span>Piece recovered once</span><span>Walked back to van</span><span>Parked position restored</span></div>
<section class="gallery" aria-label="Journey captures" style="--aspect:$width/$height">
"@
$footer = @"
</section>
<footer><div>Stepped rehearsal &middot; $ticks simulation ticks &middot; Review motion and sound during live play.</div>
<div class="build">Build $build</div></footer></main>
"@
$end = @'
<dialog id="zoom" aria-labelledby="caption">
<div class="top"><div aria-live="polite"><span class="index"></span><h2 id="caption"></h2></div>
<div class="controls">
<button type="button" id="prev" aria-label="Previous frame">&larr;</button>
<button type="button" id="next" aria-label="Next frame">&rarr;</button>
<a id="save">Save PNG</a>
<button type="button" id="close" autofocus>Close</button>
</div></div>
<div class="frame">
<button type="button" id="scale" aria-pressed="false" aria-label="Show actual pixels"><img id="view" alt=""></button>
</div>
<span id="cue"></span><p id="prompt"></p>
</dialog>
<script>
const shots = Array.from(document.querySelectorAll('.shot'));
const dialog = document.querySelector('#zoom');
const view = document.querySelector('#view');
const save = document.querySelector('#save');
const scale = document.querySelector('#scale');
const frame = document.querySelector('.frame');
scale.onclick = e => {
  const full = scale.getAttribute('aria-pressed') !== 'true';
  // Keep the point under review in sight when switching from fit to 1:1.
  const box = view.getBoundingClientRect();
  const ratio = Math.min(box.width / view.naturalWidth, box.height / view.naturalHeight);
  const dx = e.detail ? (e.clientX - box.left - box.width / 2) / ratio : 0;
  const dy = e.detail ? (e.clientY - box.top - box.height / 2) / ratio : 0;
  scale.setAttribute('aria-pressed', String(full));
  if (full) {
    frame.scrollLeft = (view.naturalWidth - frame.clientWidth) / 2 + dx;
    frame.scrollTop = (view.naturalHeight - frame.clientHeight) / 2 + dy;
  }
};
let at = 0;
function select(i) {
  at = (i + shots.length) % shots.length;
  scale.setAttribute('aria-pressed', 'false');
  const card = shots[at], image = card.querySelector('img');
  document.querySelector('.index').textContent = card.querySelector('small').textContent + ' / ' + shots.length;
  document.querySelector('#caption').textContent = view.alt = image.alt;
  document.querySelector('#cue').textContent = card.dataset.cue;
  document.querySelector('#prompt').textContent = card.dataset.focus;
  save.href = view.src = image.src;
  save.download = card.dataset.id + '.png';
  if (!dialog.open) dialog.showModal();
}
shots.forEach((shot,i) => shot.addEventListener('click',() => select(i)));
document.querySelector('#close').onclick = () => dialog.close();
document.querySelector('#prev').onclick = () => select(at-1);
document.querySelector('#next').onclick = () => select(at+1);
dialog.addEventListener('keydown', e => {
  if (e.key === 'ArrowRight' || e.key === 'ArrowLeft') {
    e.preventDefault();
    select(at + (e.key === 'ArrowRight' ? 1 : -1));
  }
});
dialog.addEventListener('close', () => shots[at].focus());
</script></body></html>
'@
$path = Join-Path $Evidence 'review.html'
$stream = [IO.File]::Open($path, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write)
try {
  $writer = [IO.StreamWriter]::new($stream, [Text.UTF8Encoding]::new($false))
  try {
    $writer.Write($start)
    $writer.Write($summary)
    $writer.Write($cards.ToString())
    $writer.Write($footer)
    $writer.Write($end)
  } finally { $writer.Dispose() }
} finally { $stream.Dispose() }
Write-Output $path
