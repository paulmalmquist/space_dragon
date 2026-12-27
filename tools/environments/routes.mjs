// These are retest assignments. A path is not proof that a particular build loads it.
export const routes = {
  FirstContact: ['First Contact','House · yard · Assembly','Generated/FirstContact.unity',[
    'Start at the desk, interrupt launch night, then take the full sequence. Reach the patio and pod from both starts without clipping or an arrow.',
    'Scan once and return inside. Reload the map, then complete Space Blocks. Quit and reload again. Expect one discovery, one installation and one note.',
    'Walk the house tour and both floors in both directions. Check furniture clearance, camera and the light change at the patio. Record the missing five-suit checkpoint separately.',
    'Hold W and S through resume. Release just S and check that the player stays still. Repeat with A and D when Space Blocks opens, then oppose a key with the stick. Only a fresh press after release should move or select.',
    'In Space Blocks, choose the circle and try the triangle outline. Only the circle should float back. Correct it immediately and check the hint clears. Repeat with keys, Less motion and Archive. Replay must leave the installation and note counts unchanged.',
    'Open the pod while holding a direction. Release, miss once and aim at Diamond. Hold right through the answer. Check the return walk waits for a fresh press. Repeat with Less motion and a controller. At 320 × 180, read the retry hint and click each choice with measurements enabled.',
    'At 320 × 180 and 640 × 240, read the opening and return hints. Toggle F3 before and after installation. Open Walk and return. Check that the title never opens Walk, that Pause scrolls to the last setting, and that Help, Lift together and Put away are reachable in Space Blocks and Archive. Repeat at 1280 × 720.',
    'Hold W while opening Walk. Use the stairs and switch views before releasing. The floor and marker must follow the buttons without drifting, including after switching windows. Turn both floors in Overview at 320 × 180, 390 × 844 and 1280 × 720. Keep the whole floor above the controls. At the porch, check the return from Pause and from installation.',
    'Put Space Blocks away. Step back and ask for directions once. Walk back manually, reopen and put away again. Step away. One press should face the bin and the next should move together. Keep fitted blocks and hints across a reload. Check Archive replay separately.',
    'In a disposable test profile, interrupt a Space Blocks save. Restore storage between focus loss and suspension, then reload before a normal quit. Repeat in the opposite order. Keep the fitted block and hint without a second pod reward.',
    'Play chapter one from the title to bed, once by itself and once by hand (docs/plans/astra/12-play-the-first-night.md). Listen to every voice. Note the frame rate of each scene. The older checks above run with -storyOff.'
  ]],
  TownDrive: ['Town Drive','Front door · van · aisle 55','TownDrive/Generated/TownDrive.unity',[
    'Run all 17 views from the hall. Board, wake the dash, steer and brake. The wheel clears the sightline, mirrors move correctly and road noise changes inside.',
    'Take the court, gate and main road in chase and cabin views. Check the turn, lake, traffic, curb contact and parking at driving speed.',
    'Cross to the garden center, find aisle 55 by sight, collect once and reboard. Return to Jog Road. Verify traffic resumes and the piece does not duplicate. No install here.',
    'In chase view at 16:9 and 4:3, turn both ways and look out with Q and E. Keep the lane and van visible. Stop, check each side, then reset mid-turn while paused. Compare steady mode (M) and cabin view. In square and 9:16 windows, check both sides for clipping and recenter while paused.',
    'Hold W and press Space to follow the path to aisle 55. Release and check the walk continues. Try F and the pointer too. A fresh W press takes over, and Stop holds still. Collect only at the shelf. Pause on the return, reboard and replay without a second find.',
    'Pause at home, on the road and in the garden at 320 × 180, 390 × 844 and 1280 × 720. Check the save notice and Steady camera. Route guide or Assist must toggle without resuming. Select New drive, repeat at the same spot and cancel. Keep the original progress.',
    'Drive at 320 × 180, 640 × 240 and 1280 × 720. Check the street and signal beside Pause, the stop sign before the first turn, the gap in traffic and the parking prompt. Toggle F away from the store. Reverse near stopped traffic and check the heading when guidance returns. Read a temporary-save warning alongside a prompt. Repeat in the cabin.',
    'On a disposable trip, interrupt the aisle pickup or road save. Restore storage before pausing or quitting after reboarding. Reload at the same checkpoint with one piece and the guide off. A newer save or backup must stay untouched.',
    'Hold W during the last second of parking. Stay at the van until release. Try A and D together, release one, then both. Check that a new press moves immediately, Q and E together give no turn, and Space starts follow. Repeat after pausing and on the return to the road.'
  ]],
  LukePlayground: ['Luke’s Playground','Playset · swing · rooftop','Playground/Generated/LukePlayground.unity',[
    'Sprint past the desk, grab, swing and release. The landing stays visible and momentum carries through release.',
    'Miss a tether on purpose, recover and land on the house roof. Return with sparks. Compare the same jump in Relay Run. Use Arena for the climbable wall.',
    'Reload with sparks after a broken primary. Try a reset with a newer backup. Keep both copies, show the warning and leave the current sparks alone.',
    'Resize from widescreen to square and tall windows. Click below the panel to look. Pause mid-swing and read the controls, then cancel a reset.'
  ]],
  LukeArena: ['Luke’s Arena','Ability course · ring · stealth yard','Playground/Generated/LukeArena.unity',[
    'Climb and recover from a miss. In the ring, press T near Dad for a throw and farther away for a stun. Check that the two cues are distinct.',
    'Enter the stealth yard. Dad stops at the gate. Confirm quiet takedown, warning, safe retry and pickup. Keep the vault as a future station.',
    'Combine two visits with all five pickups. Reload with a course star and no invented time. Clear the stars, save from the older visit and verify the clear survives.',
    'At 16:9 and 9:16 check the longest wave cue with Dad nearby. Click the view to look, then pause. Keep the controls and both clear options inside the window.'
  ]],
  RelayRun: ['Relay Run','District · bridge · return flight','Playground/Generated/RelayRun.unity',[
    'Collect three signals and swing under the bridge. Climb to the summit, pause and reload. All signals persist in practice only.',
    'Board the dragon and fly home missing every ring. Check that the goal stays visible across the camera switch and the practice save never grants a campaign reward.',
    'Reload a rooftop save with a missing signal. Recover an intact backup or keep only the real signals. Flight and gate scores require all three signals and the receiver.',
    'In a narrow window, click the play view, release the mouse, then board from the rooftop button. Check the flight prompt wraps without losing the boost cue.'
  ]],
  Dogfight: ['Dogfight','Oscar · weapons · repair','Dogfight/Generated/Dogfight.unity',[
    'Check the selected hull and two wing mounts from chase and cockpit views. Roll, dodge, hit with both lasers, charge breath, take damage and repair while steering.',
    'Spell under live flight control. Verify target, hit and repair cues with a reduced HUD and no autopilot. Check sustained combat p95 below 33 ms outside capture.',
    'Run SD-095 separately on WebGPU and WebGL2. Compare the 11-case baseline, 20 selected cases and four event checkpoints against the matching backend. Check framing separately.',
    'Check the Unity Dogfight stamp first. Tap Q then E separately in chase view, steer through each roll and repeat with zoom engaged mid-roll. Watch the wing and travel turn the same way with a level horizon and a clean exit. Repeat with the controller, reduced motion and after a pause.'
  ]],
  LaunchLab: ['Launch Lab','Pad · flight sequence · skip','LaunchLab/Generated/LaunchLab.unity',[
    'Watch the insert and live Timeline. Try early skip, pause, resume and replay. Test missing video. The live fallback reaches the handoff without losing input.',
    'Compare launch pose, speed and sound at the transition. Measure handoff cost separately from steady flight.',
    'Use reduced motion at 640 × 360 and 800 × 600. Keep the dragon in view with and without stats. Pause before and after a skip. Skip should disappear during handoff and stay hidden in flight.'
  ]],
  OrbitLab: ['Orbit Lab','Additive scene · steering · replay','LaunchLab/Generated/OrbitLab.unity',[
    'Enter from Launch Lab by watching and skipping. Wait for readiness, then assert one control transfer with continuous velocity, pose and camera.',
    'Steer, boost, pause and replay. Confirm orbit is visible in its own take, with a separate timing sample and the same build ID as launch.',
    'Hold A and D through the cut or resume. Release just one, then repeat with W and S and a key against the stick. Fly straight until all are released. Check the prompt clears and a fresh turn and boost work after replay.'
  ]]
};

const [home,town,play,arena,relay,fight,launch,orbit] = Object.keys(routes);
const all=Object.keys(routes), movement=[play,arena,relay], ascent=[launch,orbit];
export const reviews=[
  [home],[home,town],[home,town],all,
  [home,...movement],[home,town],[town],[town,relay],
  movement,[arena,play],[arena,home],[arena],
  [home,launch,fight],ascent,[fight],[fight,relay],
  [home],[home,...ascent],all,[home,fight],
  [home,town,relay],all,all,all
];
export const menuNames=['First Contact','Map and travel','Mission rehearsal','Full campaign',
  'Family and suits','House and backyard','Neighborhood and van','Destinations and planets',
  'Movement and camera','Suit powers','Family teamwork','Ground encounters',
  'Dragon workshop','Flight and landing','Space combat and repair','Tunnel Run',
  'Story and dialogue','Cinematic transitions','Music and sound','Learning and assistance',
  'Save and recovery','Art and asset approval','Device and comfort','Build and release'];

export const roots=['unity/SpaceDragon/Assets/','assets/game/','assets/source/','public/assets/','unity/SpaceDragon/StoryData/'];
export function route(path) {
  const root=roots.find(s=>path.startsWith(s));
  if(!root || path.endsWith('.meta')) return;
  const p=path.slice(root.length).replace(/^SpaceDragon\//,'');
  const assign=(label,...ids)=>({label,ids});
  if (root===roots[4] || /^Runtime\/Story\//.test(p)) return assign('Chapter one, The Hum',home);
  if (root===roots[0]) {
    // Story hosts every route. Check before the ship rule, as the title also
    // has an Oscar picture and is shared with the other seven scenes.
    // The code word and What's new panel start themselves in every player.
    if (/^(?:Editor|Runtime)\/BuildStamp\//.test(p)) return assign('Build stamp & what’s new',...all);
    if (/^(?:(?:Editor|Runtime)\/FrontDoor\/|Campaign\/Core\/(?:FrontDoorCampaign|DoorMenu)\.cs$)/.test(p))
      return assign('Story title, saves & scene changes',...all);
    if (/^(TownDrive|WebGLTemplates\/TownDrive)\//.test(p)) {
      const label=[
        [/Garden|Nursery|Fragment|Storefront|Parking/i,'Garden center & pickup'],
        [/Cabin|Minivan|drive\.car\.|Cockpit|Fleet|Boarding|Ride|Vehicle/i,'Van & cockpit'],
        [/Foliage|Palm|Hedge|Plant|Vegetation|Tree|Wildlife/i,'Planting & wildlife'],
        [/Pedestrian|Traffic/i,'Traffic & pedestrians'],
        [/Residential|Roof|Home-|Stucco|Departure/i,'Houses & departure'],
        [/Junction|Road|Chunk|Signal|Intersection/i,'Roads & crossings'],
        [/Surface|Material|Texture|Lighting|Daylight|\.shader/i,'Surfaces & lighting']
      ].find(([pattern])=>pattern.test(p))?.[1];
      return assign(label||'Town scene & journey',town);
    }
    if (/(^|\/)Dogfight(\/|Bridge)/.test(p) || /Oscar/.test(p)) {
      if (/Audio|\.wav$/i.test(p)) return assign('Combat sound',fight);
      if (/Oscar/i.test(p)) return assign('Oscar hull & equipment',fight);
      if (/Dragon|Violet|Heroic|Wing/i.test(p)) return assign('Flight models & wings',fight);
      if (/Planet|EnvironmentArt|Asteroid|Nebula|Stars/i.test(p)) return assign('Orbit scenery',fight);
      return assign('Combat, HUD & hazards',fight);
    }
    if (/LaunchLab|LaunchSession|LaunchPresentation/.test(p))
      return assign(/Orbit/.test(p)?'Orbit handoff':'Launch & playback',...ascent);
    if (/^(Playground|Traversal)\//.test(p)) {
      if (/Arena/.test(p)) return assign('Stealth & assistance',arena);
      if (/Relay/.test(p)) return assign('District & signals',relay);
      if (/PlaygroundGame|PlaygroundSession/.test(p)) return assign('Playset & movement',play,relay);
      if (/LukePlaygroundScene|PlaygroundCoreTests|LukePlaygroundData/.test(p))
        return assign('Playset & movement',play);
      return assign('Shared movement & avatar',...movement);
    }
    if (/^Campaign\//.test(p)) return assign('Campaign memory',home,town,relay);
    if (p==='Editor/SpaceDragonWebStory.cs') return assign('WebGL chapter files',home);
    if (p==='Editor/SpaceDragonCloud.cs') return assign('Cloud export',home,town,fight);
    if (p.startsWith('Runtime/OfflineFilm/')) return assign('Windows gameplay recording',home,town,fight);
    if (p.startsWith('Runtime/NightShift/') || p==='Editor/NightShiftImport.cs' || /NightShiftSlots/.test(p))
      return assign('Night-shift switches',home,town,fight);
    if (/^Generated\/|^Imported\/|Contact|PodPresentation|PodMaterial|WebGLTemplates\/SpaceDragon|SpaceDragonBridge/.test(p))
      return assign(/pod|signal|projection/i.test(p)?'Pod, SOS & projection':'Opening & house',home);
    if (/^PhaseZeroProbe|^Plugins\/|^DefaultVolume|^UniversalRender|^Editor\/Gltf|\.asmdef$/.test(p))
      return assign('Shared renderer & instrumentation',...all);
    throw Error('Assign a test environment for '+path);
  }
  if (/^(drive|town-drive)\//.test(p)) return assign('Town comparison',town);
  if (/^playground\//.test(p)) return assign('Traversal comparison',...movement);
  if (/^pod\//.test(p)) return assign('Pod comparison',home);
  if (/^(dogfight|dragons|environments\/near-orbit)/.test(p)) return assign('Flight reference',fight);
  if (/^cinematics/.test(p)) return assign('Launch inserts',...ascent);
  // Night-shift stand-ins. Every one is switched off, so these routes say where to look once one is on.
  if (/^night-shift\//.test(p)) {
    if (/\/(traffic|sedan|van|cars)\b/.test(p)) return assign('Night-shift traffic, off',town);
    if (/\/fighter\b/.test(p)) return assign('Night-shift fighter, off',fight);
    if (/\/(sofa|tv|desk|shelves|furniture)\b/.test(p)) return assign('Night-shift furniture, off',home);
    return assign('Night-shift switches',home,town,fight);
  }
  if (/^audio\//.test(p)) {
    if (/sonniss|dragon_cruise|dragon_thruster/i.test(p)) return assign('Flight sound bank',fight,launch);
    if (/luke_|parry|paul_|maria_|luna_|lyla_/.test(p)) return assign('Suit sound bank',home,arena);
    if (/dragon_awaken|portal_open/.test(p)) return assign('Assembly & travel sound',home,launch);
    return assign('Signal & suit sound bank',home);
  }
  if (['manifest.json','README.md'].includes(p)) return assign('Export index',...all);
  throw Error('Assign a test environment for '+path);
}
