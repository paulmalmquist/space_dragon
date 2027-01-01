"""Fixed Convai routes, verified TLS, no redirects or automatic retries."""

import json
from http.client import HTTPSConnection


class ProviderError(Exception):
    """Safe error category. Never include HTTP headers, bodies or provider messages."""

    def __init__(self, message, *, status=None):
        super().__init__(message)
        self.status = status


def get_character(key, *, character_id=None):
    payload = {"charID": character_id} if character_id else {"charName": "Oscar"}
    return _request("api.convai.com", "/character/get", "CONVAI-API-KEY", payload, key,
                    timeout=10, limit=512_000)


def post(payload, key, *, provisioning=False, timeout=8):
    if provisioning:
        host, route, header = "api.convai.com", "/character/create", "CONVAI-API-KEY"
    else:
        host, route, header = "interaction-api.convai.com", "/v1/interactions", "X-API-Key"
    limit = 4096 if provisioning else 4_000_000
    return _request(host, route, header, payload, key, timeout=timeout, limit=limit)


def _request(host, route, header, payload, key, *, timeout, limit):
    conn = HTTPSConnection(host, timeout=timeout)
    try:
        conn.request("POST", route, json.dumps(payload).encode("utf-8"),
                     {header: key, "Content-Type": "application/json", "Accept": "application/json"})
        response = conn.getresponse()
        if response.status != 200 and response.status != 201:
            raise ProviderError(f"HTTP {response.status}", status=response.status)
        body = response.read(limit + 1)
        if len(body) > limit:
            raise ProviderError("oversize reply")
        parsed = json.loads(body)
        if not isinstance(parsed, dict):
            raise ProviderError("malformed reply")
        return parsed
    finally:
        conn.close()
