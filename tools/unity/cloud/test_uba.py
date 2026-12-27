"""Offline v2 fixtures. No service account or Unity Editor required."""
import contextlib
from datetime import datetime, timedelta, timezone
import io
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import Mock, patch
from urllib.error import HTTPError
import zipfile

import uba


def response(data, status=200, **headers):
    body = io.BytesIO(data if isinstance(data, bytes) else json.dumps(data).encode())
    body.status = status
    body.headers = headers
    return body


def client():
    api = uba.Unity(dict(zip(uba.CONFIG, ["key-id", "TopSecret", "org-example", "project-example"])))
    api.http.open = Mock()
    return api


class Logs(unittest.TestCase):
    def test_redacted_and_deduplicated(self):
        api = client()
        line = b"C:\\Users\\private\\Assets\\Game.cs(7,3): error CS0246: 'UnityEditor' ::error::\n"
        data = (b"Authorization: Basic private\n" + line * 2 +
                b"error CS0220: 'TopSecret'\nerror CS0270: https://example.org/?sig=secret\n")
        api.http.open.side_effect = [response(data) for _ in range(3)]
        with contextlib.redirect_stdout(io.StringIO()) as out:
            uba.logs(api)
        self.assertEqual(out.getvalue().count("Game.cs:7:3 CS0246 UnityEditor"), 3)
        self.assertNotRegex(out.getvalue(), "private|::|TopSecret|https|secret")
        for i, call in enumerate(api.http.open.call_args_list, 1):
            req = call.args[0]
            self.assertEqual(req.full_url, uba.API + api.builds + f"/{i}/log?redirect=none&withHtml=false")
            self.assertEqual(req.get_method(), "GET")
            self.assertEqual(req.get_header("Authorization"), api.auth)

    def test_continues_after_error(self):
        api = client()
        api.http.open.side_effect = HTTPError("private", 403, "private", {}, None)
        with contextlib.redirect_stdout(io.StringIO()) as out, self.assertRaises(uba.Stop):
            uba.logs(api)
        self.assertEqual(api.http.open.call_count, 3)
        self.assertNotIn("private", out.getvalue())

    @patch("uba.time.sleep")
    def test_rate_limited_log_read_honors_retry_after(self, sleep):
        api = client()
        api.http.open.side_effect = [
            HTTPError("private", 429, "private", {"Retry-After": "49"}, None),
            response(b"Game.cs(1,2): error CS0246: 'UnityEditor'"),
        ]
        with contextlib.redirect_stdout(io.StringIO()):
            uba.diagnostics(api, 1)
        sleep.assert_called_once_with(49)

    def test_failed_submission_never_repeats(self):
        api = client()
        api.http.open.side_effect = HTTPError("private", 503, "private", {}, None)
        with self.assertRaises(uba.Stop):
            api.request(api.builds, "POST", {"branch": uba.BRANCH})
        api.http.open.assert_called_once()

    def test_missing_configuration_fails_closed(self):
        with self.assertRaises(uba.Stop):
            uba.Unity({})

    def test_import_status_does_not_disclose_paths_or_identifiers(self):
        api = client()
        api.http.open.side_effect = [response(
            b"Night shift staged home.sofa v1 (three levels, disabled).\n"
            b"Night shift kept traffic.suv at version 0. /private/secret\n"
            b"Night shift kept home.secret at version 0.\n")]
        with contextlib.redirect_stdout(io.StringIO()) as out:
            uba.diagnostics(api, 6)
        self.assertIn("home.sofa staged", out.getvalue())
        self.assertIn("traffic.suv kept", out.getvalue())
        self.assertNotIn("secret", out.getvalue())

    def test_non_compiler_errors_never_print_raw_messages(self):
        api = client()
        api.http.open.side_effect = [response(b"error: wasm-ld undefined symbol TopSecret\n")]
        with contextlib.redirect_stdout(io.StringIO()) as out:
            uba.diagnostics(api, 4)
        self.assertIn("WebGL linker", out.getvalue())
        self.assertNotIn("TopSecret", out.getvalue())


SHA = "abc0" * 10
URL = "https://storage.googleapis.com/example/build.zip?signature=private"


def history(*rows, total=None):
    count = len(rows) if total is None else total
    return response(rows, **{"Content-Range": f"items 0-{len(rows) - 1}/{count}"})


def item(**kwargs):
    return dict({
        "build": 4, "buildtargetid": uba.TARGET, "scmBranch": uba.BRANCH,
        "buildStatus": "success", "requestedRevision": SHA, "lastBuiltRevision": SHA,
        "finished": datetime.now(timezone.utc).isoformat(), "billableTimeInSeconds": 61,
        "links": {"download_primary": {"href": URL}},
    }, **kwargs)


def target(**changes):
    settings = {
        "scm": {"branch": "build/unity-cloud", "subdirectory": "unity/SpaceDragon"},
        "operatingSystemSelected": "windows", "machineTypeLabel": "win11_micro_v1",
        "remoteCacheStrategy": "library", "autoBuild": False,
        "advanced": {"unity": {"preExportMethod": "SpaceDragonCloud.PreExport"}},
    }
    return response({"buildtargetid": uba.TARGET, "platform": "webgl",
                     "enabled": True, "settings": settings | changes})


def targets():
    return [
        response([{"buildtargetid": uba.TARGET}, {"buildtargetid": uba.WINDOWS}]),
    ]


def budget_row(*, date=None, platform="WebGL", free="70", project="150", word="TEST"):
    day = date or datetime.now(timezone.utc).date()
    return f"| Next build | {day} | {platform} | {word} | {free} | {project} |"


def write_budget(path, row):
    path.write_text("## Cloud build budget\n" + row + "\n### Waiting for next cloud build\n", encoding="utf-8")


def budget_file(t, folder, row):
    path = Path(folder) / "quality-loop.md"
    write_budget(path, row)
    patcher = patch.object(uba, "BUDGET", path)
    patcher.start()
    t.addCleanup(patcher.stop)
    return path


def start():
    previous = item(build=1, finished="2001-01-01T00:00:00Z")
    return [target(), *targets(), history(previous), response([item(buildStatus="queued")], 202)]


class Builds(unittest.TestCase):
    def setUp(self):
        self.api = client()
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.output = Path(tmp.name) / "test.zip"
        self.budget = budget_file(self, tmp.name, budget_row())
        self.capture = contextlib.redirect_stdout(io.StringIO())
        self.out = self.capture.__enter__()
        self.addCleanup(self.capture.__exit__, None, None, None)

    def run_build(self, *responses):
        self.api.http.open.side_effect = responses
        uba.build(self.api, SHA, self.output)

    def requests(self):
        return [call.args[0] for call in self.api.http.open.call_args_list]

    @patch("uba.time.sleep")
    def test_single_pinned_submission_and_separate_artifact_request(self, sleep):
        archive = io.BytesIO()
        with zipfile.ZipFile(archive, "w") as zip_file:
            zip_file.writestr("Player/index.html", "game")
        self.run_build(*start(), response(item(buildStatus="started")), response(item()),
                       history(item(build=1), item()), response(archive.getvalue()))
        sleep.assert_called_once()
        requests = self.requests()
        self.assertEqual(requests.pop(), URL)
        self.assertEqual([r.get_method() for r in requests].count("POST"), 1)
        self.assertEqual(json.loads(requests[3].data), {"commit": SHA, "branch": "build/together"})
        self.assertEqual(requests[3].full_url, uba.API + self.api.builds)
        self.assertEqual(self.output.read_bytes(), archive.getvalue())
        self.assertNotIn("signature", self.out.getvalue())

    def test_declines_unsafe_starts_before_posting(self):
        for cases in (
            [target(remoteCacheStrategy="boostdisk")],
            [target(machineTypeLabel="paid")], [target(ccdEnabled=True)],
            [target(), response([{"buildtargetid": "other-target"}])],
            [target(autoBuild=None)],
            [target(), *targets(), history(item(buildtargetid=uba.WINDOWS, billableTimeInSeconds=None))],
            [target(), *targets(), history(item(finished="2026-12-17T08:00:00"))],
            [target(), *targets(), history(item(finished=None))],
            [target(), *targets(), history(item(buildtargetid=uba.WINDOWS), total=2),
             history(item(buildtargetid=uba.WINDOWS), total=2)],
        ):
            with self.assertRaises(uba.Stop):
                self.run_build(*cases)
        self.assertTrue(all(r.get_method() == "GET" for r in self.requests()))

    def test_project_cap_and_reserve_still_apply_with_verified_free_minutes(self):
        for used in (134, 138, 147):
            write_budget(self.budget, budget_row(project=str(uba.LIMIT-used)))
            previous = item(buildtargetid=uba.WINDOWS, billableTimeInSeconds=used*60)
            with self.subTest(used=used), self.assertRaisesRegex(uba.Stop, "reserve"):
                self.run_build(target(), *targets(), history(previous))
        self.assertTrue(all(r.get_method() == "GET" for r in self.requests()))

    def test_missing_unknown_or_expired_budget_never_submits(self):
        yesterday = datetime.now(timezone.utc).date() - timedelta(days=1)
        valid = budget_row()
        for entry in (None, "unverified", valid + "\n" + valid, budget_row(date=yesterday),
                      budget_row(free="Unknown"), budget_row(free="17"), budget_row(free="201"),
                      budget_row(project="149"), budget_row(platform="Windows x64"), budget_row(word="—")):
            with self.subTest(entry=entry), self.assertRaises(uba.Stop):
                if entry is None:
                    self.budget.unlink()
                else:
                    write_budget(self.budget, entry)
                self.run_build(*start()[:3])
        self.assertTrue(all(r.get_method() == "GET" for r in self.requests()))

    def test_organization_minutes_limit_the_deadline_even_with_room_in_the_project(self):
        write_budget(self.budget, budget_row(free="18"))
        self.api.http.open.side_effect = start()[:3]
        self.assertEqual(uba.preflight(self.api, SHA), 15 * 60)

    def test_same_target_today_including_failures_cancellations_and_deleted_builds(self):
        for state in ("success", "failure", "canceled"):
            with self.subTest(state=state), self.assertRaisesRegex(uba.Stop, "UTC day"):
                self.run_build(target(), *targets(),
                               history(item(buildtargetid=uba.WINDOWS), total=2),
                               history(item(buildStatus=state, deleted=True, requestedRevision="0"*40), total=2))
        self.assertTrue(all(r.get_method() == "GET" for r in self.requests()))

    def test_previous_failed_revision_cannot_be_retried_tomorrow(self):
        failed = item(buildStatus="failure", finished="2001-01-01T00:00:00Z")
        with self.assertRaisesRegex(uba.Stop, "Lenovo"):
            self.run_build(target(), *targets(), history(failed))
        self.assertTrue(all(r.get_method() == "GET" for r in self.requests()))

    @patch("uba.time.sleep")
    def test_slot_taken_while_waiting_for_the_queue(self, sleep):
        with self.assertRaisesRegex(uba.Stop, "UTC day"):
            self.run_build(target(), *targets(), history(item(buildStatus="queued")), history(item()))
        sleep.assert_called_once()
        self.assertTrue(all(r.get_method() == "GET" for r in self.requests()))

    def test_automatic_target_reports_instead_of_modifying_it(self):
        with self.assertRaisesRegex(uba.Stop, "Paul"):
            self.run_build(target(autoBuild=True))
        self.assertEqual([r.get_method() for r in self.requests()], ["GET"])

    def test_combines_windows_hosted_targets_and_counts_deleted_builds(self):
        self.api.http.open.side_effect = [
            history(item(buildtargetid="first-contact-windows-x64", deleted=True), total=3),
            history(item(), item(build=1, finished="2001-01-01T00:00:00Z"), total=3),
        ]
        self.assertEqual(uba.remaining(self.api), 146)
        self.assertIn("_all/builds?showDeleted=true", self.requests()[0].full_url)
        self.assertIn("page=2", self.requests()[1].full_url)

    def test_inspect_reports_active_build_and_previous_history(self):
        self.api.http.open.side_effect = [history(item(buildStatus="started"), item(build=3))]
        with self.assertRaises(uba.Stop):
            uba.remaining(self.api, report=True)
        self.assertIn("#4 · abc0abc0abc0 · started", self.out.getvalue())
        self.assertIn("#3 · abc0abc0abc0 · success", self.out.getvalue())

    def test_cancel_only_our_build_on_wrong_revision(self):
        with self.assertRaises(uba.Stop):
            self.run_build(*start(), response(item(requestedRevision="0"*40)), response(b"", 204))
        last = self.requests()[-1]
        self.assertEqual(last.get_method(), "DELETE")
        self.assertEqual(last.full_url, uba.API + self.api.builds + "/4")

    @patch("uba.time.monotonic", side_effect=[0, 0, 2200])
    def test_cancel_on_timeout(self, _):
        with self.assertRaises(uba.Stop):
            self.run_build(*start(), response(b"", 204))
        self.assertEqual(self.requests()[-1].get_method(), "DELETE")

    @patch("uba.time.sleep")
    def test_busy_rechecks_cap_before_submission(self, sleep):
        with self.assertRaises(uba.Stop):
            write_budget(self.budget, budget_row(project="1"))
            self.run_build(target(), *targets(), history(item(buildStatus="started", buildtargetid=uba.WINDOWS)),
                           history(item(buildtargetid=uba.WINDOWS, billableTimeInSeconds=149*60)))
        sleep.assert_called_once()
        self.assertTrue(all(r.get_method() == "GET" for r in self.requests()))

    @patch("uba.time.monotonic", side_effect=[0, 901])
    def test_busy_timeout_never_touches_existing_run(self, _):
        with self.assertRaises(uba.Busy):
            self.run_build(target(), *targets(), history(item(buildStatus="started")))
        self.assertTrue(all(r.get_method() == "GET" for r in self.requests()))

    @patch("uba.time.sleep")
    def test_empty_queued_revision_and_temporary_failure_do_not_cancel(self, sleep):
        with self.assertRaises(uba.Stop):
            self.run_build(*start(), response(item(buildStatus="queued", scmBranch=None,
                                                   requestedRevision=None)),
                           HTTPError("private", 503, "private", {}, None),
                           response(item(buildStatus="canceled")), history(item()))
        self.assertEqual(sleep.call_count, 2)
        self.assertNotIn("DELETE", [r.get_method() for r in self.requests()])
        self.assertEqual([r.get_method() for r in self.requests()].count("POST"), 1)

    def test_false_success_does_not_download(self):
        with self.assertRaises(uba.Stop):
            self.run_build(*start(), response(item(lastBuiltRevision="0"*40)), history(item()))
        self.assertFalse(self.output.exists())

    def test_storage_redirects_are_revalidated_without_credentials(self):
        redirect = HTTPError("private", 302, "private", {"Location": "https://example.org/"}, io.BytesIO())
        self.api.http.open.side_effect = [redirect]
        with self.assertRaisesRegex(uba.Stop, "storage provider"):
            uba.open_archive(self.api, URL)
        self.assertEqual(self.requests(), [URL])

    def test_internal_download_uses_only_the_selected_project_then_drops_authorization(self):
        link = {"href": "https://example.org/other/not-a-filename", "redirect": True}
        artifact = {"primary": True, "files": [{"filename": "Player.zip", "redirect": True}]}
        plastic = "https://download.plasticscm.com:8087/archive?signature=private"
        source = HTTPError("private", 303, "private", {}, io.BytesIO(json.dumps(plastic).encode()))
        self.api.http.open.side_effect = [response([artifact]), source, response(b"not zip")]
        with self.assertRaises(zipfile.BadZipFile):
            uba.download(self.api, item(links={"download_primary": link}), SHA, self.output)
        metadata, req, signed = self.requests()
        self.assertEqual(metadata.full_url, uba.API + self.api.builds + "/4/artifacts?internalUrls=false")
        self.assertEqual(req.full_url, uba.API + self.api.builds + "/4/download/Player.zip")
        self.assertEqual(signed, plastic)
        self.assertNotIn("signature", self.out.getvalue())

    def test_unexpected_host_never_requested(self):
        with self.assertRaises(uba.Stop):
            uba.download(self.api, item(links={"download_primary": {"href": "https://example.org/"}}),
                         SHA, self.output)
        self.api.http.open.assert_not_called()

    def test_fetch_only_reads_one_verified_build_and_cleans_up_bad_zip(self):
        previous = item(scmBranch="build/unity-cloud")
        del previous["requestedRevision"]
        self.api.http.open.side_effect = [response(previous), response(b"no player")]
        with self.assertRaises(zipfile.BadZipFile):
            uba.fetch(self.api, SHA, self.output, 4)
        req, storage = self.requests()
        self.assertEqual(req.get_method(), "GET")
        self.assertEqual(req.full_url, uba.API + self.api.builds + "/4")
        self.assertEqual(storage, URL)
        self.assertFalse(self.output.exists())

    def test_fetch_never_accepts_another_commit_or_an_unfinished_build(self):
        self.api.http.open.side_effect = [
            response(item(lastBuiltRevision="0"*40)), response(item(buildStatus="queued"))
        ]
        for _ in range(2):
            with self.assertRaises(uba.Stop):
                uba.fetch(self.api, SHA, self.output, 4)
        self.assertTrue(all(r.get_method() == "GET" for r in self.requests()))


class WindowsReference(unittest.TestCase):
    @staticmethod
    def archive(revision=SHA, omit=None):
        data = io.BytesIO()
        with zipfile.ZipFile(data, "w") as z:
            z.writestr("player/build-code-word.json", json.dumps({"codeWord": "TEST", "commit": revision}))
            for name in ("Game.exe", "UnityPlayer.dll", "Game_Data/globalgamemanagers",
                         "Game_Data/StreamingAssets/Story/motion.sda"):
                if name != omit:
                    z.writestr("player/" + name, b"fixture")
        return data.getvalue()

    def test_matching_export_pins_native_submission_and_checks_the_player(self):
        api = client()
        native = json.load(target())
        native.update(platform="standalonewindows64", buildtargetid=uba.WINDOWS)
        api.http.open.side_effect = [
            response(item()), response(native), *targets(), history(item()),
            response([item(buildtargetid=uba.WINDOWS, buildStatus="queued")], 202),
            response(item(buildtargetid=uba.WINDOWS)), history(item(), item(buildtargetid=uba.WINDOWS)),
            response(self.archive()),
        ]
        with tempfile.TemporaryDirectory() as temp, contextlib.redirect_stdout(io.StringIO()) as out:
            budget_file(self, temp, budget_row(platform="Windows x64", project="148"))
            revision = uba.matching_web_revision(api, 4)
            api.select(uba.WINDOWS)
            uba.build(api, revision, Path(temp) / "native.zip")
        [post] = [args.args[0] for args in api.http.open.call_args_list
                  if not isinstance(args.args[0], str) and args.args[0].get_method() == "POST"]
        self.assertTrue(post.full_url.endswith("/first-contact-windows-x64/builds"))
        self.assertEqual(json.loads(post.data), {"branch": uba.BRANCH, "commit": SHA})
        self.assertIn("Verified TEST · Unity Windows x64", out.getvalue())

    def test_wrong_source_cannot_start_a_native_build(self):
        for wrong in (item(scmBranch="other"), item(buildtargetid=uba.WINDOWS),
                      item(buildStatus="started"), item(lastBuiltRevision="0"*40),
                      item(build=1), item(requestedRevision="")):
            api = client()
            api.http.open.side_effect = [response(wrong)]
            with self.assertRaises(uba.Stop):
                uba.matching_web_revision(api, 4)
            self.assertEqual(api.http.open.call_count, 1)
            self.assertEqual(api.http.open.call_args.args[0].get_method(), "GET")

    def test_wrong_target_does_not_submit(self):
        api = client()
        api.select(uba.WINDOWS)
        api.http.open.side_effect = [target()]
        with self.assertRaises(uba.Stop), contextlib.redirect_stdout(io.StringIO()):
            uba.target_ready(api)

    def test_scene_replays_use_the_same_target_without_submissions(self):
        for scene in ("town-drive", "dogfight"):
            api = client()
            api.select(uba.WINDOWS)
            api.scene = scene
            api.http.open.side_effect = [
                response(item(buildtargetid=uba.WINDOWS)),
                response(self.archive()),
            ]
            with tempfile.TemporaryDirectory() as temp, contextlib.redirect_stdout(io.StringIO()):
                output = Path(temp) / "native.zip"
                with self.assertRaisesRegex(uba.Stop, "older player"):
                    uba.fetch(api, SHA, output, 4)
                self.assertFalse(output.exists())
            request, storage = [call.args[0] for call in api.http.open.call_args_list]
            self.assertEqual(request.get_method(), "GET")
            self.assertTrue(request.full_url.endswith("/first-contact-windows-x64/builds/4"))
            self.assertEqual(storage, URL)

    def test_mismatch_or_incomplete_archive(self):
        for payload in (self.archive("0"*40), self.archive(omit="Game.exe"),
                        self.archive(omit="Game_Data/StreamingAssets/Story/motion.sda")):
            with zipfile.ZipFile(io.BytesIO(payload)) as archive, self.assertRaises(uba.Stop):
                uba.verify_windows(archive, SHA)
