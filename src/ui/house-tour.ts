import type { createFirstContact } from '../game/scene';
import { HOUSE_VIEWS } from '../game/visual/home-tour';
import type { HouseView } from '../game/visual/home-tour';

/** Open only from the title. A modal keeps chapter actions, the controller and
 * the practice save out of the review, even when a player has a checkpoint. */
export function connectHouseTour(view?: ReturnType<typeof createFirstContact>) {
  const open = document.querySelector<HTMLButtonElement>('#tour-open')!;
  if (!view) { open.hidden = true; return; }
  const tour = document.createElement('dialog');
  tour.id = 'house-tour';
  tour.setAttribute('aria-label','House tour');
  const views = Object.keys(HOUSE_VIEWS) as HouseView[];
  tour.innerHTML = `
    <div class="tour-bar"><span>House tour</span>
      <select id="tour-jump" aria-label="Jump to a view">
        ${views.map((name,i) => `<option value="${name}">${String(i+1).padStart(2,'0')} · ${HOUSE_VIEWS[name].title}</option>`).join('')}
      </select>
      <button class="quiet" id="tour-close" type="button">Back to title <span aria-hidden="true">×</span></button></div>
    <div class="tour-strip">
      <div class="tour-caption" aria-live="polite">
        <small id="tour-counter"></small>
        <strong id="tour-title"></strong>
      </div>
      <div class="tour-step">
        <button type="button" aria-label="Previous view" id="tour-prev">←</button>
        <button type="button" aria-label="Next view" id="tour-next" autofocus>→</button>
      </div>
    </div>
    <div class="tour-progress">${views.map((name,i) => `<button type="button" data-view="${i}" title="${HOUSE_VIEWS[name].title}" aria-label="${HOUSE_VIEWS[name].title}"></button>`).join('')}</div>`;
  document.body.appendChild(tour);
  const markers = tour.querySelectorAll<HTMLButtonElement>('[data-view]');
  const jump = tour.querySelector<HTMLSelectElement>('#tour-jump')!;
  let current = 0;
  const select = (index: number) => {
    current = (index + views.length) % views.length;
    const name = views[current];
    jump.value = name;
    view.setVisualShot(name);
    tour.dataset.shot = name;
    tour.querySelector('#tour-counter')!.textContent = String(current+1).padStart(2,'0')+' / '+String(views.length).padStart(2,'0');
    tour.querySelector('#tour-title')!.textContent = HOUSE_VIEWS[name].title;
    markers.forEach((button,i) => button.setAttribute('aria-current',String(i === current)));
  };
  open.addEventListener('click', () => {
    document.body.classList.add('touring');
    tour.showModal();
    select(0);
  });
  tour.addEventListener('close', () => {
    document.body.classList.remove('touring');
    view.setVisualShot(null);
    open.focus({ preventScroll:true });
  });
  tour.querySelector('#tour-close')!.addEventListener('click', () => tour.close());
  tour.querySelector('#tour-next')!.addEventListener('click', () => select(current+1));
  tour.querySelector('#tour-prev')!.addEventListener('click', () => select(current-1));
  markers.forEach((button,i) => button.addEventListener('click', () => select(i)));
  jump.addEventListener('change', () => select(jump.selectedIndex));
  tour.addEventListener('keydown', event => {
    if (event.target === jump) return;
    if (event.key === 'ArrowRight' || event.key === 'ArrowLeft') {
      event.preventDefault(); select(current + (event.key==='ArrowRight' ? 1 : -1));
    } else if (event.key==='Home' || event.key==='End') {
      event.preventDefault(); select(event.key==='Home' ? 0 : views.length-1);
    }
  });
  let start: {x:number; y:number} | undefined;
  tour.addEventListener('pointerdown',event => {
    if (event.isPrimary && !(event.target as HTMLElement).closest('button,select')) start={x:event.clientX,y:event.clientY};
  });
  tour.addEventListener('pointercancel', () => { start = undefined; });
  tour.addEventListener('pointerup',event => {
    if (!event.isPrimary || !start) return;
    const dx=event.clientX-start.x, dy=event.clientY-start.y;
    if (Math.abs(dx)>50 && Math.abs(dx)>2*Math.abs(dy)) select(current + (dx<0?1:-1));
    start = undefined;
  });
}
