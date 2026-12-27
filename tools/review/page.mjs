/** Local, static review sheet. Save under artifacts/ so its portable link is relative. */
const escape = text => String(text).replaceAll('&', '&amp;').replaceAll('<', '&lt;').replaceAll('>', '&gt;').replaceAll('"', '&quot;');
const badge = item => `<span class="state ${item.status}">${item.status}</span>`;

function browserCard(item) {
  const online = item.kind === 'production';
  const actions = online
    ? [['First Contact', ''], ['Arena', 'arena/'], ['Relay Run', 'relay/'], ['Town Drive', 'drive/'], ['Dogfight', 'dogfight/']]
      .map(([name, path]) => `<a href="${item.launch}${path}">${name}</a>`).join(' ')
    : '<a href="first-contact-offline/First-Contact.html">Open offline game</a>';
  const command = item.status === 'unchecked' ? 'node tools/first-contact/check.mjs --full' : item.build;
  const git = item.builtFrom ? item.builtFrom.slice(0, 9) + (item.dirtyAtBuild ? ' + edits' : '') : 'no commit recorded';
  return `<article>${badge(item)}<h3>${item.name}</h3><p>${item.reason}</p>
  ${item.status === 'current'
    ? (online ? '<p>Start <code>npm run preview</code> in this checkout first.</p>' : '<p>Start at the title to review the house or play.</p>') +
       '<nav>' + actions + '</nav>'
    : '<code>' + command + '</code>'}
  ${item.sha256 ? '<footer>Build ' + git + ' · SHA-256 ' + item.sha256.slice(0, 12) + '</footer>' : ''}
  </article>`;
}

export function reportPage(data) {
  const { branch, revision, dirty } = data.checkout;
  const short = revision ? revision.slice(0, 9) : 'no commit';
  const nativeRows = [];
  for (let i = 0; i < data.unity.length;) {
    const scene = data.unity[i].name.replace(/ Windows$/, '');
    const count = data.unity[i + 1]?.kind === 'WebGL' ? 2 : 1;
    const cells = data.unity.slice(i, i + count).map(item =>
      `<td>${badge(item)}${item.label ? '<br>' + escape(item.label) : ''}<details><summary>Details</summary>${item.reason}<br><code>${item.artifact}</code></details></td>`);
    if (count === 1) cells.push('<td>Windows only</td>');
    i += count;
    nativeRows.push(`<tr><th scope="row">${scene}</th>${cells.join('')}</tr>`);
  }
  return `<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
<meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'">
<title>Space Dragon · Build review</title>
<style>
*{box-sizing:border-box}body{margin:auto;max-width:1080px;padding:36px clamp(18px,5vw,60px);font:16px/1.5 system-ui;background:#0a1420;color:#f6fafb}
header{display:flex;justify-content:space-between;align-items:center;gap:12px;flex-wrap:wrap;border-bottom:1px solid #334352;padding-bottom:18px}
b{font-size:12px;letter-spacing:.18em;color:#91e9e0}time,footer{font:12px/1.8 monospace;color:#afc2d3}
h1,h2,h3{line-height:1.1;letter-spacing:-.04em;margin-bottom:8px}h1{font-size:clamp(36px,5vw,56px)}h2{margin-top:36px}h3{font-size:24px;margin-top:15px}
p{margin:8px 0 16px;color:#bfd0de}code{font-size:.91em;color:#e0e8f1;overflow-wrap:anywhere}
section{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,350px),1fr));gap:16px;margin:28px 0}
article{background:#122334;border:1px solid #2e4557;border-radius:16px;padding:24px;display:flex;flex-direction:column;align-items:start}
nav{display:flex;gap:7px;flex-wrap:wrap;margin:4px 0 20px}a{border-radius:7px;display:inline-block;text-decoration:none;background:#223c50;color:#f9fcff;padding:9px 12px;font-size:14px;font-weight:600}
nav a:first-child{background:#99f3e3;color:#0c2530}a:hover,a:focus-visible{outline:2px solid white;outline-offset:2px}
footer{margin-top:auto;padding-top:14px;border-top:1px solid #344657;width:100%}
.state{text-transform:uppercase;letter-spacing:.1em;color:#fbc58b;font-weight:700;font-size:11px}.current{color:#95efce}.missing{color:#acbfce}
table{width:100%;table-layout:fixed;border-collapse:collapse}td,th{text-align:left;border-bottom:1px solid #314353;padding:12px 8px;vertical-align:top}
td:first-child,th:first-child{padding-left:0}details{font-size:13px;color:#afc2d3}summary{cursor:pointer}aside{margin:28px 0;font-size:14px;color:#b1c4d4}
</style><header><b>SPACE DRAGON</b><time>${data.checkedUtc.slice(0,16).replace('T',' ')} UTC</time></header>
<h1>Build review</h1><code>${escape(branch || 'Local checkout')} · ${short}${dirty ? ' + edits' : ''}</code>
<h2>Browser references</h2><p>Dogfight runs in Three.js. The other four labs use Babylon.js. A current browser receipt only covers that prototype.</p>
<section>${data.browser.map(browserCard).join('')}</section>
<h2>Unity players</h2><p>Use Unity WebGL for screenshots and web clips. Judge lighting, materials and frame time in a matching Windows player. Confirm the scene, code word and revision on launch.</p>
<table><thead><tr><th>Scene</th><th>Unity Windows</th><th>Unity WebGL</th></tr></thead><tbody>${nativeRows.join('')}</tbody></table>
<aside>Snapshot of this checkout. Regenerate after edits or builds. Browser ports and offline files use separate saves.
For source work, run <code>npm start</code> on port 5173.</aside></html>`;
}
