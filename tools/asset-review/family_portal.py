"""Serve only the Space Dragon family viewer on this machine.

Start and stop via Family-Portal.ps1. No directory browsing, cookies, uploads,
remote binding, framework dependencies or access logs. The random path is a
convenience barrier for local access, not an account or identity check.
"""
import argparse
import json
import msvcrt
import os
from pathlib import Path
import secrets
import shutil
import socket
import stat
import sys
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

HOST = '127.0.0.1'
SCRIPTS = {'index.js', 'studio.js'} | {
    f'{version}{name}-{look}.js'
    for version in ('', 'study-')
    for name in ('paul', 'maria', 'luke', 'luna', 'lyla')
    for look in ('everyday', 'suit')
}
CSP = ("default-src 'none'; script-src 'self'; style-src 'unsafe-inline'; "
       "img-src 'self' data: blob:; connect-src 'self' data: blob:; "
       "worker-src blob:; frame-ancestors 'none'; base-uri 'none'; form-action 'none'")


def safe_file(root, path):
    # Every served name originates in the fixed table below, never a URL join.
    # Also fail closed when an allowed entry becomes a symlink or junction.
    if not path.is_relative_to(root):
        return False
    for node in (path, *path.parents):
        if node.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT:
            return False
        if node == root:
            break
    return path.is_file() and path.resolve(strict=True) == path


class LocalServer(ThreadingHTTPServer):
    allow_reuse_address = False
    daemon_threads = True

    def server_bind(self):
        self.socket.setsockopt(socket.SOL_SOCKET, socket.SO_EXCLUSIVEADDRUSE, 1)
        # HTTPServer.server_bind performs a reverse DNS lookup. Keep this local.
        self.socket.bind(self.server_address)
        self.server_address = self.socket.getsockname()
        self.server_name, self.server_port = self.server_address

    def get_request(self):
        conn, address = super().get_request()
        conn.settimeout(12)
        return conn, address

    def verify_request(self, request, client_address):
        return client_address[0] == HOST

    def handle_error(self, request, client_address):
        # An interrupted transfer should not log the capability URL.
        pass


class Viewer(BaseHTTPRequestHandler):
    server_version = 'FamilyViewer'
    sys_version = ''

    def log_message(self, *args):
        pass

    def send_error(self, code, message=None, explain=None):
        self.close_connection = True
        self.send_response(code)
        self.send_header('Cache-Control', 'no-store')
        self.send_header('Connection', 'close')
        self.send_header('Content-Length', '0')
        self.end_headers()

    def do_HEAD(self):
        self.do_GET()

    def do_GET(self):
        srv = self.server
        record = srv.files.get(self.path)
        origins = self.headers.get_all('Origin', [])
        if (record is None or self.headers.get_all('Host', []) != [srv.authority] or
                origins not in ([], ['http://' + srv.authority]) or
                self.raw_requestline.split()[1] != self.path.encode('ascii') or
                self.request_version != 'HTTP/1.1' or
                (self.headers.get('Sec-Fetch-Site') == 'cross-site'
                 and self.headers.get('Sec-Fetch-Dest') != 'document')):
            self.send_error(404)
            return
        path, mime = record
        try:
            if not safe_file(srv.root, path):
                self.send_error(404)
                return
            stream = path.open('rb')
        except OSError:
            self.send_error(404)
            return
        with stream:
            info = os.fstat(stream.fileno())
            if not stat.S_ISREG(info.st_mode) or info.st_nlink != 1:
                self.send_error(404)
                return
            self.send_response(200)
            self.send_header('Content-Type', mime + '; charset=utf-8')
            self.send_header('Content-Length', str(info.st_size))
            self.send_header('Content-Security-Policy', CSP)
            self.send_header('X-Frame-Options', 'DENY')
            self.send_header('Referrer-Policy', 'no-referrer')
            self.send_header('Cross-Origin-Resource-Policy', 'same-origin')
            self.send_header('X-Content-Type-Options', 'nosniff')
            self.send_header('Cache-Control', 'no-store')
            self.send_header('Connection', 'close')
            self.end_headers()
            if self.command == 'GET':
                shutil.copyfileobj(stream, self.wfile, length=128 * 1024)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument('viewer', type=Path)
    parser.add_argument('state', type=Path)
    args = parser.parse_args()
    root = args.viewer.absolute().parent
    if args.viewer.name != 'Family.html' or root.resolve(strict=True) != root:
        raise ValueError('Unexpected family viewer path')
    if not args.state.is_dir() or args.state.resolve(strict=True) != args.state.absolute():
        raise ValueError('Unexpected session directory')
    session = args.state / 'session.json'
    prefix = '/' + secrets.token_urlsafe(24) + '/'
    table = {prefix: (root / 'Family.html', 'text/html')}
    table.update({prefix + 'Models/' + filename:
                  (root / 'Models' / filename, 'text/javascript')
                  for filename in SCRIPTS})
    for file, _ in table.values():
        if not safe_file(root, file) or file.stat().st_nlink != 1:
            raise ValueError('Expected a regular viewer file')
    with (args.state / 'session.lock').open('a+b') as lock:
        lock.seek(0)
        msvcrt.locking(lock.fileno(), msvcrt.LK_NBLCK, 1)
        with LocalServer((HOST, 0), Viewer) as srv:
            srv.root = root
            srv.authority = f'{HOST}:{srv.server_port}'
            srv.files = table
            srv.timeout = 0.5
            tag = secrets.token_hex(16)
            stop = args.state / ('stop-' + tag)
            state = {'url': 'http://' + srv.authority + prefix,
                     'viewer': str(args.viewer), 'pid': os.getpid(), 'tag': tag}
            temp = args.state / ('ready-' + tag)
            with temp.open('x', encoding='utf-8') as fp:
                json.dump(state, fp)
            temp.replace(session)
            try:
                while not stop.exists():
                    srv.handle_request()
            finally:
                session.unlink(missing_ok=True)
                stop.unlink(missing_ok=True)


if __name__ == '__main__':
    main()
