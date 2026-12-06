"""Parcours de recette de bout en bout contre une API en cours d'exécution.
À lancer contre une API fraîche (les commandes consomment le stock de l'offre de démo).

Usage :
    API=http://127.0.0.1:5034 ADMIN_EMAIL=admin@marmite.test ADMIN_PASSWORD=admin1234 \
        python3 backend/tests/e2e/smoke_flow.py

Prérequis : API démarrée avec Seed__Demo=true (comptes client@/vendeur@/nadia@marmite.test,
mot de passe demo1234) et le compte administrateur ci-dessus. Aucune dépendance Python.
Sort avec le code 1 si une vérification échoue.
"""
import json, sys, urllib.request, urllib.error
import os, uuid
RUN = uuid.uuid4().hex[:8]
B = os.environ.get("API", "http://127.0.0.1:5080") + "/api"

def call(method, path, body=None, token=None):
    req = urllib.request.Request(B + path, method=method,
        data=json.dumps(body).encode() if body is not None else None,
        headers={"content-type": "application/json", **({"authorization": f"Bearer {token}"} if token else {})})
    try:
        with urllib.request.urlopen(req) as r:
            raw = r.read(); return r.status, (json.loads(raw) if raw else None)
    except urllib.error.HTTPError as e:
        raw = e.read(); return e.code, (json.loads(raw) if raw else None)

fails = []
def check(name, cond, info=""):
    print(("OK   " if cond else "FAIL ") + name + (f"  -> {info}" if not cond else ""))
    if not cond: fails.append(name)

def login(email, pw="demo1234"):
    s, d = call("POST", "/auth/login", {"email": email, "password": pw}); assert s == 200, (email, s, d); return d["accessToken"], d

ct, cs = login("client@marmite.test")
vt, vs = login("vendeur@marmite.test")
at, as_ = login(os.environ.get("ADMIN_EMAIL", "admin@marmite.test"), os.environ.get("ADMIN_PASSWORD", "admin1234"))
check("rôles dans la session", cs["user"]["role"] == "Customer" and vs["user"]["role"] == "Cook" and as_["user"]["role"] == "Admin")

s, offers = call("GET", "/offers?latitude=48.8566&longitude=2.3522")
check("recherche d'offres triée par distance", s == 200 and offers == sorted(offers, key=lambda o: o["distanceKm"]))
check("rayon 5 km par défaut (ferme lointaine exclue)", all(o["distanceKm"] <= 5 for o in offers))
s, _ = call("GET", "/offers")
check("localisation obligatoire", s == 400)

# --- offre du vendeur connecté (vendeur@)
s, mine = call("GET", "/cook/offers", token=vt)
check("vendeur liste ses offres", s == 200 and len(mine) > 0, (s, mine))
offer = next(o for o in mine if o["availableQuantity"] >= 3 and not o.get("isWithdrawn"))
oid, stock0 = offer["id"], offer["availableQuantity"]

# --- isolement
s, _ = call("GET", "/cook/offers", token=ct); check("client interdit sur /cook/offers (403)", s == 403, s)
s, _ = call("GET", "/admin/cooks", token=vt); check("vendeur interdit sur /admin (403)", s == 403, s)
s, _ = call("GET", "/admin/cooks"); check("anonyme sur /admin → 401", s == 401, s)

# --- commande
s, o = call("POST", "/orders", {"offerId": oid, "quantity": 2}, ct)
check("création de commande 201", s == 201, (s, o))
order_id = o["id"]
check("code de retrait visible du client propriétaire (6 chiffres, ≠ id)", len(o.get("pickupCode", "")) == 6 and o["pickupCode"].isdigit() and o["pickupCode"] != order_id)
check("prix gelé et total", o["totalPrice"] == round(offer["price"] * 2, 2), o)
s, offer2 = call("GET", f"/offers/{oid}")
check("stock réservé à la création", offer2["availableQuantity"] == stock0 - 2, offer2["availableQuantity"])

s, ov = call("GET", f"/orders/{order_id}", token=vt)
check("vendeur voit la commande SANS code de retrait", s == 200 and not ov.get("pickupCode"), ov)
s, _ = call("GET", f"/orders/{order_id}", token=login("nadia@marmite.test")[0])
check("autre vendeur → 404 (isolement)", s == 404, s)
s, _ = call("POST", f"/orders/{order_id}/pay", {"method": "Card"}, vt)
check("vendeur ne peut pas payer (403)", s == 403, s)

s, o = call("POST", f"/orders/{order_id}/pay", {"method": "Card"}, ct)
check("paiement simulé", s == 200 and o["paymentStatus"] == "Validated", (s, o))
s, o = call("POST", f"/orders/{order_id}/allocate", {"quantity": 2}, vt); check("allocation", s == 200, (s, o))
s, o = call("POST", f"/orders/{order_id}/confirm", token=vt); check("confirmation", s == 200 and o["status"] == "Confirmed", (s, o))
s, o = call("POST", f"/orders/{order_id}/ready", token=vt); check("prête au retrait", s == 200 and o["status"] == "ReadyForPickup", (s, o))
code = call("GET", f"/orders/{order_id}", token=ct)[1]["pickupCode"]
wrong = "000000" if code != "000000" else "111111"
s, e = call("POST", f"/orders/{order_id}/complete", {"pickupCode": wrong}, vt)
check("mauvais code refusé", s == 400 and e["code"] == "Order.InvalidPickupCode", (s, e))
s, o = call("POST", f"/orders/{order_id}/complete", {"pickupCode": code}, vt)
check("remise avec le bon code", s == 200 and o["status"] == "Completed", (s, o))
s, ev = call("GET", f"/orders/{order_id}/events", token=ct)
check("historique d'événements", s == 200 and len(ev) >= 5, ev)

# --- verrouillage après 5 essais
s, o = call("POST", "/orders", {"offerId": oid, "quantity": 1}, ct); oid2 = o["id"]
call("POST", f"/orders/{oid2}/pay", {"method": "MealVoucher"}, ct)
call("POST", f"/orders/{oid2}/allocate", {"quantity": 1}, vt); call("POST", f"/orders/{oid2}/confirm", token=vt); call("POST", f"/orders/{oid2}/ready", token=vt)
real = call("GET", f"/orders/{oid2}", token=ct)[1]["pickupCode"]
bad = "000000" if real != "000000" else "111111"
codes = [call("POST", f"/orders/{oid2}/complete", {"pickupCode": bad}, vt)[1]["code"] for _ in range(5)]
s, e = call("POST", f"/orders/{oid2}/complete", {"pickupCode": real}, vt)
check("code verrouillé après 5 échecs, même avec le bon code", s == 400 and e["code"] == "Order.PickupCodeLocked", (codes, s, e))

# --- annulation + remboursement + stock rendu
s, o = call("GET", f"/offers/{oid}"); before = o["availableQuantity"]
s, o = call("POST", "/orders", {"offerId": oid, "quantity": 1}, ct); oid3 = o["id"]
call("POST", f"/orders/{oid3}/pay", {"method": "Card"}, ct)
s, o = call("POST", f"/orders/{oid3}/cancel", token=ct)
check("annulation → Cancelled + remboursé", s == 200 and o["status"] == "Cancelled" and o["paymentStatus"] == "Refunded", (s, o))
check("stock libéré", call("GET", f"/offers/{oid}")[1]["availableQuantity"] == before)
s, e = call("POST", "/orders", {"offerId": oid, "quantity": 9999}, ct); check("quantité > stock refusée", s == 400, (s, e))

# --- listes
s, l = call("GET", "/orders/mine", token=ct); check("mes commandes", s == 200 and len(l) >= 3, (s, l))
s, l = call("GET", "/cook/orders", token=vt); check("commandes vendeur", s == 200 and len(l) >= 3, (s, l))
s, l = call("GET", "/admin/orders", token=at); check("commandes admin", s == 200 and len(l) >= 3, (s, l))
s, l = call("GET", "/admin/orders?status=Bogus", token=at); check("filtre invalide → 400", s == 400, s)

# --- inscription + admin
s, r = call("POST", "/auth/register", {"email": f"e2e.{RUN}@marmite.test", "password": "motdepasse1", "displayName": "E2E", "role": "Cook",
    "cook": {"businessName": f"E2E Cuisine {RUN}", "activityType": "HomeCook", "address": "1 rue X, Paris", "latitude": 48.85, "longitude": 2.35, "registrationNumber": "123"}})
check("inscription vendeur 201", s == 201, (s, r))
nt = r["accessToken"]
s, e = call("POST", "/cook/offers", {"title": "T", "description": "d", "type": "MainDish", "availableQuantity": 3, "price": 5, "allergens": [], "storageInfo": "frigo",
    "pickupPoint": {"label": "L", "address": "A", "latitude": 48.85, "longitude": 2.35},
    "pickupWindow": {"from": "2026-12-07T10:00:00Z", "to": "2026-12-07T12:00:00Z"}, "containers": [], "utensils": []}, nt)
check("vendeur non validé ne peut pas publier", s == 403 and e["code"] == "Cook.NotAuthorized", (s, e))
s, cooks = call("GET", "/admin/cooks?status=PendingValidation", token=at); cook_id = next(c["id"] for c in cooks if c["businessName"] == f"E2E Cuisine {RUN}")
s, _ = call("POST", f"/admin/cooks/{cook_id}/activate", token=at); check("admin valide le vendeur", s == 200, s)
s, e = call("POST", "/auth/register", {"email": f"e2e.{RUN}@marmite.test", "password": "motdepasse1", "displayName": "E2E", "role": "Customer"}); check("e-mail déjà utilisé → 409", s == 409, (s, e))
s, e = call("POST", "/auth/register", {"email": f"weak.{RUN}@x.test", "password": "123", "displayName": "W", "role": "Customer"}); check("mot de passe faible → 400", s == 400, (s, e))
s, e = call("POST", "/auth/register", {"email": f"adm.{RUN}@x.test", "password": "motdepasse1", "displayName": "W", "role": "Admin"}); check("auto-inscription admin refusée", s in (400, 403), (s, e))

# suspension immédiate (BR-033)
s, users = call("GET", "/admin/users", token=at); cid = next(u["id"] for u in users if u["email"] == "client@marmite.test")
s, _ = call("POST", f"/admin/users/{cid}/suspend", token=at); check("admin suspend le client", s == 200, s)
s, e = call("POST", "/orders", {"offerId": oid, "quantity": 1}, ct); check("client suspendu bloqué immédiatement avec son ancien jeton", s == 403, (s, e))
s, _ = call("POST", f"/admin/users/{cid}/activate", token=at)

print("\n%d échec(s)" % len(fails)); sys.exit(1 if fails else 0)
