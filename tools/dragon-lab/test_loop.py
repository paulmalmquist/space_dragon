"""Local contract tests without a network, Blender or a billable judge."""
import copy
import unittest
import tempfile
from pathlib import Path
from loop import BASE, BEGIN, DEFAULT, book, proposal, advance, validate, inspect_glb, j
from ballot import evidence, KEY

class LabTest(unittest.TestCase):
    def setUp(self):
        self.state=copy.deepcopy(DEFAULT)
        self.job=book(self.state,'2026-12-24',BEGIN)
    def test_ship_only(self):
        for extra in ({'body':1},{'rig':True},{'protected':False},{'vanes':21},
                      {'sweep':float('nan')},{'pitch':True},{'rough':.01},{'plates':False}):
            with self.assertRaises(ValueError):
                validate(dict(BEGIN,**extra))
    def test_first(self):
        self.assertEqual(proposal(DEFAULT),BEGIN)
        self.assertEqual(validate(BASE),BASE)
    def test_rotation_and_rejection(self):
        s=advance(self.state,self.job,{'kept':True},'Specular glare on a wing.')
        self.assertEqual((s['current'],s['version'],s['previous']),(BEGIN,1,BASE))
        trial=proposal(s)
        self.assertEqual(len(set(trial.items())-set(BEGIN.items())),1)
        self.assertEqual(proposal(s,{'rough':.38})['rough'],.38)
        h=advance(s,book(s,'2026-12-25',trial),{'kept':False},'A visible seam.')
        self.assertEqual((h['current'],h['previous'],h['version']),(BEGIN,BASE,1))
        self.assertNotEqual(proposal(h),trial)
        with self.assertRaises(ValueError):
            book(h,'2026-12-26',trial)
    def test_duplicates_pause_race(self):
        for s in [dict(self.state,enabled=False),dict(self.state,last='2026-12-24')]:
            with self.assertRaises(ValueError):
                book(s,'2026-12-24',BEGIN)
        with self.assertRaises(ValueError):
            advance(dict(self.state,version=2),self.job,{'kept':True},'test')
    def test_blind_decisions(self):
        exam={k:[v[0]]*2 for k,v in j.CASES.items()}
        vote=['both','b','b','More realistic and consistent.']
        def sample():
            return {'model':'test','maker':'maker','examSource':j.digest(j.HERE/'exam.py'),
                'examImages':j.EXAM,'rubric':j.RUBRIC,'pairs':{KEY:'current'},
                'sessions':[{'session':x,'exam':dict(exam),'votes':{KEY:[list(vote),list(vote)]}} for x in '12']}
        def decide(r):
            return j.decide(r,'test',KEY,'current')[0]
        self.assertTrue(decide(sample()))
        for idx,choice in [(0,'neither'),(1,'tie'),(2,'a')]:
            r=sample()
            r['sessions'][1]['votes'][KEY][1][idx]=choice
            self.assertFalse(decide(r))
            r['sessions'][1]['votes'][KEY][0][idx]=choice
            self.assertFalse(decide(r))
        for case in ('repeat','exam','stale'):
            r=sample()
            if case=='repeat': r['sessions'][1]['session']='1'
            if case=='exam': r['sessions'][0]['exam']={'01':['a','a']}
            if case=='stale': r['pairs'][KEY]='other'
            with self.assertRaises(ValueError):
                decide(r)
    def test_changed_content(self):
        with tempfile.TemporaryDirectory() as td:
            root=Path(td)
            for x in ('original','first'): (root/x).mkdir()
            f=root/'first'/'pods.glb'
            f.write_bytes(b'x'*64)
            old=evidence(root)
            f.write_bytes(b'y'*64)
            self.assertNotEqual(evidence(root),old)
            with self.assertRaises(ValueError):
                inspect_glb(f,[])
if __name__=='__main__':
    unittest.main()
