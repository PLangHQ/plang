#!/usr/bin/env python3
# A web server on this machine for one request, for the http tests: it takes a free port, says which on its first line,
# answers one request and ends. It ends by itself after 30 seconds if nobody asks, so none is left running.
# GET gives a line of text. POST says whether what was sent held the line uploaded.txt has.
import http.server
import signal


class Answer(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        self.say(b"hello from this machine")

    def do_POST(self):
        arrived = b"a line in a file" in self.sent()
        self.say(b"the file arrived" if arrived else b"no file arrived")

    def sent(self):
        if self.headers.get("Transfer-Encoding", "").lower() != "chunked":
            return self.rfile.read(int(self.headers.get("Content-Length", 0)))
        body = b""
        while size := int(self.rfile.readline().split(b";")[0], 16):
            body += self.rfile.read(size)
            self.rfile.readline()
        self.rfile.readline()
        return body

    def say(self, body):
        self.send_response(200)
        self.send_header("Content-Type", "text/plain")
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def log_message(self, *arguments):
        pass


signal.alarm(30)
server = http.server.HTTPServer(("127.0.0.1", 0), Answer)
print(server.server_address[1], flush=True)
server.handle_request()
