import unittest

from home import measure
from uba import Stop


class HomeMinute(unittest.TestCase):
    def setUp(self):
        self.data = dict(result="PASS: home sample recorded.", batchMode=False, targetFrameRate=-1, vSyncCount=0,
                         requestedRunSeconds=60, observedRunSeconds=60, homeFrameCount=3000,
                         homeIntervalsMs=[40, 10, 10] + [20] * 2997, homeP95Ms=20, homeWithinBudget=False,
                         snapshot=dict(ready=True, paused=False, podRewardCount=0, podOpened=False,
                                       benchmarkMode=True, benchmarkShot="home", performance=dict(
                                           graphicsApi="Direct3D11", platform="WindowsPlayer",
                                           screenWidth=1366, screenHeight=768)))

    def test_full_reference_run_does_not_need_to_pass_hardware_budget(self):
        self.assertEqual(measure(self.data), (3000, 20, 1))
        self.assertEqual(self.data["homeIntervalsMs"][:3], [40, 10, 10])

    def test_reject_wrong_clock_summary_or_camera(self):
        for change in [dict(batchMode=True), dict(targetFrameRate=60), dict(homeWithinBudget=True),
                       dict(homeFrameCount=300), dict(homeP95Ms=10), dict(observedRunSeconds=59),
                       dict(homeIntervalsMs=[float("nan")] * 3000),
                       dict(snapshot={**self.data["snapshot"], "benchmarkShot": "arrival"})]:
            with self.assertRaises(Stop):
                measure({**self.data, **change})

    def test_private_failure_never_passes_through(self):
        with self.assertRaises(Stop) as error:
            measure(dict(result="FAIL", failure="Home review needs private text"))
        self.assertNotIn("private", str(error.exception))
