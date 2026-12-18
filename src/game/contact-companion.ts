import { LoadAssetContainerAsync } from '@babylonjs/core/Loading/sceneLoader.js';
import { registerBuiltInLoaders } from '@babylonjs/loaders/dynamic.js';
import { Quaternion, Vector3 } from '@babylonjs/core/Maths/math.js';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial.js';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import type { Scene } from '@babylonjs/core/scene.js';
import type { Phase } from './state.ts';
import type { WalkLeg } from './contact-walk.ts';
import { createCompanionMotion } from './companion-motion.ts';

/** A generic Rocketbox adult beside the child, for the opening only.
 * No collision, interaction, checkpoint or turn in the simulation. */
export async function loadContactCompanion(scene: Scene, source = new URL(
  `${import.meta.env.BASE_URL}assets/drive/pedestrians/adult-male.glb`, window.location.href,
).href) {
  registerBuiltInLoaders();
  const container = await LoadAssetContainerAsync(source, scene, { pluginExtension: '.glb' });
  if (scene.isDisposed) { container.dispose(); throw new Error('Scene closed during companion load.'); }
  const root = new TransformNode('contact.companion', scene);
  root.setEnabled(false);
  const dispose = () => { container.dispose(); root.dispose(); };
  try {
    container.addAllToScene();
    const imported = container.meshes.find(mesh => !mesh.parent);
    const meshes = container.meshes.filter(mesh => mesh.getTotalVertices() > 0);
    const cloth = new Set<PBRMaterial>();
    const walk = container.animationGroups.find(group => group.name === 'walk');
    if (!imported || !walk || !meshes.some(mesh => mesh.skeleton)) throw new Error('Missing companion rig.');
    imported.parent = root;
    for (const mesh of meshes) {
      mesh.isPickable = false;
      mesh.receiveShadows = true;
      const material = mesh.material;
      if (material instanceof PBRMaterial) {
        material.metallic = 0; material.roughness = .82;
        material.environmentIntensity = .8;
        // The tall adult stands directly beneath the desk light.
        cloth.add(material);
        material.backFaceCulling = false; material.twoSidedLighting = true;
        if (material.albedoTexture?.hasAlpha) {
          material.transparencyMode = PBRMaterial.PBRMATERIAL_ALPHATEST;
          material.alphaCutOff = .45;
        }
      }
    }

    // The adult export has a walk but no idle. Keep the bind pose from the
    // waist down, resting both arms at the midpoint of their opposite swings.
    walk.stop();
    const frame = (phase: number) => walk.from + (walk.to - walk.from) * phase;
    const channels = walk.targetedAnimations.map(({ target, animation }) => {
      const node = target as TransformNode;
      if (animation.targetProperty === 'position') {
        const base = node.position.clone();
        return (key: number, weight: number) => Vector3.LerpToRef(base, animation.evaluate(key) as Vector3, weight, node.position);
      }
      if (animation.targetProperty !== 'rotationQuaternion') throw new Error('Unexpected companion track.');
      const rotation = node.rotationQuaternion ??= Quaternion.FromEulerVector(node.rotation);
      const rest = /Thigh|Calf|Foot|Toe0|Pelvis|Bip01$/.test(node.name) ? rotation.clone()
        : Quaternion.Slerp(animation.evaluate(frame(.18)) as Quaternion, animation.evaluate(frame(.68)) as Quaternion, .5);
      return (key: number, weight: number) => Quaternion.SlerpToRef(rest, animation.evaluate(key) as Quaternion, weight, rotation);
    });
    const head = container.transformNodes.find(node => node.name === 'Bip01 Head');
    const chest = container.transformNodes.find(node => node.name === 'Bip01 Spine1');
    if (!head || !chest) throw new Error('Missing companion head or spine.');
    const turn = new Quaternion();
    const motion = createCompanionMotion();
    let elapsed = 0, visible = false, gait = 0;
    function update(phase: Phase, walking: WalkLeg | null, hero: { x: number; z: number }, dt: number, reducedMotion: boolean, hidden: boolean) {
      if (hidden) { root.setEnabled(false); visible = false; motion.reset(); return; }
      const pose = motion.update(phase, walking, hero, dt);
      elapsed += dt;
      gait = pose.gait;
      root.position.set(pose.x, pose.y + .004, pose.z);
      root.rotation.y = pose.yaw;
      // A manually rotated or compressed boom can pass right through Dad.
      // Keep a small dead band to avoid flicker at that boundary.
      const eye = scene.activeCamera?.position;
      const close = eye && eye.y < 2.2 && Math.hypot(eye.x - pose.x, eye.z - pose.z) < (visible ? .55 : .75);
      visible = !close && Math.hypot(hero.x - pose.x, hero.z - pose.z) > (visible ? .4 : .55);
      root.setEnabled(visible);
      if (!visible) return;
      // Let the actor adjust gradually between the low lamp and the open yard.
      const toYard = Math.min(1, Math.max(0, (pose.x + 3.2) / 2.5));
      for (const material of cloth) material.directIntensity = .34 + .36 * toYard;
      const key = frame(pose.stride);
      for (const channel of channels) channel(key, gait);
      const breath = reducedMotion ? 0 : .015 * Math.sin(elapsed * 1.72) * (1 - gait);
      // On this mirrored rig the long axis of the spine is local X.
      Quaternion.FromEulerAnglesToRef(-pose.glance * .21, 0, breath, turn);
      chest!.rotationQuaternion!.multiplyInPlace(turn);
      Quaternion.FromEulerAnglesToRef(-pose.glance * .79, 0, pose.pitch - breath * .65, turn);
      head!.rotationQuaternion!.multiplyInPlace(turn);
    }
    return { meshes, update, dispose, snapshot: () => ({ visible, gait, x: root.position.x, z: root.position.z }) };
  } catch (error) {
    dispose();
    throw error;
  }
}
