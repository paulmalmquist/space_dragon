"""Destructive fixtures live exclusively in temporary directories."""
import copy
from pathlib import Path
import shutil
from tempfile import TemporaryDirectory
import unittest

import numpy as np

from facts import GAME, check, brief_for, array, inspect
from judge import REPORT, decide, qualify, report_for, write
from shift import MODEL, SLOTS, read, effective, rollback, performance, build, scan_input, verdict


class Rejection(unittest.TestCase):
    def setUp(self):
        self.temp = TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.work = Path(self.temp.name)
        self.slot = 'home.sofa'
        self.brief = brief_for(self.slot)
        self.folder = self.work/'model'
        shutil.copytree(GAME/'v1/sofa',self.folder)
        self.gltf = self.folder/'lod0.gltf'
        self.buf = self.gltf.with_suffix('.bin')
        self.initial = SLOTS.read_bytes()
        self.original = (GAME/'v1/sofa/lod0.bin').read_bytes()
        self.live = read(SLOTS)
        self.live['enabled'] = True
        self.live['slots'][0].update(version=1,previous=0)

    def tearDown(self):
        self.assertEqual(self.initial, SLOTS.read_bytes())
        self.assertEqual(self.original, (GAME/'v1/sofa/lod0.bin').read_bytes())
        self.assertFalse(read(SLOTS)['enabled'])
        self.assertTrue(all(row['version']==0 for row in read(SLOTS)['slots']))

    def rejected(self, reason):
        def resolve(slot, version):
            return check(slot,self.folder)
        with self.assertRaisesRegex(ValueError, reason):
            resolve(self.slot,1)
        self.assertEqual(0,effective(self.live,self.slot,resolve))

    def test_missing_license(self):
        (self.folder/'license.json').unlink()
        self.rejected('missing license record')

    def test_wont_open(self):
        self.gltf.write_bytes(b'{bad')
        self.rejected('unreadable model')

    def test_missing_resource(self):
        self.buf.unlink()
        self.rejected('missing or linked file')

    def test_reject_480000_triangles(self):
        # Substantially oversample the existing upholstery by successively
        # bisecting faces. Preserve the original silhouette and four feet.
        doc, blob = read(self.gltf), bytearray(self.buf.read_bytes())
        p = doc['meshes'][0]['primitives'][0]
        ind = array(doc,blob,p['indices'],'SCALAR').ravel().reshape(-1,3).astype('<u4')
        attrs = {k:array(doc,blob,v,'VEC2' if k.startswith('TEX') else 'VEC3').copy()
                 for k,v in p['attributes'].items()}
        other = sum(doc['accessors'][m['primitives'][0]['indices']]['count']//3 for m in doc['meshes'][1:])
        while len(ind)<480000-other:
            n = min(len(ind), (480000-other-len(ind))//2)
            i,j,k = ind[:n].T
            c = np.arange(n,dtype='<u4')+len(attrs['POSITION'])
            for key,v in attrs.items():
                center = (v[i]+v[j]+v[k])/3
                if key=='NORMAL':
                    center /= np.linalg.norm(center,axis=1,keepdims=True)
                attrs[key] = np.concatenate((v,center))
            ind = np.concatenate((ind[n:],np.stack([i,j,c],1),np.stack([j,k,c],1),np.stack([k,i,c],1)))
        self.assertEqual(480000,len(ind)+other)
        for accessor, data in [(p['indices'],ind.flatten())]+[(p['attributes'][a],v) for a,v in attrs.items()]:
            a = doc['accessors'][accessor]
            bv = doc['bufferViews'][a['bufferView']]
            bv.update(byteOffset=len(blob),byteLength=data.nbytes)
            blob.extend(data.tobytes())
            a.update(count=len(data), componentType=5125 if data.ndim==1 else 5126)
        doc['buffers'][0]['byteLength']=len(blob)
        self.buf.write_bytes(blob)
        write(self.gltf,doc)
        self.rejected('triangle limit')

    def test_scale_plus_twenty_percent(self):
        doc, blob = read(self.gltf), bytearray(self.buf.read_bytes())
        for mesh in doc['meshes']:
            for p in mesh['primitives']:
                a = array(doc,blob,p['attributes']['POSITION'],'VEC3')
                a *= 1.20
        self.buf.write_bytes(blob)
        self.rejected('wrong size')

    def test_open_seam(self):
        doc = read(self.gltf)
        acc = doc['accessors'][doc['meshes'][0]['primitives'][0]['indices']]
        acc['count'] -= 3
        write(self.gltf,doc)
        self.rejected('hole or non-manifold|loose or invalid vertex')

    def test_detached_foot(self):
        doc, blob = read(self.gltf), bytearray(self.buf.read_bytes())
        p = doc['meshes'][1]['primitives'][0]
        foot = array(doc,blob,p['attributes']['POSITION'],'VEC3')
        foot[:,1] += .967
        foot[:,2] += .47 - foot[:,2].mean()
        self.buf.write_bytes(blob)
        self.rejected('loose component')

    def test_protected(self):
        for key in ('family','face','suit','dragon','home.stairs','road','sign','owner.pick','home.sofa/../dragon'):
            with self.assertRaisesRegex(ValueError,'protected'):
                build(key,'build',None,self.work)
            self.assertEqual(0,effective(self.live,key,lambda *_:True))

    def test_paid_socket_and_broken_scan_record(self):
        with self.assertRaisesRegex(ValueError,'generator disabled'):
            build(self.slot,'generate',None,self.work)
        write(self.folder/'license.json',dict(id='i',license='unknown'))
        with self.assertRaisesRegex(ValueError,'unlicensed scan'):
            scan_input(self.folder)

    def test_slow_scene_simulated(self):
        passed = check(self.slot,self.folder)
        self.assertTrue(passed)
        for frames in ([25]*100,[33]*100):
            with self.assertRaisesRegex(ValueError,'scene too slow'):
                performance([23]*100,frames,410,512)
        with self.assertRaisesRegex(ValueError,'memory'):
            performance([23]*100,[24]*100,513,512)
        self.assertEqual(24,performance([23]*100,[24]*95+[60]*5,512,512))

    def test_undo_and_global_off(self):
        trial = self.work/'list.json'
        self.live['slots'][1]['version'] = 1
        write(trial,self.live)
        def selected(slot):
            return effective(read(trial),slot,lambda *_:True)
        self.assertEqual(1,selected(self.slot))
        rollback(trial,self.slot)
        self.assertEqual(0,selected(self.slot))
        self.assertEqual(1,selected('home.tv'))
        rollback(trial)
        self.assertEqual(0,selected('home.tv'))
        self.assertEqual(1,read(trial)['slots'][1]['version'])

    def test_judges(self):
        votes = read(REPORT/'votes.json')
        self.assertEqual([10,10],qualify(votes,MODEL))
        for key,terms in [('victorian','ornate|tuft|carved'),('ridges','ribs|groove|ridges')]:
            ok,why = decide(votes,MODEL,key,votes['pairs'][key])
            self.assertFalse(ok)
            self.assertRegex(why,terms)
        with self.assertRaisesRegex(ValueError,'fresh exam'):
            qualify(votes,'changed model')
        with self.assertRaisesRegex(ValueError,'fresh views'):
            decide(votes,MODEL,self.slot,'other pixels')
        bad = copy.deepcopy(votes)
        bad['sessions'][1]['exam']['01']=['a','a']
        self.assertEqual(9,qualify(bad,MODEL)[1])
        bad['sessions'][1]['exam']['02']=['a','b']
        with self.assertRaisesRegex(ValueError,'exam failed'):
            qualify(bad,MODEL)
        bad = copy.deepcopy(votes)
        bad['sessions'][1]['session']=bad['maker']
        with self.assertRaisesRegex(ValueError,'fresh exam'):
            qualify(bad,MODEL)

    def test_changed_asset_and_views(self):
        votes = read(REPORT/'votes.json')
        pictures = self.work/'views'
        shutil.copytree(REPORT/'views/sofa',pictures)
        (pictures/'after.jpg').write_bytes((pictures/'before.jpg').read_bytes())
        with self.assertRaisesRegex(ValueError,'fresh views'):
            verdict(self.slot,self.folder,pictures,votes,MODEL)
        votes['assets'][self.slot] = 'different model'
        with self.assertRaisesRegex(ValueError,'new asset'):
            verdict(self.slot,self.folder,REPORT/'views/sofa',votes,MODEL)

    def test_reader_packet(self):
        from judge import packet, views, decode
        pairs = {self.slot:views(REPORT/'views/sofa')}
        private = packet(pairs,{self.slot:self.brief['brief']},self.work,'view',123)
        responses = {}
        for turn in (1,2):
            root = self.work/f'view{turn}'
            manifest = read(root/'input.json')
            for token, item in manifest.items():
                self.assertEqual(set(item),{'brief','L','R'})
                for side in ['L','R']:
                    self.assertEqual(len(item[side]),2)
                    for image in item[side]:
                        self.assertNotIn('after',image)
                        self.assertNotIn('before',image)
                    if (root/item[side][0]).read_bytes()==pairs[self.slot][1][0].read_bytes():
                        responses[token]=['both',side,side,'Fixture for swapped file order']
        self.assertNotEqual(responses['1-01'][1],responses['2-01'][1])
        votes = decode(private,responses)
        self.assertTrue(all(v[1:3]==['b','b'] for v in votes[self.slot]))
        with self.assertRaisesRegex(ValueError,'incomplete'):
            decode(private,{})

    def test_local_reader_command(self):
        # Test transport only. Never start a paid process in a unit test.
        from unittest.mock import patch
        from codex_reader import assess
        from judge import packet, views
        pairs = {self.slot:views(REPORT/'views/sofa')}
        packet(pairs,{self.slot:self.brief['brief']},self.work,'view',123)
        folder = self.work/'view1'
        payload = dict(stage='votes',session='fixture',model='unit-test',
                       rubric='Compare',pairs=read(folder/'input.json'))
        def stub(args, **kw):
            self.assertEqual(args.count('--image'),4)
            self.assertEqual(args[args.index('--sandbox')+1],'read-only')
            self.assertNotIn('before.jpg',kw['input'])
            self.assertNotIn('after.jpg',kw['input'])
            self.assertNotIn(self.slot,kw['input'])
            self.assertEqual(len(list(kw['cwd'].glob('*.jpg'))),4)
            schema = read(Path(args[args.index('--output-schema')+1]))
            self.assertEqual(schema['required'],['1-01'])
            write(Path(args[args.index('--output-last-message')+1]),
                  {'1-01':dict(identity='both',realism='tie',context='tie',reason='transport test')})
        with patch('codex_reader.shutil.which',return_value='codex'), patch('codex_reader.subprocess.run',side_effect=stub):
            result = assess(payload,folder)
        self.assertEqual(result['answers']['1-01'],['both','tie','tie','transport test'])

    def test_invalid_manifest(self):
        self.live['slots'][1]['name']=self.slot
        self.assertEqual(effective(self.live,self.slot,lambda *_: True),0)

    def test_order_flip_and_tie(self):
        votes = read(REPORT/'votes.json')
        for choice in ('a','tie'):
            for s in votes['sessions']:
                s['votes'][self.slot] = [['both','b','b','clear'],['both',choice,'b','changed']]
                if choice=='tie':
                    s['votes'][self.slot][0][1]='tie'
            passed,reason = decide(votes,MODEL,self.slot,votes['pairs'][self.slot])
            self.assertFalse(passed)
            self.assertIn('order flip' if choice=='a' else 'realism', reason)



class SecondBatch(unittest.TestCase):
    """The gold fighter, the sedan and the van. Different readers, so a different exam and their own votes."""
    slots = ('dogfight.fighter', 'traffic.sedan', 'traffic.van')

    def setUp(self):
        self.report = report_for(brief_for(self.slots[0]))
        self.votes = read(self.report/'votes.json')

    def judged(self, slot, votes):
        name = brief_for(slot)['id']
        return verdict(slot, GAME/'v1'/name, self.report/'views'/name, votes, votes['model'])

    def test_each_one_won_its_own_vote(self):
        for slot in self.slots:
            found = self.judged(slot, self.votes)
            self.assertEqual('CANDIDATE', found['result'], found['reason'])

    def test_the_wrong_car_was_turned_down(self):
        won, why = decide(self.votes, self.votes['model'], 'decoy', self.votes['pairs']['decoy'])
        self.assertFalse(won)
        self.assertIn('outside brief', why)

    def test_votes_never_carry_over(self):
        with self.assertRaisesRegex(ValueError, 'new asset'):
            self.judged('traffic.sedan', read(REPORT/'votes.json'))

    def test_glass_stays_flat_in_the_lighter_copies(self):
        # Simplifying once blurred the hard edges, and every far-away window reflected like crumpled foil.
        for name in ('sedan', 'van'):
            for level in (0, 1, 2):
                path = GAME/'v1'/name/f'lod{level}.gltf'
                doc, blob = read(path), path.with_suffix('.bin').read_bytes()
                for part in (p for m in doc['meshes'] for p in m['primitives']
                             if doc['materials'][p['material']]['name'] == 'drive.traffic.glass'):
                    points, normals = (array(doc, blob, part['attributes'][k], 'VEC3') for k in ('POSITION', 'NORMAL'))
                    faces = array(doc, blob, part['indices'], 'SCALAR').reshape(-1, 3)
                    a, b, c = points[faces].astype(float).transpose(1, 0, 2)
                    across = np.cross(b-a, c-a)
                    area = np.linalg.norm(across, axis=1)
                    lean = np.einsum('ij,ikj->ik', across/area[:, None], normals[faces]).min(axis=1)
                    self.assertGreater(area[lean > .8].sum()/area.sum(), .97, f'{name} level {level}')

    def test_racks_and_spoilers_land_on_the_cars(self):
        # The first van's rails were in the wrong place, and the game's ladders would have hung in the air.
        for slot in ('traffic.sedan', 'traffic.van'):
            brief = brief_for(slot)
            path = GAME/'v1'/brief['id']/'lod0.gltf'
            inspect(path, brief)
            for wrong in (dict(brief['mounts'][0], x=.93), dict(brief['mounts'][0], y=[2.5, 2.6])):
                with self.assertRaisesRegex(ValueError, 'would not sit'):
                    inspect(path, dict(brief, mounts=[wrong]))

    def test_brake_lights_are_a_part_of_their_own(self):
        with TemporaryDirectory() as folder:
            car = Path(folder)/'van'
            shutil.copytree(GAME/'v1/van', car)
            doc = read(car/'lod0.gltf')
            brakes = next(m for m in doc['meshes'] if m['name'] == 'drive.traffic.brake')
            doc['meshes'].remove(brakes)
            next(m for m in doc['meshes'] if m['name'] == 'drive.traffic.rubber')['primitives'] += brakes['primitives']
            doc['nodes'] = [{'name': m['name'], 'mesh': i} for i, m in enumerate(doc['meshes'])]
            doc['scenes'][0]['nodes'] = list(range(len(doc['nodes'])))
            write(car/'lod0.gltf', doc)
            with self.assertRaisesRegex(ValueError, 'brake lights share a part'):
                inspect(car/'lod0.gltf', brief_for('traffic.van'))


if __name__=='__main__':
    unittest.main()
