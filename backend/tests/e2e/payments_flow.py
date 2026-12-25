"""Recette du paiement en ligne (Stripe) contre une API démarrée avec :

    Persistence__Provider=InMemory  Seed__Demo=true  Payments__Provider=Stripe
    Stripe__SecretKey=sk_test_xxx  Stripe__WebhookSecret=whsec_xxx  Stripe__FrontendBaseUrl=http://localhost:4200

Usage :
    API=http://127.0.0.1:5090 WEBHOOK_SECRET=whsec_xxx python3 backend/tests/e2e/payments_flow.py

Avec STRIPE_LIVE_TEST=1 et une vraie clé de TEST (sk_test_…), vérifie aussi que Stripe renvoie une
page de paiement. Aucune dépendance Python. Sort avec le code 1 si une vérification échoue.
"""
import hashlib, hmac, json, os, sys, time, urllib.request, urllib.error, uuid

B = os.environ.get("API", "http://127.0.0.1:5090") + "/api"
SECRET = os.environ.get("WEBHOOK_SECRET", "whsec_e2e_secret")


def call(method, path, body=None, token=None, raw=None, headers=None):
    data = raw if raw is not None else (json.dumps(body).encode() if body is not None else None)
    h = {"content-type": "application/json", **({"authorization": f"Bearer {token}"} if token else {}), **(headers or {})}
    req = urllib.request.Request(B + path, method=method, data=data, headers=h)
    try:
        with urllib.request.urlopen(req) as r:
            payload = r.read()
            return r.status, (json.loads(payload) if payload else None)
    except urllib.error.HTTPError as e:
        payload = e.read()
        try:
            return e.code, (json.loads(payload) if payload else None)
        except ValueError:
            return e.code, payload


fails = []


def check(name, cond, info=""):
    print(("OK   " if cond else "FAIL ") + name + (f"  -> {info}" if not cond else ""))
    if not cond:
        fails.append(name)


def login(email, pw="demo1234"):
    s, d = call("POST", "/auth/login", {"email": email, "password": pw})
    assert s == 200, (email, s, d)
    return d["accessToken"]


def sign(payload: bytes, secret=SECRET, at=None):
    t = int(at if at is not None else time.time())
    mac = hmac.new(secret.encode(), f"{t}.".encode() + payload, hashlib.sha256).hexdigest()
    return {"Stripe-Signature": f"t={t},v1={mac}"}


def event(order_id, intent, paid=True, kind="checkout.session.completed"):
    return json.dumps({
        "id": "evt_" + uuid.uuid4().hex[:8], "type": kind,
        "data": {"object": {"id": "cs_test_" + uuid.uuid4().hex[:6], "client_reference_id": order_id,
                            "payment_status": "paid" if paid else "unpaid", "payment_intent": intent}},
    }).encode()


ct = login("client@marmite.test")
vt = login("vendeur@marmite.test")

s, cfg = call("GET", "/payments/config")
check("mode de paiement annoncé au front (Stripe)", s == 200 and cfg["provider"] == "Stripe", (s, cfg))

s, mine = call("GET", "/cook/offers", token=vt)
offer = next(o for o in mine if o["availableQuantity"] >= 3 and not o.get("isWithdrawn"))
s, o = call("POST", "/orders", {"offerId": offer["id"], "quantity": 1}, ct)
check("commande créée", s == 201, (s, o))
oid = o["id"]

s, e = call("POST", f"/orders/{oid}/pay", {"method": "Card"}, ct)
check("paiement direct interdit quand Stripe est actif", s == 400 and e["code"] == "Payment.UseCheckout", (s, e))
s, o2 = call("GET", f"/orders/{oid}", token=ct)
check("la commande reste non payée", o2["paymentStatus"] == "Initiated", o2)

s, e = call("POST", f"/orders/{oid}/checkout", {"method": "MealVoucher"}, ct)
check("titre-restaurant refusé en ligne", s == 400 and e["code"] == "Payment.MethodNotSupported", (s, e))
s, e = call("POST", f"/orders/{oid}/checkout", {"method": "Card"}, vt)
check("le vendeur ne peut pas ouvrir le paiement (403)", s == 403, (s, e))
s, _ = call("POST", f"/orders/{oid}/checkout", {"method": "Card"})
check("anonyme refusé sur /checkout (401)", s == 401, s)

# --- webhook : signature
body = event(oid, "pi_e2e_1")
s, _ = call("POST", "/payments/stripe/webhook", raw=body)
check("webhook sans signature refusé (400)", s == 400, s)
s, _ = call("POST", "/payments/stripe/webhook", raw=body, headers=sign(body, secret="whsec_autre"))
check("webhook mal signé refusé (400)", s == 400, s)
s, _ = call("POST", "/payments/stripe/webhook", raw=body, headers=sign(body, at=time.time() - 3600))
check("webhook trop ancien refusé (400)", s == 400, s)
s, o2 = call("GET", f"/orders/{oid}", token=ct)
check("aucun effet sans signature valide", o2["paymentStatus"] == "Initiated", o2)

# --- webhook : événements ignorés
unpaid = event(oid, "pi_e2e_1", paid=False)
s, _ = call("POST", "/payments/stripe/webhook", raw=unpaid, headers=sign(unpaid))
other = event(oid, "pi_e2e_1", kind="charge.refunded")
s2, _ = call("POST", "/payments/stripe/webhook", raw=other, headers=sign(other))
s3, o2 = call("GET", f"/orders/{oid}", token=ct)
check("événement non payé / autre type : acquitté sans effet", s == 200 and s2 == 200 and o2["paymentStatus"] == "Initiated", (s, s2, o2))

# --- webhook : paiement abouti
s, _ = call("POST", "/payments/stripe/webhook", raw=body, headers=sign(body))
check("webhook signé accepté (200)", s == 200, s)
s, o2 = call("GET", f"/orders/{oid}", token=ct)
check("commande payée après confirmation Stripe", o2["paymentStatus"] == "Validated", o2)

s, _ = call("POST", "/payments/stripe/webhook", raw=body, headers=sign(body))
s2, ev = call("GET", f"/orders/{oid}/events", token=ct)
validated = [x for x in ev if x["type"] == "PaymentValidated"]
check("rejeu du webhook sans double paiement", s == 200 and len(validated) == 1, (s, validated))

s, e = call("POST", f"/orders/{oid}/checkout", {"method": "Card"}, ct)
check("deuxième paiement refusé", s == 400 and e["code"] == "Order.InvalidPaymentStatus", (s, e))

# --- parcours normal ensuite : le vendeur peut traiter la commande payée
s, _ = call("POST", f"/orders/{oid}/allocate", {"quantity": 1}, vt)
s2, _ = call("POST", f"/orders/{oid}/confirm", token=vt)
s3, _ = call("POST", f"/orders/{oid}/ready", token=vt)
check("la commande payée suit le cycle vendeur", s == 200 and s2 == 200 and s3 == 200, (s, s2, s3))

# --- optionnel : vrai appel Stripe en mode test
if os.environ.get("STRIPE_LIVE_TEST") == "1":
    s, o = call("POST", "/orders", {"offerId": offer["id"], "quantity": 1}, ct)
    s, d = call("POST", f"/orders/{o['id']}/checkout", {"method": "Card"}, ct)
    check("Stripe renvoie une page de paiement", s == 200 and d["url"].startswith("https://checkout.stripe.com/"), (s, d))

print()
print("ÉCHEC : " + ", ".join(fails) if fails else "Tout est conforme.")
sys.exit(1 if fails else 0)
