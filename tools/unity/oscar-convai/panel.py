"""VERANDA · Windows adult test panel. No account or network activity on startup."""

import base64
import io
import os
from pathlib import Path
import queue
import re
import secrets
import subprocess
import threading
import tkinter as tk
from tkinter import messagebox
import wave

import broker
import convai_http as api
import create


PLAYER = Path(__file__).resolve().parent.parent / "Play" / "SpaceDragonStory.exe"
DASHBOARD = "https://convai.com/pipeline/dashboard"
FLAGS = ("-oscarCockpit", "-oscarAdult", "-oscarConvai", "-screen-width", "1280",
         "-screen-height", "720", "-screen-fullscreen", "0")
ID = re.compile(r"[A-Za-z0-9_-]{6,128}")
GOLD, INK, MINT, ROSE = "#f6be73", "#091723", "#7fe1ce", "#ffab9a"
PANEL, MUTED, PAPER, SLATE = "#122536", "#adc2d2", "#edf6fb", "#244258"


class Notice(Exception):
    """Only authored fixed text may be displayed. Never display transport errors."""


class MissingOscar(Notice):
    pass


def checked_id(cid):
    if not isinstance(cid, str) or not ID.fullmatch(cid):
        raise Notice("Copy the Character ID from Oscar’s card in the Convai dashboard.")
    return cid


def account(key, supplied=""):
    if not re.fullmatch(r"[!-~]{1,1024}", key):
        raise Notice("Enter the API key from the shield icon in your Convai workspace.")
    cid = checked_id(supplied) if supplied else None
    try:
        record = api.get_character(key, character_id=cid)
    except api.ProviderError as error:
        if error.status == 404 and not cid:
            raise MissingOscar("No Oscar found. Use the setup guide or create a private Oscar.") from None
        if error.status == 404:
            raise Notice("Unknown Character ID. Leave it blank to look up Oscar by name.") from None
        if error.status in (401, 403):
            raise Notice("Access denied. Check the workspace key and Oscar’s ownership.") from None
        raise
    found = checked_id(record.get("character_id"))
    if cid and found != cid:
        raise Notice("The returned character does not match that ID. Check Oscar’s card.")
    if str(record.get("character_name")).strip().casefold() != "oscar":
        raise Notice("This character must be named Oscar. Check the character in your dashboard.")
    if record.get("listing") != "private":
        raise Notice("Set Oscar’s visibility to Private in Convai, then check again.")
    memory = record.get("memory_settings", {})
    if not isinstance(memory, dict) or memory.get("enabled", False) is not False:
        raise Notice("Turn off Oscar’s long-term memory in Convai, then check again.")
    voice = record.get("voice_type")
    if not isinstance(voice, str) or not voice.strip():
        raise Notice("Assign Oscar a stock English voice in Convai, then check again.")
    if str(record.get("language_code", "en-US")).lower().split("-")[0] != "en":
        raise Notice("Set Oscar’s main language to English in Convai, then check again.")
    return found


def provision(key):
    # Never update an existing character. Never repeat a create on ambiguous failure.
    body = create.payload()
    if body.get("charName") != "Oscar" or body.get("listing") != "private":
        raise Notice("The private character profile is unavailable.")
    try:
        reply = api.post(body, key, provisioning=True, timeout=20)
        return account(key, checked_id(reply.get("charID")))
    except Exception:
        raise Notice("Check Oscar in the dashboard before retrying. Use the setup guide if API creation is unavailable.") from None


def audition(session):
    # A fixed synthetic question. The preview shares the flight budget and cooldown.
    result = session.turn(dict(id=f"test{session.attempts + 1}", action="Talk", result="",
                               subject="Are you scared?",
                               state="place=earth course=none phase=Idle last=None seen=1 scene=Dogfight mission=explore"))
    if not result.get("pcm"):
        raise Notice("Text arrived without sound. Try a non-bundled English voice in Convai.")
    audio = io.BytesIO()
    with wave.open(audio, "wb") as clip:
        clip.setparams((1, 2, result["rate"], 0, "NONE", ""))
        clip.writeframes(base64.b64decode(result["pcm"], validate=True))
    import winsound
    try:
        winsound.PlaySound(audio.getvalue(), winsound.SND_MEMORY | winsound.SND_NODEFAULT)
    except RuntimeError:
        raise Notice("The voice arrived. Check the Windows playback device.") from None


def fly(session):
    """One authenticated relay lives only for the lifetime of this child player."""
    if not PLAYER.is_file():
        raise Notice("The player is missing. Keep the Play and Voice folders together.")
    env = {k: v for k, v in os.environ.items() if not k.upper().startswith("CONVAI_")}
    try:
        server = broker.Server(broker.ADDRESS, broker.Handler)
    except OSError:
        raise Notice("The voice port is busy. Close the previous relay and try again.") from None
    with server:
        server.session = session
        server.token = env["OSCAR_LOCAL_TOKEN"] = secrets.token_hex(32)
        env["OSCAR_TURN_LIMIT"] = str(max(0, session.maximum - session.attempts))
        worker = threading.Thread(target=server.serve_forever, args=(0.15,), daemon=True)
        worker.start()
        try:
            child = subprocess.Popen([str(PLAYER), *FLAGS], cwd=PLAYER.parent, env=env,
                                     stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            return child.wait()
        finally:
            server.shutdown()
            worker.join()


def attempt_limit(value):
    if not re.fullmatch(r"(?:[1-9]|1[0-9]|2[0-4])", value):
        raise Notice("Choose a limit between 1 and 24 attempts.")
    return int(value)


def run_job(outbox, work):
    # The worker never touches Tk objects. Unknown exceptions and provider
    # statuses must not disclose server bodies, profile details or credentials.
    try:
        outbox.put(("ok", work()))
    except MissingOscar as error:
        outbox.put(("missing", str(error)))
    except Notice as error:
        outbox.put(("error", str(error)))
    except broker.Invalid:
        outbox.put(("error", "Wait two seconds between attempts and check the remaining budget."))
    except Exception:
        outbox.put(("error", "Couldn’t finish. Check the connection and available account usage."))


class Panel:
    def __init__(self, root):
        self.root = root
        root.title("Oscar  •  Space Dragon")
        root.configure(bg=INK)
        root.resizable(False, False)
        root.protocol("WM_DELETE_WINDOW", self.close)
        root.report_callback_exception = self.callback_error
        self.session = None
        self.job = None
        self.missing = self.creation_attempted = False
        self.outbox = queue.Queue()
        self.key, self.cid = tk.StringVar(root), tk.StringVar(root)
        self.limit = tk.StringVar(root, "10")
        self.scale = min(1.28, max(.79, root.winfo_fpixels("1i") / 96),
                         (root.winfo_screenheight() - 86) / 665, (root.winfo_screenwidth() - 32) / 590)
        p = self.px
        body = tk.Frame(root, bg=INK)
        body.pack(padx=p(24), pady=p(19))
        header = self.row(body)
        emblem = tk.Canvas(header, width=p(56), height=p(56), bg=INK, highlightthickness=0)
        emblem.pack(side="left", padx=(0, p(14)))
        # A bronze socket with an illuminated vertical pupil.
        for r, color in ((25, SLATE), (20, GOLD)):
            emblem.create_oval(p(28-r), p(28-r), p(28+r), p(28+r), outline=color, width=p(2))
        emblem.create_polygon(p(10), p(28), p(28), p(15), p(46), p(28), p(28), p(41), fill=MINT)
        emblem.create_oval(p(24), p(17), p(32), p(39), fill=INK, outline=INK)
        titles = tk.Frame(header, bg=INK)
        titles.pack(side="left")
        self.label(titles, "SPACE DRAGON     /     VERANDA", 11, GOLD, True).pack(anchor="w")
        self.label(titles, "Oscar’s cockpit", 26, PAPER, True).pack(anchor="w")
        self.label(header, "ADULT TEST", 12, MINT, True).pack(side="right")
        self.label(body, "Your microphone stays local. Convai receives fictional lines and flight details only.",
                   13).pack(anchor="w", pady=(p(10), p(14)))

        card = tk.Frame(body, bg=PANEL, padx=p(16), pady=p(13))
        card.pack(fill="x")
        line = self.row(card)
        self.label(line, "Convai API key", 14, PAPER, True).pack(side="left")
        self.link(line, "Open dashboard  ↗", self.dashboard).pack(side="right")
        self.key_entry = self.field(card, self.key)
        line = self.row(card)
        self.label(line, "Character ID", 14, PAPER, True).pack(side="left")
        self.label(line, "Optional   ·   Blank looks up Oscar", 12).pack(side="right")
        self.id_entry = self.field(card, self.cid)
        line = self.row(card)
        self.check_button = self.button(line, "Check account", self.check, SLATE)
        self.check_button.pack(side="left")
        self.create_button = self.button(line, "Create private Oscar", self.create, SLATE)
        self.create_button.pack(side="left", padx=p(9))
        self.link(line, "Setup guide", self.guide).pack(side="right")

        budget = self.row(body, pady=(p(15), p(9)))
        self.label(budget, "Turn limit", 14, PAPER, True).pack(side="left")
        self.turns = tk.Spinbox(budget, from_=1, to=24, width=3, justify="center", textvariable=self.limit,
                                font=self.font(15, True), relief="flat", bg=SLATE, fg=PAPER, buttonbackground=MUTED,
                                insertbackground=MINT, highlightthickness=0, disabledbackground=PANEL,
                                disabledforeground=PAPER, exportselection=False)
        self.turns.pack(side="left", padx=p(10), ipady=p(4))
        self.meter = self.label(budget, "", 13, MINT)
        self.meter.pack(side="right")
        self.label(body, "1–24 attempts. A voice test uses one. Provider usage may cost credits.", 13).pack(anchor="w")
        status = tk.Frame(body, bg=PANEL, width=p(540), height=p(69))
        status.pack(fill="x", pady=p(13))
        status.pack_propagate(False)
        self.bar = tk.Frame(status, bg=GOLD, width=p(3))
        self.bar.pack(side="left", fill="y")
        self.note = self.label(status, "", 14, PAPER, wraplength=p(500))
        self.note.pack(side="left", padx=p(14))
        buttons = self.row(body)
        self.preview_button = self.button(buttons, "Test voice   ·   1 turn", self.preview, SLATE, size=15)
        self.preview_button.pack(side="left", padx=(0, p(10)))
        self.launch_button = self.button(buttons, "Launch cockpit   →", self.launch, GOLD, size=15)
        self.launch_button.pack(side="left", expand=True, fill="x")
        self.label(body, "Hold Left Ctrl to speak     ·     Press / to type     ·     Backspace cancels", 12).pack(
            pady=(p(12), 0))
        self.key.trace_add("write", self.changed)
        self.cid.trace_add("write", self.changed)
        self.limit.trace_add("write", self.budget_changed)
        self.key_entry.focus_set()
        self.changed()
        self.timer = self.root.after(200, self.poll)

    def px(self, size):
        return round(self.scale * size)

    def font(self, size, bold=False):
        return ("Segoe UI", -self.px(size), "bold" if bold else "normal")

    @staticmethod
    def row(parent, **kwargs):
        row = tk.Frame(parent, bg=parent["bg"])
        row.pack(fill="x", **kwargs)
        return row

    def label(self, parent, text, size, color=MUTED, bold=False, **kwargs):
        return tk.Label(parent, text=text, font=self.font(size, bold), bg=parent["bg"], fg=color,
                        justify="left", padx=0, pady=0, **kwargs)

    def button(self, parent, title, command, color, size=13):
        return tk.Button(parent, text=title, command=command, font=self.font(size, True),
                         bg=color, fg=INK if color == GOLD else PAPER, activebackground=MINT,
                         activeforeground=INK, disabledforeground="#644e30" if color == GOLD else "#92abbc",
                         relief="flat", bd=0, cursor="hand2", padx=self.px(13), pady=self.px(9))

    def link(self, parent, title, command):
        link = self.button(parent, title, command, parent["bg"])
        link.configure(fg=MINT, padx=0, pady=0, activebackground=parent["bg"], activeforeground=GOLD)
        return link

    def field(self, parent, variable):
        entry = tk.Entry(parent, textvariable=variable, show="•", bg=INK, fg=PAPER, bd=0,
                         relief="flat", font=self.font(16), insertbackground=MINT, highlightthickness=1,
                         highlightbackground=SLATE, highlightcolor=MINT, disabledbackground=INK,
                         disabledforeground=MUTED, exportselection=False)
        entry.pack(fill="x", ipady=self.px(6), pady=(self.px(6), self.px(12)))
        for event in ("<<Copy>>", "<<Cut>>"):
            entry.bind(event, lambda _: "break")
        entry.bind("<Return>", lambda _: self.check())
        return entry

    def status(self, text, color=GOLD):
        self.note.configure(text=text)
        self.bar.configure(bg=color)

    def callback_error(self, *_):
        self.status("An unexpected error occurred. Close and reopen the voice panel.", ROSE)

    def changed(self, *_):
        self.session = None
        self.missing = False
        self.status("Check your account to verify a private Oscar. Keys stay in memory for this session.")
        self.refresh()

    def budget_changed(self, *_):
        if self.job:
            return
        try:
            limit = attempt_limit(self.limit.get())
        except Notice as error:
            self.status(str(error), ROSE)
        else:
            if self.session:
                self.session.maximum = limit
                self.ready()
            else:
                self.status("Check your account before testing the voice or launching.")
        self.refresh()

    def ready(self):
        if self.session.attempts >= self.session.maximum:
            self.status("Turn limit reached. Raise the limit to continue, up to 24 attempts.", GOLD)
        else:
            self.status("Private Oscar verified. Pick Test voice to listen or launch when ready.", MINT)

    def usage(self):
        s = self.session
        value = "0 used" if not s else f"{s.attempts} used    ·    {s.replies} replies    ·    {s.seconds:.1f}s audio"
        self.meter.configure(text=value)

    def refresh(self):
        idle = self.job is None
        try:
            valid = bool(attempt_limit(self.limit.get()))
        except Notice:
            valid = False
        can_use = idle and valid and self.session and self.session.attempts < self.session.maximum

        def enable(widget, yes):
            widget.configure(state="normal" if yes else "disabled")

        for control in (self.key_entry, self.id_entry, self.turns):
            enable(control, idle)
        enable(self.check_button, idle and valid and self.key.get().strip() and not self.session)
        enable(self.create_button, idle and valid and self.missing and not self.creation_attempted)
        enable(self.preview_button, can_use)
        enable(self.launch_button, can_use)
        self.check_button.configure(bg=SLATE if self.session else MINT, fg=PAPER if self.session else INK,
                                    disabledforeground=MUTED if self.session else "#24585a")
        self.launch_button.configure(text="In flight" if self.job == "launch" else "Launch cockpit   →",
                                     bg=GOLD if can_use else SLATE, disabledforeground=MUTED)
        self.usage()

    def start(self, job, text, work):
        if self.job:
            return
        self.job = job
        self.status(text)
        self.refresh()
        threading.Thread(target=run_job, args=(self.outbox, work), daemon=True).start()

    def check(self):
        if self.job or self.session:
            return
        key, cid = self.key.get().strip(), self.cid.get().strip()
        try:
            attempt_limit(self.limit.get())
        except Notice as error:
            self.status(str(error), ROSE)
            return
        self.missing = False
        self.start("check", "Checking visibility, memory and voice…", lambda: account(key, cid))

    def create(self):
        if self.job or self.creation_attempted or not self.missing:
            return
        if not messagebox.askokcancel(
                "Create one private Oscar?",
                "Send Oscar’s fictional profile to Convai and create a private character in this workspace?\n\n"
                "This uses your existing API allowance and requires Professional or higher. "
                "No purchase or upgrade will be made. Check the dashboard first to avoid a duplicate.",
                default="cancel", parent=self.root):
            return
        self.creation_attempted = True
        key = self.key.get().strip()
        self.start("create", "Creating one private Oscar and checking the result…", lambda: provision(key))

    def preview(self):
        if self.session and not self.job and self.preview_button["state"] == "normal":
            self.start("preview", "Asking “Are you scared?”   ·   One turn", lambda: audition(self.session))

    def launch(self):
        if self.session and not self.job and self.launch_button["state"] == "normal":
            self.start("launch", "Keep this panel open during flight. Close the game to disconnect Oscar.",
                       lambda: fly(self.session))

    def poll(self):
        try:
            if self.job:
                self.usage()
                try:
                    kind, value = self.outbox.get_nowait()
                except queue.Empty:
                    return
                job, self.job = self.job, None
                if kind == "missing":
                    self.missing = True
                    self.status(value)
                elif kind == "error":
                    self.status(value, ROSE)
                elif job in ("check", "create"):
                    self.session = broker.Session(self.key.get().strip(), value,
                                                  maximum=attempt_limit(self.limit.get()))
                    self.missing = False
                    self.ready()
                elif job == "preview":
                    self.status("Playback complete. The voice test counted toward your limit.", MINT)
                else:
                    s = self.session
                    self.key.set("")
                    self.cid.set("")
                    text = "Player closed" if value == 0 else "Player exited unexpectedly"
                    self.status(f"{text}. Relay off. {s.attempts} attempts, {s.replies} replies, "
                                f"{s.attempts - s.replies} failed, {s.seconds:.1f}s audio.", MINT if value == 0 else ROSE)
                self.refresh()
        finally:
            self.timer = self.root.after(200, self.poll)

    def dashboard(self):
        os.startfile(DASHBOARD)

    def guide(self):
        profile = create.payload()
        guide = tk.Toplevel(self.root, bg=INK)
        guide.title("Set up Oscar in Convai")
        guide.resizable(False, False)
        guide.transient(self.root)
        p = self.px
        frame = tk.Frame(guide, bg=INK)
        frame.pack(padx=p(22), pady=p(20))
        self.label(frame, "Private character setup", 21, PAPER, True).pack(anchor="w")
        instructions = (
            "1    Open the dashboard and use the shield icon to copy your API key.\n\n"
            "2    If Oscar is missing, create him in the Playground. Name him Oscar, set visibility to Private "
            "and turn long-term memory off. Paste the two fields below. Never add family media.\n\n"
            "3    Choose a stock English voice. Bundled voices may be silent on scripted lines. "
            "Save, then check your account here. Find the optional ID on Oscar’s card under •••.")
        self.label(frame, instructions, 14, wraplength=p(488)).pack(anchor="w", pady=p(12))
        result = self.label(frame, "Only the fictional text is copied.", 13, MINT)

        def copy(title, text):
            self.root.clipboard_clear()
            self.root.clipboard_append(text)
            result.configure(text=title + " copied.")

        for title, field in (("Backstory", "backstory"), ("Speaking style", "speaking_style_description")):
            line = self.row(frame, pady=(p(5), p(4)))
            self.label(line, title, 14, PAPER, True).pack(side="left")
            text = profile[field]
            self.link(line, "Copy", lambda name=title, value=text: copy(name, value)).pack(side="right")
            box = tk.Text(frame, font=self.font(13), bg=PANEL, fg=PAPER, wrap="word", bd=0,
                          width=52, height=4, padx=p(8), pady=p(6), highlightthickness=0)
            box.insert("1.0", text)
            box.configure(state="disabled")
            box.pack(fill="x")
        result.pack(anchor="w", pady=p(8))
        buttons = self.row(frame)
        self.button(buttons, "Open dashboard  ↗", self.dashboard, SLATE).pack(side="left")
        self.button(buttons, "Done", guide.destroy, GOLD).pack(side="right")
        guide.grab_set()

    def close(self):
        if self.job == "launch" and not messagebox.askokcancel(
                "Disconnect Oscar?", "The game will keep running with local replies. Close the cloud relay now?",
                default="cancel", parent=self.root):
            return
        if self.job == "create":
            self.status("Please wait while Convai checks the new character.")
            return
        self.key.set("")
        self.cid.set("")
        self.root.after_cancel(self.timer)
        self.root.destroy()


if __name__ == "__main__":
    window = tk.Tk()
    Panel(window)
    window.mainloop()
