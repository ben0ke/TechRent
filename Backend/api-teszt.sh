#!/usr/bin/env bash
# API végponttesztek. Előtte indítsd el az API-t (https profil), majd: bash Backend/api-teszt.sh
# Két futtatás között várj 10 másodpercet (a belépési korlát teszt elhasználja a keretet).
# A teszt a saját eszközeit törli, a kölcsönzéseit visszahozza; egy egyedi teszt felhasználó marad utána.
H=${1:-https://localhost:7275}
J=$(mktemp -d)
hibak=0

# keres <várt kód> <leírás> <süti fájl|-> <metódus> <útvonal> [json]
keres() {
    local vart=$1 nev=$2 suti=$3 metodus=$4 ut=$5 body=$6
    local args=(-sk -o "$J/body" -w '%{http_code}' -X "$metodus" "$H$ut")
    [ "$suti" != "-" ] && args+=(-b "$J/$suti" -c "$J/$suti")
    # fájlból küldjük, mert Windows-on a parancssori argumentum nem marad UTF-8
    [ -n "$body" ] && { printf '%s' "$body" > "$J/req"; args+=(-H 'Content-Type: application/json' --data-binary "@$J/req"); }
    local kod
    kod=$(curl "${args[@]}")
    if [ "$kod" = "$vart" ]; then
        echo "OK    $kod  $nev"
    else
        echo "HIBA  $kod (várt: $vart)  $nev  -> $(cat "$J/body")"
        hibak=$((hibak + 1))
    fi
}
mezo() { grep -o "\"$1\":[0-9]*" "$J/body" | head -1 | cut -d: -f2; }

email="teszt$(date +%s)@techrent.hu"

echo "--- Nyilvános"
keres 200 "eszközlista" - GET /api/devices
keres 200 "szűrés állapotra" - GET "/api/devices?allapot=Szervizben"
grep -q "Elérhető" "$J/body" && { echo "HIBA  a szűrés Elérhető eszközt is visszaadott"; hibak=$((hibak + 1)); }
keres 200 "egy eszköz" - GET /api/devices/1
keres 404 "nem létező eszköz" - GET /api/devices/99999
keres 200 "weboldal kiszolgálása" - GET /
keres 200 "style.css" - GET /style.css
keres 200 "api.js" - GET /api.js

echo "--- Jogosultság nélkül"
keres 401 "me belépés nélkül" - GET /api/auth/me
keres 401 "új eszköz belépés nélkül" - POST /api/devices '{"megnevezes":"x","kategoria":"Laptop","napiDij":1,"allapot":"Elérhető"}'
keres 401 "törlés belépés nélkül" - DELETE /api/devices/1
keres 401 "kölcsönzés belépés nélkül" - POST /api/rentals '{"deviceId":1}'

echo "--- Regisztráció, belépés"
keres 400 "regisztráció rövid jelszóval" - POST /api/auth/register "{\"nev\":\"T\",\"email\":\"$email\",\"jelszo\":\"123\"}"
keres 400 "regisztráció rossz e-maillel" - POST /api/auth/register '{"nev":"T","email":"nememail","jelszo":"123456"}'
keres 400 "hibás JSON" - POST /api/auth/register '{nem json'
keres 201 "regisztráció" dolgozo POST /api/auth/register "{\"nev\":\"Teszt Elek\",\"email\":\"$email\",\"jelszo\":\"titok123\"}"
keres 409 "foglalt e-mail (nagybetűvel)" - POST /api/auth/register "{\"nev\":\"T\",\"email\":\"${email^^}\",\"jelszo\":\"titok123\"}"
keres 200 "me regisztráció után" dolgozo GET /api/auth/me
grep -q '"jogosultsag":"Dolgozo"' "$J/body" || { echo "HIBA  új felhasználó nem Dolgozo"; hibak=$((hibak + 1)); }
grep -q 'JelszoHash\|jelszoHash' "$J/body" && { echo "HIBA  a jelszó hash kiszivárog"; hibak=$((hibak + 1)); }
keres 401 "rossz jelszó" - POST /api/auth/login '{"email":"admin@techrent.hu","jelszo":"rossz"}'
keres 200 "admin belépés" admin POST /api/auth/login '{"email":"admin@techrent.hu","jelszo":"Admin123!"}'

echo "--- Dolgozó nem adminisztrálhat"
keres 403 "dolgozó új eszköz" dolgozo POST /api/devices '{"megnevezes":"x","kategoria":"Laptop","napiDij":1,"allapot":"Elérhető"}'
keres 403 "dolgozó törlés" dolgozo DELETE /api/devices/1

echo "--- Eszköz CRUD (admin)"
keres 400 "üres megnevezés" admin POST /api/devices '{"megnevezes":"  ","kategoria":"Laptop","napiDij":1,"allapot":"Elérhető"}'
keres 400 "rossz kategória" admin POST /api/devices '{"megnevezes":"x","kategoria":"Hűtő","napiDij":1,"allapot":"Elérhető"}'
keres 400 "negatív díj" admin POST /api/devices '{"megnevezes":"x","kategoria":"Laptop","napiDij":-5,"allapot":"Elérhető"}'
keres 400 "új eszköz Kölcsönözve" admin POST /api/devices '{"megnevezes":"x","kategoria":"Laptop","napiDij":1,"allapot":"Kölcsönözve"}'
keres 201 "új eszköz" admin POST /api/devices '{"megnevezes":"<script>alert(1)</script> Teszt","kategoria":"Laptop","napiDij":1990,"allapot":"Elérhető"}'
uj=$(mezo id)
[ -z "$uj" ] && { echo "Az új eszköz nem jött létre, a többi teszt értelmetlen."; exit 1; }
keres 200 "módosítás" admin PUT "/api/devices/$uj" '{"megnevezes":"Teszt eszköz","kategoria":"Tablet","napiDij":2500,"allapot":"Szervizben"}'
grep -q '"napiDij":2500' "$J/body" || { echo "HIBA  a módosítás nem mentődött"; hibak=$((hibak + 1)); }
keres 400 "kézzel Kölcsönözve" admin PUT "/api/devices/$uj" '{"megnevezes":"Teszt eszköz","kategoria":"Tablet","napiDij":2500,"allapot":"Kölcsönözve"}'
keres 404 "nem létező módosítása" admin PUT /api/devices/99999 '{"megnevezes":"x","kategoria":"Laptop","napiDij":1,"allapot":"Elérhető"}'

echo "--- Mentett kártyák"
keres 401 "kártyák belépés nélkül" - GET /api/payment-methods
keres 400 "hibás kártyaszám (Luhn)" dolgozo POST /api/payment-methods '{"birtokos":"Teszt Elek","kartyaszam":"4242 4242 4242 4241","lejarat":"12/30"}'
keres 400 "betűs kártyaszám" dolgozo POST /api/payment-methods '{"birtokos":"Teszt Elek","kartyaszam":"4242abcd42424242","lejarat":"12/30"}'
keres 400 "lejárt kártya" dolgozo POST /api/payment-methods '{"birtokos":"Teszt Elek","kartyaszam":"4242 4242 4242 4242","lejarat":"01/20"}'
keres 400 "rossz lejárat formátum" dolgozo POST /api/payment-methods '{"birtokos":"Teszt Elek","kartyaszam":"4242 4242 4242 4242","lejarat":"13/30"}'
keres 400 "hiányzó birtokos" dolgozo POST /api/payment-methods '{"birtokos":"","kartyaszam":"4242 4242 4242 4242","lejarat":"12/30"}'
keres 201 "kártya mentése" dolgozo POST /api/payment-methods '{"birtokos":"Teszt Elek","kartyaszam":"5555 5555 5555 4444","lejarat":"12/30"}'
kartya=$(mezo id)
grep -q '"utolso4":"4444"' "$J/body" && grep -q '"marka":"Mastercard"' "$J/body" || { echo "HIBA  márka / utolsó 4 jegy rossz"; hibak=$((hibak + 1)); }
grep -q '5555555555554444\|5555 5555' "$J/body" && { echo "HIBA  a teljes kártyaszám visszajött"; hibak=$((hibak + 1)); }
keres 200 "saját kártyák" dolgozo GET /api/payment-methods
grep -q "\"id\":$kartya" "$J/body" || { echo "HIBA  a mentett kártya nincs a listában"; hibak=$((hibak + 1)); }
keres 200 "admin kártyái (nem látja a másét)" admin GET /api/payment-methods
grep -q "\"id\":$kartya," "$J/body" && { echo "HIBA  admin látja más kártyáját"; hibak=$((hibak + 1)); }
keres 404 "más kártyájának törlése" admin DELETE "/api/payment-methods/$kartya"

echo "--- Kölcsönzés"
keres 409 "szervizben lévő nem kölcsönözhető" dolgozo POST /api/rentals "{\"deviceId\":$uj,\"napok\":3,\"fizetesiMod\":\"Átutalás\"}"
keres 200 "vissza Elérhetőre" admin PUT "/api/devices/$uj" '{"megnevezes":"Teszt eszköz","kategoria":"Tablet","napiDij":2500,"allapot":"Elérhető"}'
keres 404 "nem létező eszköz kölcsönzése" dolgozo POST /api/rentals '{"deviceId":99999,"napok":3,"fizetesiMod":"Átutalás"}'
keres 400 "0 nap" dolgozo POST /api/rentals "{\"deviceId\":$uj,\"napok\":0,\"fizetesiMod\":\"Átutalás\"}"
keres 400 "31 nap" dolgozo POST /api/rentals "{\"deviceId\":$uj,\"napok\":31,\"fizetesiMod\":\"Átutalás\"}"
keres 400 "ismeretlen fizetési mód" dolgozo POST /api/rentals "{\"deviceId\":$uj,\"napok\":3,\"fizetesiMod\":\"Bitcoin\"}"
keres 400 "kártyás fizetés kártya nélkül" dolgozo POST /api/rentals "{\"deviceId\":$uj,\"napok\":3,\"fizetesiMod\":\"Bankkártya\"}"
keres 400 "más kártyájával fizet" admin POST /api/rentals "{\"deviceId\":$uj,\"napok\":3,\"fizetesiMod\":\"Bankkártya\",\"kartyaId\":$kartya}"
keres 200 "hibás kérések után is Elérhető" - GET "/api/devices/$uj"
grep -q 'Elérhető' "$J/body" || { echo "HIBA  elutasított kölcsönzés lefoglalta az eszközt"; hibak=$((hibak + 1)); }
keres 201 "kölcsönzés bankkártyával, 3 napra" dolgozo POST /api/rentals "{\"deviceId\":$uj,\"napok\":3,\"fizetesiMod\":\"Bankkártya\",\"kartyaId\":$kartya}"
kid=$(mezo id)
grep -q '"osszeg":7500' "$J/body" || { echo "HIBA  az összeg nem napi díj x nap (7500)"; hibak=$((hibak + 1)); }
grep -q '"fizetve":true' "$J/body" || { echo "HIBA  kártyás fizetés nem fizetett"; hibak=$((hibak + 1)); }
grep -q '"fizetesiAdat":"Mastercard •••• 4444"' "$J/body" || { echo "HIBA  fizetési adat rossz"; hibak=$((hibak + 1)); }
grep -q '"hatarido":"' "$J/body" || { echo "HIBA  nincs határidő"; hibak=$((hibak + 1)); }
keres 409 "már kikölcsönzött" admin POST /api/rentals "{\"deviceId\":$uj,\"napok\":1,\"fizetesiMod\":\"Készpénz\"}"
keres 200 "eszköz Kölcsönözve lett" - GET "/api/devices/$uj"
grep -q 'Kölcsönözve' "$J/body" || { echo "HIBA  az eszköz állapota nem változott"; hibak=$((hibak + 1)); }
keres 409 "kikölcsönzött nem állítható át" admin PUT "/api/devices/$uj" '{"megnevezes":"Teszt eszköz","kategoria":"Tablet","napiDij":2500,"allapot":"Elérhető"}'
keres 409 "kikölcsönzött nem törölhető" admin DELETE "/api/devices/$uj"
keres 200 "saját aktív kölcsönzések" dolgozo GET "/api/rentals?aktiv=true"
grep -q "\"id\":$kid" "$J/body" || { echo "HIBA  a saját kölcsönzés nincs a listában"; hibak=$((hibak + 1)); }
grep -q '"nev":"Dolgozó Dóra"' "$J/body" && { echo "HIBA  dolgozó más kölcsönzését is látja"; hibak=$((hibak + 1)); }
keres 200 "admin mindent lát" admin GET /api/rentals
grep -q '"nev":"Dolgozó Dóra"' "$J/body" || { echo "HIBA  admin nem lát mindent"; hibak=$((hibak + 1)); }
grep -q 'Z"' "$J/body" || { echo "HIBA  a dátum nem UTC (Z)"; hibak=$((hibak + 1)); }
keres 403 "más kölcsönzésének visszahozása" dolgozo PUT /api/rentals/1/visszahozas
keres 200 "visszahozás" dolgozo PUT "/api/rentals/$kid/visszahozas"
keres 409 "dupla visszahozás" dolgozo PUT "/api/rentals/$kid/visszahozas"
keres 200 "eszköz újra Elérhető" - GET "/api/devices/$uj"
grep -q 'Elérhető' "$J/body" || { echo "HIBA  visszahozás után nem Elérhető"; hibak=$((hibak + 1)); }

echo "--- Fizetés átutalással, befizetés rögzítése"
keres 201 "kölcsönzés átutalással" dolgozo POST /api/rentals "{\"deviceId\":$uj,\"napok\":2,\"fizetesiMod\":\"Átutalás\"}"
kid2=$(mezo id)
grep -q '"fizetve":false' "$J/body" || { echo "HIBA  átutalás azonnal fizetett"; hibak=$((hibak + 1)); }
keres 403 "dolgozó nem rögzíthet befizetést" dolgozo PUT "/api/rentals/$kid2/fizetve"
keres 200 "admin rögzíti a befizetést" admin PUT "/api/rentals/$kid2/fizetve"
grep -q '"fizetve":true' "$J/body" || { echo "HIBA  a befizetés nem mentődött"; hibak=$((hibak + 1)); }
keres 409 "dupla befizetés" admin PUT "/api/rentals/$kid2/fizetve"
keres 404 "nem létező befizetése" admin PUT /api/rentals/99999/fizetve
keres 200 "visszahozás (admin)" admin PUT "/api/rentals/$kid2/visszahozas"
keres 204 "kártya törlése" dolgozo DELETE "/api/payment-methods/$kartya"
keres 404 "törölt kártya újra" dolgozo DELETE "/api/payment-methods/$kartya"

echo "--- Párhuzamos kölcsönzés: 10 egyidejű kérésből pontosan 1 sikerülhet"
printf '%s' "{\"deviceId\":$uj,\"napok\":1,\"fizetesiMod\":\"Készpénz\"}" > "$J/verseny"
for i in $(seq 10); do
    curl -sk -o /dev/null -w '%{http_code}\n' -b "$J/dolgozo" -H 'Content-Type: application/json' --data-binary "@$J/verseny" "$H/api/rentals" &
done > "$J/kodok"
wait
nyert=$(grep -c '^201$' "$J/kodok"); vesztett=$(grep -c '^409$' "$J/kodok")
if [ "$nyert" = 1 ] && [ "$vesztett" = 9 ]; then echo "OK    1x201 9x409  párhuzamos kölcsönzés"
else echo "HIBA  párhuzamos kölcsönzés: $nyert db 201, $vesztett db 409"; hibak=$((hibak + 1)); fi
keres 200 "aktív kölcsönzések" dolgozo GET "/api/rentals?aktiv=true"
kid3=$(grep -o "\"id\":[0-9]*,\"deviceId\":$uj," "$J/body" | head -1 | grep -o '[0-9]*' | head -1)
keres 409 "kikölcsönzött eszköz nem törölhető" admin DELETE "/api/devices/$uj"
keres 200 "visszahozás (verseny után)" dolgozo PUT "/api/rentals/$kid3/visszahozas"

echo "--- Törlés, kijelentkezés"
keres 204 "törlés (előzménnyel)" admin DELETE "/api/devices/$uj"
keres 404 "törölt eszköz" - GET "/api/devices/$uj"
keres 204 "kijelentkezés" dolgozo POST /api/auth/logout
keres 401 "me kijelentkezés után" dolgozo GET /api/auth/me

echo "--- Belépési korlát (IP-címenként 10 mp alatt 5 kísérlet)"
for i in 1 2 3 4 5; do curl -sk -o /dev/null -H 'Content-Type: application/json' --data-binary '{"email":"nincs@techrent.hu","jelszo":"rossz"}' "$H/api/auth/login"; done
keres 429 "6. belépési kísérlet" - POST /api/auth/login '{"email":"nincs@techrent.hu","jelszo":"rossz"}'

rm -rf "$J"
echo
[ $hibak -eq 0 ] && echo "Minden teszt sikeres." || echo "$hibak hiba."
exit $hibak
