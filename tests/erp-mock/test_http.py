"""Runtime contract tests for the local synthetic ERP, using only stdlib."""
import json
import sys
import unittest
import urllib.request
import urllib.error
import uuid

BASE = 'http://localhost:8080'
class ErpContractTests(unittest.TestCase):
    def request(self, path, body=None, key=None):
        headers = {'Content-Type': 'application/json'}
        if key:
            headers['Idempotency-Key'] = key
        try:
            result = urllib.request.urlopen(urllib.request.Request(BASE + path, body, headers), timeout=3)
        except urllib.error.HTTPError as error:
            result = error
        return result.status, json.load(result)
    def test_health(self):
        status, body = self.request('/health')
        self.assertEqual(200, status)
        self.assertEqual('healthy', body['status'])
    def test_duplicate_returns_same_receipt(self):
        key = 'contract-' + uuid.uuid4().hex
        first, body = self.request('/orders', b'{"order":"SYN-1"}', key)
        second, replay = self.request('/orders', b'{"order":"SYN-1"}', key)
        self.assertEqual((201, 200), (first, second))
        self.assertEqual(body, replay)
        _, receipts = self.request('/orders')
        self.assertEqual(1, sum(r['receiptId'] == key for r in receipts))
    def test_missing_idempotency_key_is_rejected(self):
        self.assertEqual(400, self.request('/orders', b'{}')[0])
    def test_invalid_json_is_rejected(self):
        self.assertEqual(400, self.request('/orders', b'{', 'invalid-json')[0])
    def test_scalar_payload_is_rejected(self):
        self.assertEqual(400, self.request('/orders', b'42', 'invalid-scalar')[0])
    def test_oversize_is_rejected(self):
        self.assertEqual(413, self.request('/orders', b' ' * 1_048_577, 'oversize')[0])

unittest.main(testRunner=unittest.TextTestRunner(stream=sys.stdout, verbosity=2))
