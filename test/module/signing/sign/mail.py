#!/usr/bin/env python3
# A mailbox on this machine, for the tests of a message that arrives: it takes a free port and says which on its first
# line, keeps what is posted to it, and hands that same message out as often as it is asked, as plang's own format. It
# ends when asked for /done, and by itself after 60 seconds, so none is left running.
import http.server
import signal


class Mail(http.server.BaseHTTPRequestHandler):
    message = b""
    done = False

    def do_POST(self):
        Mail.message = self.sent()
        self.say(b"kept", "text/plain")

    def do_GET(self):
        if self.path == "/done":
            Mail.done = True
            self.say(b"done", "text/plain")
        else:
            self.say(Mail.message, "application/plang")

    def sent(self):
        if self.headers.get("Transfer-Encoding", "").lower() != "chunked":
            return self.rfile.read(int(self.headers.get("Content-Length", 0)))
        body = b""
        while size := int(self.rfile.readline().split(b";")[0], 16):
            body += self.rfile.read(size)
            self.rfile.readline()
        self.rfile.readline()
        return body

    def say(self, body, kind):
        self.send_response(200)
        self.send_header("Content-Type", kind)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *arguments):
        pass


signal.alarm(60)
server = http.server.HTTPServer(("127.0.0.1", 0), Mail)
print(server.server_address[1], flush=True)
while not Mail.done:
    server.handle_request()
