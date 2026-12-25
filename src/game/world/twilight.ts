import { Mesh } from '@babylonjs/core/Meshes/mesh';
import { MeshBuilder } from '@babylonjs/core/Meshes/meshBuilder';
import { ShaderMaterial } from '@babylonjs/core/Materials/shaderMaterial';
import type { Scene } from '@babylonjs/core/scene';

/** Relight the existing photographed pure-sky cubemap for dusk. It also drives the
 * specular reflections. Render linear radiance before the common filmic pass. */
export function addTwilightSky(scene: Scene) {
  const dome = MeshBuilder.CreateSphere('sky.dome', {
    diameter: 760, segments: 24, sideOrientation: Mesh.BACKSIDE,
  }, scene);
  const sky = new ShaderMaterial('sky.twilight', scene, {
    vertexSource: `
      attribute vec3 position;
      uniform mat4 worldViewProjection;
      varying vec3 direction;
      void main() {
        direction = position;
        gl_Position = worldViewProjection * vec4(position, 1.);
      }`,
    fragmentSource: `
      precision highp float;
      varying vec3 direction;
      uniform samplerCube clouds;
      uniform float decodeRGBD;
      void main() {
        vec3 view = normalize(direction);
        float up = max(0., view.y);
        // A longer optical path brings out the sunset beneath the cloud deck.
        float haze = exp(-up * 5.6);
        float west = pow(max(0., dot(view,normalize(vec3(-.98,0.,.21)))), 2.);
        vec4 sky = textureCube(clouds, vec3(-view.z, max(.012,up),view.x));
        vec3 hdr = mix(sky.rgb, pow(sky.rgb, vec3(2.2)) / max(.0039,sky.a), decodeRGBD);
        float energy = dot(hdr,vec3(.2126,.7152,.0722));
        // Sun in the source is above the horizon. Recover the softer cloud
        // silhouettes by compressing highlights and grading by scattering angle.
        float cloud = smoothstep(.12,.84,energy);
        float opacity = smoothstep(.39,.73,hdr.r/max(.001,hdr.b));
        vec3 clear = mix(vec3(.005,.014,.049), vec3(.082,.174,.325), pow(1.-up,3.));
        vec3 cloudColor = mix(vec3(.027,.048,.105), vec3(.18,.231,.343), cloud);
        vec3 color = mix(clear,cloudColor,opacity);
        color += (vec3(.28,.105,.053) + vec3(.75,.18,.026)*west)*haze*(.36+.75*cloud);
        color += vec3(.081,.022,.018)*opacity*exp(-abs(up-.19)*8.);
        color = mix(vec3(.071,.103,.171), color, smoothstep(-.08,.025,view.y));
        gl_FragColor = vec4(color,1.);
      }`,
  }, { attributes: ['position'], uniforms: ['worldViewProjection','decodeRGBD'], samplers: ['clouds'] });
  const environment = scene.environmentTexture!;
  sky.setTexture('clouds', environment);
  sky.onBindObservable.add(() => sky.setFloat('decodeRGBD', environment.isRGBD ? 1 : 0));
  dome.material = sky;
  dome.infiniteDistance = true;
  dome.isPickable = false;
  dome.applyFog = false;
}
