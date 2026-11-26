"""Bounded local probe: avoid loading TLS/proxy modules for a plain loopback request."""
import socket

with socket.create_connection(('127.0.0.1', 8080), timeout=2) as connection:
    connection.sendall(b'GET /health HTTP/1.0\r\nHost: localhost\r\n\r\n')
    response = b''
    while b'\r\n' not in response and len(response) < 128:
        part = connection.recv(128 - len(response))
        if not part:
            break
        response += part
    assert response.split(b'\r\n', 1)[0] in (b'HTTP/1.0 200 OK', b'HTTP/1.1 200 OK'), 'ERP health response is not HTTP 200'
