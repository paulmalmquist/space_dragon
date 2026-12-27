/** One painted atlas for the windows and garage doors visible from the street.
 * The exterior trim, awnings, frames, ledges and shutters still have depth.
 * Keep small bevels, curtains and slats out of the shadow map. */
const size = 1024;
const pane = 256;

function tile(kind:'window'|'garage', index:number) {
  const window = kind === 'window';
  const width = window ? pane : 2 * pane;
  const perRow = size / width;
  return { width, height:pane, x:(index % perRow) * width, y:(window ? 0 : size/2) + Math.floor(index/perRow) * pane };
}

/** Top left, then bottom right. Four inset texels keep neighboring finishes
 * out of the frame under trilinear filtering. Babylon uploads the canvas Y-up. */
export function panelUV(kind:'window'|'garage', index:number) {
  const {x,y,width,height}=tile(kind,index);
  return [(x+4)/size, 1-(y+4)/size, (x+width-4)/size, 1-(y+height-4)/size];
}

export function paintFacades(ctx:CanvasRenderingContext2D) {
  function fill(x:number,y:number,w:number,h:number,paint:string|CanvasGradient) {
    ctx.fillStyle=paint;ctx.fillRect(x,y,w,h);
  }
  function shade(a:string,b:string,top=0,depth=pane) {
    const g=ctx.createLinearGradient(0,top,0,top+depth);
    g.addColorStop(0,a);g.addColorStop(1,b);return g;
  }
  // Partially drawn blinds, warm curtains and shaded rooms behind cool glass.
  for(let i=0;i<8;i++){
    const {x,y}=tile('window',i);
    ctx.save();ctx.translate(x,y);
    fill(0,0,pane,pane,shade(i===3?'#64473b':'#26353a',i===3?'#c79d6e':'#506768'));
    const curtain=[38,57,26,61,45,22,0,36][i];
    for(const dir of [-1,1]){
      const left=dir<0?0:pane-curtain;
      for(let j=0;j<curtain;j++){
        const value=Math.round(117+26*Math.sin(j*.38+i)+11*Math.sin(j*.83));
        fill(left+j,0,1,pane,`rgb(${value+14},${value+10},${value})`);
      }
    }
    const bottom=[36,108,209,44,26,169,244,78][i];
    fill(0,0,pane,bottom,shade('#374140',i===6?'#c2b89f':'#8c9694',0,bottom));
    for(let j=8;j<bottom;j+=10){
      fill(0,j,pane,2,'rgba(249,240,209,.27)');
      fill(0,j+2,pane,2,'rgba(16,23,27,.46)');
    }
    fill(0,0,pane,164,shade('rgba(174,210,229,.49)','rgba(145,187,216,0)',0,164));
    fill(0,0,pane,70,shade('rgba(16,24,28,.64)','rgba(14,23,26,0)',0,70));
    for(const side of [0,244])fill(side,0,12,256,'rgba(13,23,24,.58)');
    fill(0,pane-12,pane,12,'rgba(18,27,32,.63)');
    ctx.restore();
  }
  for(let i=0;i<4;i++){
    const {x,y,width}=tile('garage',i);
    ctx.save();ctx.translate(x,y);
    const columns=[8,4,4,6][i], step=(width-16)/columns;
    fill(0,0,width,pane,['#d5d3c8','#9c8a70','#c7d1cd','#bdb6a6'][i]);
    for(let row=0;row<4;row++){
      const top=9+59*row;
      fill(6,top,width-12,2,'rgba(33,34,32,.58)');
      fill(8,top+2,width-16,2,'rgba(255,255,255,.47)');
      for(let col=0;col<columns;col++){
        const left=8+step*col;
        fill(left+4,top+8,step-8,44,'rgba(61,52,41,.43)');
        fill(left+5,top+10,step-10,42,'rgba(255,252,236,.52)');
        if(row===0&&i!==1){
          fill(left+8,top+12,step-16,36,shade('#243032','#64797b',top+12,36));
          const lights=i===2?3:2;
          for(let n=1;n<lights;n++)fill(left+8+n*(step-16)/lights,top+12,2,36,'#bfbcb4');
          if(i===2)fill(left+8,top+29,step-16,2,'#d4cdbf');
        } else {
          fill(left+8,top+13,step-16,36,shade('rgba(39,31,26,.4)','rgba(46,34,27,.1)',top+13,36));
          fill(left+8,top+13,step-16,2,'rgba(255,255,246,.64)');
        }
      }
    }
    fill(0,0,width,70,shade('rgba(33,32,25,.54)','rgba(20,22,19,0)',0,70));
    fill(0,211,width,45,shade('rgba(46,36,29,0)','rgba(44,42,33,.42)',211,45));
    fill(0,247,width,9,'#343632');
    for(const edge of [0,width-10])fill(edge,0,10,pane,'rgba(41,30,21,.44)');
    ctx.restore();
  }
}
