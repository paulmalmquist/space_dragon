"""A street prop may be on in the game only while the model there is the one that won its blind vote, and only until the
screenshot judge sees that model score worse than the old shape in a real build.

Needs nothing but Python, so the ordinary checks run it on every push. shift.py checks the shapes as well.
"""
import json
import unittest

from judge import BRIEFS, ROOT, decide, digest, fingerprints, lost, report_for, stamp, views

GAME = ROOT/'assets/game/night-shift'
STREET = {slot: brief for slot, brief in BRIEFS.items() if brief.get('list') == 'street'}


def card(slot):
    return json.loads((GAME/'v1'/STREET[slot]['id']/'license.json').read_text(encoding='utf-8'))


def won(slot, record, folder=None):
    brief = STREET[slot]
    folder = folder or GAME/'v1'/brief['id']
    made = json.loads((folder/'license.json').read_text(encoding='utf-8'))
    changed = [name for name, was in made['files'].items() if digest(folder/name) != was]
    if changed or record['assets'].get(slot) != stamp(made):
        return False, 'changed since the vote'
    pair = fingerprints({slot: views(report_for(brief)/'views'/brief['id'])}, {slot: brief['brief']})[slot]
    return decide(record, record['model'], slot, pair)


class StreetProps(unittest.TestCase):
    def setUp(self):
        self.list = json.loads((GAME/'street.json').read_text(encoding='utf-8'))
        votes = report_for(next(iter(STREET.values())))/'votes.json'
        self.record = json.loads(votes.read_text(encoding='utf-8')) if votes.exists() else None

    def test_the_list_names_each_prop_once(self):
        self.assertEqual(sorted(row['name'] for row in self.list['slots']), sorted(STREET))
        for row in self.list['slots']:
            self.assertIn(row['version'], (0, 1))
            self.assertEqual(row['fallback'], 0)

    def test_every_prop_that_is_on_won_its_vote(self):
        for row in self.list['slots']:
            if row['version']:
                with self.subTest(row['name']):
                    self.assertIsNotNone(self.record, 'nobody has voted yet')
                    self.assertEqual(won(row['name'], self.record), (True, 'both sessions agreed in both orders'))

    def test_no_prop_that_is_on_lost_in_a_real_build(self):
        for row in self.list['slots']:
            if row['version']:
                with self.subTest(row['name']):
                    self.assertFalse(lost(row['name'], card(row['name'])), 'switch it off with shift.py undo')

    def test_only_the_photographed_model_counts_as_lost(self):
        for slot in STREET:
            seen = {slot: {'verdict': 'LOSES', 'model': stamp(card(slot))}}
            self.assertTrue(lost(slot, card(slot), seen))
            self.assertFalse(lost(slot, {**card(slot), 'note': 'rebuilt since'}, seen))
            self.assertFalse(lost(slot, card(slot), {slot: {**seen[slot], 'verdict': 'MIXED'}}))
            self.assertFalse(lost(slot, card(slot), {}))

    def test_a_changed_mind_or_model_is_noticed(self):
        for slot in STREET if self.record else ():
            if not won(slot, self.record)[0]:
                continue
            with self.subTest(slot):
                flipped = json.loads(json.dumps(self.record))
                flipped['sessions'][1]['votes'][slot][1][1] = 'a'
                self.assertFalse(won(slot, flipped)[0])
                other = json.loads(json.dumps(self.record))
                other['assets'][slot] = '0'*64
                self.assertFalse(won(slot, other)[0])


if __name__ == '__main__':
    unittest.main()
