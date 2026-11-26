from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import json
from threading import Lock

orders = {}
lock = Lock()
class Handler(BaseHTTPRequestHandler):
    def log_message(self, *_):
        pass
    def respond(self, status, value):
        payload = json.dumps(value).encode()
        self.send_response(status)
        self.send_header('Content-Type', 'application/json')
        self.send_header('Content-Length', str(len(payload)))
        self.end_headers()
        self.wfile.write(payload)
    def do_GET(self):
        if self.path == '/health':
            return self.respond(200, {'status': 'healthy', 'system': 'synthetic-erp'})
        if self.path == '/orders':
            with lock:
                return self.respond(200, list(orders.values()))
        self.respond(404, {'error': 'Not found'})
    def do_POST(self):
        if self.path != '/orders':
            return self.respond(404, {'error': 'Not found'})
        try:
            length = int(self.headers.get('Content-Length', '0'))
            if length <= 0 or length > 1048576:
                return self.respond(413, {'error': 'Payload limit'})
            order = json.loads(self.rfile.read(length))
            if not isinstance(order, (dict, list)):
                return self.respond(400, {'error': 'Expected object or array'})
            key = self.headers.get('Idempotency-Key')
            if not key or len(key) > 128:
                return self.respond(400, {'error': 'Idempotency-Key required'})
            with lock:
                duplicate = key in orders
                if not duplicate:
                    orders[key] = {'receiptId': key, 'payload': order, 'synthetic': True}
                receipt = orders[key]
            self.respond(200 if duplicate else 201, receipt)
        except (ValueError, UnicodeError):
            self.respond(400, {'error': 'Invalid JSON'})
ThreadingHTTPServer(('0.0.0.0', 8080), Handler).serve_forever()
