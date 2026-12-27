import { MaterialPluginBase } from '@babylonjs/core/Materials/materialPluginBase';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial';
import { StandardMaterial } from '@babylonjs/core/Materials/standardMaterial';
import { Color3 } from '@babylonjs/core/Maths/math';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import type { Scene } from '@babylonjs/core/scene';
import { HOME_FLOOR } from '../traversal/home-block';
import { softDotTexture } from '../world/kit';

/** Local falloff on receiving surfaces. Evaluate only the nearest bulb on each
 * cable swag, with a broader spill to blend its neighbours. Avoid twelve new
 * lights and the resulting per-object light selection changes. */
class PatioSpill extends MaterialPluginBase {
  constructor(material: PBRMaterial) { super(material, 'PatioSpill', 195, {}, true, true); }
  getCustomCode(stage: string) {
    if (stage !== 'fragment') return null;
    return {
      CUSTOM_FRAGMENT_BEFORE_FINALCOLORCOMPOSITION: `
        vec3 yardP = vPositionW;
        float indexBulb = clamp(floor((yardP.x - .12) * (6./4.79)),0.,11.) + .5;
        float bulbY = 1.774-.27*sin(3.14159265 * fract(indexBulb / 6.));
        vec3 lampVector = vec3(.12 + indexBulb*(4.79/6.), bulbY, 5.055) - yardP;
        float d2 = dot(lampVector,lampVector);
        float wrap = clamp(.48 + .55*dot(normalW,normalize(lampVector)),.15,1.);
        float stringLight = wrap * (.23/(.048+d2) + .23/(.58+d2)) * (1.-smoothstep(2.,10.,d2));
        vec3 bracket = yardP - vec3(-.065,2.056,sign(yardP.z)*2.456);
        float dWall = dot(bracket,bracket);
        float wall = .39/(.083+dWall) * (1.-smoothstep(2.,8.,dWall));
        vec3 spill = vec3(1.,.405,.104) * (stringLight + wall);
        // Cool reflected pool light, kept outside the door.
        vec2 poolDelta = max(abs(yardP.xz - vec2(4.1,-7.45)) - vec2(3.1,1.4),vec2(0.));
        spill += vec3(.014,.22,.28) * max(0.,1. - .25 * dot(poolDelta,poolDelta));
        // Pair of soffit downlights over the seating bay and pool approach.
        vec3 ceilingDelta = vec3(1.09,2.58,2.61*sign(yardP.z))-yardP;
        float ceilingD2 = dot(ceilingDelta,ceilingDelta);
        float cone = max(0.,ceilingDelta.y) * inversesqrt(ceilingD2+.001);
        float facingLamp = max(.05, dot(normalW, normalize(ceilingDelta)));
        spill += vec3(1.,.63,.34)*facingLamp*smoothstep(.54,.97,cone)*2.5/(.71+ceilingD2);
        finalDiffuse += surfaceAlbedo * spill;
      `,
    };
  }
}

export function lightCourtyard(scene: Scene) {
  for (const material of scene.materials) {
    if (material instanceof PBRMaterial &&
        /^(block\.(grass|wall\.home|fence|trim|dark-metal|garage-door)|home\.(pool-deck|pavers|safety-pad|wicker|courtyard-metal|soffit)|yard\.grass-blades)$/.test(material.name)) {
      new PatioSpill(material);
    }
  }
}

/** Small occlusion patches travel with the actors on the flat story route. The
 * directional and lamp shadow maps handle their longer moving silhouettes. */
export function contactShade(scene: Scene) {
  const shade = new StandardMaterial('home.ground-contact', scene);
  shade.disableLighting = true;
  shade.emissiveColor = new Color3(.008,.006,.014);
  shade.diffuseColor = shade.specularColor = Color3.Black();
  shade.opacityTexture = softDotTexture(scene,'home.contact-falloff');
  shade.alpha = .86;
  shade.disableDepthWrite = true;
  shade.zOffset = -1;
  const patch = (name: string, width: number, height: number) => {
    const mesh = MeshBuilder.CreateGround(name, { width, height }, scene);
    mesh.material = shade; mesh.isPickable = false;
    return mesh;
  };
  const child = patch('child.contact',.89,.67);
  const adult = patch('companion.contact',1.14,.87);
  const pod = patch('pod.contact',3.7,3.4);
  pod.position.set(3.5,.018,0);
  const floor = (x: number, z: number) => {
    if (x < -.27) return HOME_FLOOR + .017;
    if (x < 2.7 && Math.abs(z) < 4) return .065;
    return .007;
  };
  return (hero: {x: number; z: number}, other: {x: number; z: number; visible: boolean} | undefined, story: boolean, arrived: boolean) => {
    child.setEnabled(story);
    child.position.set(hero.x, floor(hero.x, hero.z), hero.z);
    adult.setEnabled(story && !!other?.visible);
    if (other) adult.position.set(other.x, floor(other.x, other.z), other.z);
    pod.setEnabled(arrived);
  };
}
