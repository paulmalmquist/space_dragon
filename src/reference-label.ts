// This entry point is used only by the five browser prototypes. Unity WebGL
// has its own build stamp. Standalone HTML exports may bypass the Vite config.
declare const __LAB_REVISION__: string;

export function labelReference(scene: 'Dogfight' | 'Relay Run' | 'Town Drive' | 'First Contact' | 'Arena') {
  const engine = scene === 'Dogfight' ? 'Three.js' : 'Babylon.js';
  const source = location.protocol === 'file:' ? 'Offline'
    : typeof __LAB_REVISION__ === 'undefined' ? 'Unstamped' : __LAB_REVISION__;
  const label = document.createElement('div');
  label.id = 'reference-build';
  label.textContent = ['Reference', scene, engine, source].join(' · ');
  label.style.cssText = [
    'position:fixed', 'bottom:0', 'left:50%', 'transform:translateX(-50%)',
    'z-index:2147483647', 'pointer-events:none', 'user-select:none', 'white-space:nowrap',
    'padding:2px 7px', 'border-radius:4px 4px 0 0', 'background:rgba(6,14,23,.92)',
    'color:#ffda99', 'font:600 clamp(9px,2.35vw,12px)/1.2 system-ui,sans-serif',
  ].join(';');
  document.getElementById(label.id)?.remove();
  document.body.append(label);
  document.title += ' · ' + engine + ' reference';
}
