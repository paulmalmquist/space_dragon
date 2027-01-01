"""Offline C# to Python transport proof. No provider account, Unity or media required."""

import base64
import os
from pathlib import Path
import secrets
import struct
import subprocess
import tempfile
import threading

import broker


def main():
    project = Path(__file__).resolve().parent / "proof" / "OscarTransport.csproj"
    calls = []

    def fixture(data, key):
        if "discard-me" in str(data) or "velocity=17" not in data["dynamic_info"]["text"]:
            raise AssertionError("Unexpected context fields")
        line = "Test reply"
        if "messages" in data:
            line = "We're near Earth."
            if "text" in data or data["messages"] != [{"type": "trigger-message", "data": {
                    "trigger_message": "<speak>" + line + "</speak>"}}]:
                raise AssertionError("Malformed game result")
            calls.append("spoken location")
        else:
            calls.append(data["text"])
        pcm = base64.b64encode(struct.pack("<hhh", -16384, 0, 16384)).decode("ascii")
        return dict(
            text="Viera" if len(calls) == 2 else line,
            character_session_id="test",
            events=[
                dict(type="action", data={"action": "Land"}),
                dict(type="audio-data", data=dict(sample_rate=16000, channels=1, audio=pcm)),
            ],
        )

    with tempfile.TemporaryDirectory(prefix="oscar-transport-") as output:
        subprocess.run(["dotnet", "build", str(project), "--artifacts-path", output,
                        "-p:NuGetAudit=false", "--nologo", "-v", "quiet"], check=True)
        assembly = Path(output) / "bin" / project.stem / "debug" / (project.stem + ".dll")
        # Bind before starting the client. Never talk to an existing adult relay.
        with broker.Server(broker.ADDRESS, broker.Handler) as server:
            server.token = secrets.token_hex(32)
            server.session = broker.Session(None, None, interval=0, send=fixture)
            worker = threading.Thread(target=server.serve_forever, daemon=True)
            worker.start()
            try:
                env = {k: v for k, v in os.environ.items() if not k.upper().startswith("CONVAI_")}
                env["OSCAR_LOCAL_TOKEN"] = server.token
                subjects = Path(__file__).with_name("questions.json")
                subprocess.run(["dotnet", str(assembly), str(subjects)], env=env, check=True, timeout=30)
            finally:
                server.shutdown()
                worker.join()
            if (calls != ["Are you scared?", "Are you ready?", "Who are you?", "spoken location"]
                    or server.session.attempts != 4 or server.session.replies != 3):
                raise AssertionError("Unexpected relay counts")
    print("PASS    topics, PCM, context, duplicates, spoiler fallback, recovery, action isolation, exact voice")


if __name__ == "__main__":
    main()
