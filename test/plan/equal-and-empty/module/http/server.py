#!/usr/bin/env python3
# A web server on this machine for one request, for the http tests: it takes a free port, says which on its first line,
# answers one request and ends. It ends by itself after 30 seconds if nobody asks, so none is left running.
import http.server
import signal


class Answer(http.server.BaseHTTPRequestHandler):
    def do_GET(self):
        body = b"hello from this machine"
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
