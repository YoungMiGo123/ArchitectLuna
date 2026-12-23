#!/usr/bin/env python3
"""Mints a luna-auth development token (HS256 JWT) from a shell, with nothing but Python's standard library.

The Api trusts it only in the Development environment, with the same signing key:

    export Authentication__Development__SigningKey="$(python3 -c 'import secrets; print(secrets.token_urlsafe(48))')"
    TOKEN=$(python3 mint-token.py --sub emp-1 --role payroll-admin)
    curl -H "Authorization: Bearer $TOKEN" http://localhost:5103/api/v1/payslips

Defaults match the sample spec (payroll.yaml): issuer luna-dev, audience payroll-api, roles under
realm_access.roles. Change them with --issuer, --audience and --role-claim to match your spec.
"""
import argparse
import base64
import hashlib
import hmac
import json
import os
import sys
import time


def b64url(data: bytes) -> str:
    return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")


def main() -> int:
    parser = argparse.ArgumentParser(description="Mint a luna-auth development token.")
    parser.add_argument("--sub", required=True, help="the user's id (the sub claim)")
    parser.add_argument("--role", action="append", default=[], help="a role; repeat for more")
    parser.add_argument("--scope", action="append", default=[], help="a scope; repeat for more")
    parser.add_argument("--claim", action="append", default=[], help="another claim, type=value; repeat for more")
    parser.add_argument("--issuer", default="luna-dev")
    parser.add_argument("--audience", default="payroll-api")
    parser.add_argument("--role-claim", default="realm_access.roles", help="where roles go: roles, or a dotted path")
    parser.add_argument("--expires-in", type=int, default=3600, help="seconds; negative for an expired token")
    parser.add_argument("--key", default=os.environ.get("Authentication__Development__SigningKey"),
                        help="the signing key (default: $Authentication__Development__SigningKey)")
    args = parser.parse_args()
    if not args.key:
        print("No signing key: pass --key or set Authentication__Development__SigningKey.", file=sys.stderr)
        return 2

    now = int(time.time())
    payload = {"sub": args.sub, "preferred_username": args.sub, "iss": args.issuer, "aud": args.audience,
               "iat": now, "nbf": min(now, now + args.expires_in), "exp": now + args.expires_in}
    if args.role:
        path = args.role_claim.split(".") if "://" not in args.role_claim else [args.role_claim]
        target = payload
        for step in path[:-1]:
            target = target.setdefault(step, {})
        target[path[-1]] = args.role
    if args.scope:
        payload["scope"] = " ".join(args.scope)
    for claim in args.claim:
        claim_type, _, value = claim.partition("=")
        payload[claim_type] = value

    header = {"alg": "HS256", "typ": "JWT"}
    signing_input = b64url(json.dumps(header, separators=(",", ":")).encode()) + "." + \
        b64url(json.dumps(payload, separators=(",", ":")).encode())
    signature = hmac.new(args.key.encode("utf-8"), signing_input.encode("ascii"), hashlib.sha256).digest()
    print(signing_input + "." + b64url(signature))
    return 0


if __name__ == "__main__":
    sys.exit(main())
