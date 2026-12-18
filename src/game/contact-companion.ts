import { LoadAssetContainerAsync } from '@babylonjs/core/Loading/sceneLoader.js';
import { registerBuiltInLoaders } from '@babylonjs/loaders/dynamic.js';
import { Quaternion, Vector3 } from '@babylonjs/core/Maths/math.js';
import { PBRMaterial } from '@babylonjs/core/Materials/PBR/pbrMaterial.js';
import { TransformNode } from '@babylonjs/core/Meshes/transformNode.js';
import type { Scene } from '@babylonjs/core/scene.js';
import type { Phase } from './state.ts';
import { createStanceAnchor } from './hero/contact-pose.ts';
import type { ContactBeat } from './hero/opening-acting.ts';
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
    // Every additive rotation starts with an authored channel. Never compound
    // the last frame's offset on a stationary shoulder or head.
    const joint = (suffix: string) => {
      const track = walk.targetedAnimations.find(({ target, animation }) =>
        target.name === 'Bip01 ' + suffix && animation.targetProperty === 'rotationQuaternion');
      if (!track) throw new Error('Missing companion track for ' + suffix);
      return track.target as TransformNode;
    };
    const head = joint('Head'), chest = joint('Spine1');
    const leftArm = joint('L UpperArm'), elbow = joint('L Forearm');
    const leftToe = joint('L Toe0'), rightToe = joint('R Toe0');
    const pivotStep = (side: string) => {
      const thigh = joint(side + ' Thigh'), calf = joint(side + ' Calf'), ankle = joint(side + ' Foot');
      return (weight: number) => {
        if (weight <= .001) return;
        // Bend both long bones equally to lift the shoe without sliding it forward.
        poseJoint(thigh, 0, 0, .275 * weight);
        poseJoint(calf, 0, 0, -.55 * weight);
        poseJoint(ankle, 0, 0, .275 * weight);
      };
    };
    const rightStep = pivotStep('R'), leftStep = pivotStep('L');
    const turn = new Quaternion();
    const motion = createCompanionMotion();
    const stance = createStanceAnchor();
    const poseJoint = (node: TransformNode, x: number, y: number, z: number) => {
      Quaternion.FromEulerAnglesToRef(x, y, z, turn);
      node.rotationQuaternion!.multiplyInPlace(turn);
    };
    let elapsed = 0, visible = false, gait = 0, brace = 0;
    function update(phase: Phase, walking: WalkLeg | null, hero: { x: number; z: number }, dt: number, reducedMotion: boolean, hidden: boolean, beat?: ContactBeat) {
      if (hidden) { root.setEnabled(false); visible = false; gait = brace = elapsed = 0; motion.reset(); return; }
      const pose = motion.update(phase, walking, hero, dt, beat, reducedMotion);
      elapsed += dt;
      gait = pose.gait;
      brace = pose.brace;
      root.position.set(pose.x, pose.y, pose.z);
      root.rotation.y = pose.yaw;
      // A manually rotated or compressed boom can pass right through Dad.
      // Keep a small dead band to avoid flicker at that boundary.
      const eye = scene.activeCamera?.position;
      const close = eye && eye.y < 2.2 && Math.hypot(eye.x - pose.x, eye.z - pose.z) < (visible ? .55 : .75);
      visible = !close && Math.hypot(hero.x - pose.x, hero.z - pose.z) > (visible ? .4 : .55);
      root.setEnabled(visible);
      if (pose.cut || !visible) stance.reset();
      if (!visible) return;
      // Let the actor adjust gradually between the low lamp and the open yard.
      const toYard = Math.min(1, Math.max(0, (pose.x + 3.2) / 2.5));
      for (const material of cloth) material.directIntensity = .34 + .36 * toYard;
      const key = frame(pose.stride);
      for (const channel of channels) channel(key, gait);
      rightStep(pose.stepRight);
      leftStep(pose.stepLeft);
      // The walk is in place. Settle the lower shoe after blending the
      // resting legs into the authored clip, including the step off the sill.
      leftToe.computeWorldMatrix(true);
      rightToe.computeWorldMatrix(true);
      const left = leftToe.getAbsolutePosition(), right = rightToe.getAbsolutePosition();
      const sole = Math.min(left.y, right.y);
      const offset = stance.update(left, right, sole, dt, gait > .8 || pose.stepLeft + pose.stepRight > .1);
      root.position.x += offset.x;
      root.position.z += offset.z;
      root.position.y += Math.max(-.03, Math.min(.03, pose.y + .003 - sole));
      const breath = reducedMotion ? 0 : .015 * Math.sin(elapsed * 1.72) * (1 - gait);
      // On this mirrored rig the long axis of the spine is local X. Dad
      // glances down and puts out his near arm before turning to the yard.
      poseJoint(chest, -pose.glance * .21, 0, breath + brace * .105);
      poseJoint(head, -pose.glance * .79, 0, pose.pitch - breath * .65 - brace * .04);
      if (brace > 0) {
        poseJoint(leftArm, 0, -.4 * brace, -.85 * brace);
        poseJoint(elbow, 0, 0, -.52 * brace);
      }
    }
    return { meshes, update, dispose, snapshot: () => ({ visible, gait, brace, x: root.position.x, z: root.position.z }) };
  } catch (error) {
    dispose();
    throw error;
  }
}
