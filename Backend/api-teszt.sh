#!/usr/bin/env bash
# API végponttesztek. Előtte indítsd el az API-t (https profil), majd: bash Backend/api-teszt.sh
# Két futtatás között várj 10 másodpercet (a belépési korlát teszt elhasználja a keretet).
# A teszt a saját eszközeit törli, a kölcsönzéseit visszahozza; egy egyedi teszt felhasználó marad utána.
# 2. paraméter: az API "levelek" mappája (ide írja az e-maileket, ha nincs SMTP beállítva).
H=${1:-https://localhost:7275}
L=${2:-$(dirname "$0")/TechRent.API/levelek}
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
hiba() { echo "HIBA  $1"; hibak=$((hibak + 1)); }
nap() { date -u -d "$1 day" +%F; }
# a levél quoted-printable kódolású: a sortöréseket és a =3D-t visszaalakítjuk
level() { grep -l "X-Receiver: $1" "$L"/*.eml 2>/dev/null | xargs -r grep -l "$2" | head -1 | xargs -r cat | sed -e ':a' -e '/=\r\?$/{N;s/=\r\?\n//;ba}' -e 's/=3D/=/g'; }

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
keres 200 "beállítások" - GET /api/rendszer/beallitasok
grep -q '"onlineFizetes":true' "$J/body" && online=1 || online=0
keres 200 "eszköz foglaltsága" - GET /api/devices/1/foglaltsag
keres 404 "nem létező eszköz foglaltsága" - GET /api/devices/99999/foglaltsag

echo "--- Jogosultság nélkül"
keres 401 "me belépés nélkül" - GET /api/auth/me
keres 401 "új eszköz belépés nélkül" - POST /api/devices '{"megnevezes":"x","kategoria":"Laptop","napiDij":1,"allapot":"Elérhető"}'
keres 401 "törlés belépés nélkül" - DELETE /api/devices/1
keres 401 "kölcsönzés belépés nélkül" - POST /api/rentals '{"deviceId":1}'
keres 401 "előfoglalások belépés nélkül" - GET /api/reservations
keres 401 "napló belépés nélkül" - GET /api/rendszer/naplo
keres 401 "bejelentkezettek belépés nélkül" - GET /api/rendszer/bejelentkezve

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

echo "--- Elfelejtett jelszó"
keres 200 "nem létező cím (ugyanaz a válasz)" - POST /api/auth/elfelejtett-jelszo '{"email":"senki@techrent.hu"}'
keres 200 "visszaállító link kérése" - POST /api/auth/elfelejtett-jelszo "{\"email\":\"$email\"}"
if [ -d "$L" ]; then
    token=$(level "$email" "uj-jelszo" | grep -o 'token=[A-Za-z0-9_-]*' | head -1 | cut -d= -f2)
    [ -z "$token" ] && hiba "nincs visszaállító levél a $L mappában"
    keres 400 "rossz token" - POST /api/auth/uj-jelszo '{"token":"rossz","jelszo":"ujtitok123"}'
    keres 200 "új jelszó beállítása" - POST /api/auth/uj-jelszo "{\"token\":\"$token\",\"jelszo\":\"ujtitok123\"}"
    keres 401 "jelszócsere után a régi munkamenet kilép" dolgozo GET /api/auth/me
    keres 400 "a token csak egyszer használható" - POST /api/auth/uj-jelszo "{\"token\":\"$token\",\"jelszo\":\"masik123\"}"
    keres 401 "régi jelszó már nem jó" - POST /api/auth/login "{\"email\":\"$email\",\"jelszo\":\"titok123\"}"
    keres 200 "belépés az új jelszóval" dolgozo POST /api/auth/login "{\"email\":\"$email\",\"jelszo\":\"ujtitok123\"}"
else
    echo "KIHAGYVA  a levelek mappa nem található: $L"
fi

echo "--- Dolgozó nem adminisztrálhat"
keres 403 "dolgozó új eszköz" dolgozo POST /api/devices '{"megnevezes":"x","kategoria":"Laptop","napiDij":1,"allapot":"Elérhető"}'
keres 403 "dolgozó törlés" dolgozo DELETE /api/devices/1
keres 403 "dolgozó naplója" dolgozo GET /api/rendszer/naplo
keres 403 "dolgozó a bejelentkezett adminokat kéri" dolgozo GET /api/rendszer/bejelentkezve
keres 403 "dolgozó emlékeztetőt küld" dolgozo POST /api/rendszer/emlekezteto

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

echo "--- Késedelmi díj (lejárt kezdő kölcsönzésen)"
keres 200 "aktív kölcsönzések (admin)" admin GET "/api/rentals?aktiv=true"
keso=$(tr '}' '\n' < "$J/body" | grep '"kesoNapok":[1-9]' | head -1)
if [ -n "$keso" ]; then
    k() { echo "$keso" | grep -o "\"$1\":[0-9]*" | cut -d: -f2; }
    vart=$(( $(k osszeg) / $(k napok) * $(k kesoNapok) * 150 / 100 ))
    [ "$(k kesedelmiDij)" = "$vart" ] && echo "OK    késedelmi díj = napi díj x késett nap x 150% ($vart Ft)" || hiba "késedelmi díj $(k kesedelmiDij), várt: $vart"
    echo "$keso" | grep -q '"fizetve":false' || hiba "lejárt kölcsönzés késedelmi díjjal fizetettnek látszik"
else
    echo "KIHAGYVA  nincs lejárt aktív kölcsönzés"
fi
grep -q '"kesedelmiDij":0' "$J/body" || hiba "határidőn belüli kölcsönzésnél is van késedelmi díj"

echo "--- Online fizetés (Stripe)"
if [ $online = 0 ]; then
    keres 400 "online fizetés kulcs nélkül" dolgozo POST /api/rentals "{\"deviceId\":$uj,\"napok\":1,\"fizetesiMod\":\"Online\"}"
    keres 400 "fizetési oldal kulcs nélkül" dolgozo POST "/api/rentals/$kid2/online-fizetes"
else
    echo "KIHAGYVA  a Stripe kulcs be van állítva, a fizetést böngészőben kell kipróbálni"
fi

echo "--- Emlékeztető e-mail"
keres 201 "1 napos kölcsönzés" dolgozo POST /api/rentals "{\"deviceId\":$uj,\"napok\":1,\"fizetesiMod\":\"Készpénz\"}"
kid4=$(mezo id)
keres 200 "emlékeztetők küldése" admin POST /api/rendszer/emlekezteto
if [ -d "$L" ]; then
    level "$email" "Teszt eszk" | grep -q "2 napon bel" && echo "OK    emlékeztető levél megérkezett" || hiba "nincs emlékeztető levél"
    [ -z "$(level admin@techrent.hu "hozd vissza")" ] && echo "OK    admin nem kap emlékeztetőt" || hiba "az admin is kapott emlékeztetőt"
fi
keres 200 "második futás" admin POST /api/rendszer/emlekezteto
grep -q '"kuldott":0' "$J/body" || hiba "az emlékeztető kétszer ment ki"
keres 200 "visszahozás" dolgozo PUT "/api/rentals/$kid4/visszahozas"
grep -q '"kesedelmiDij":0' "$J/body" || hiba "határidőn belüli visszahozásnál késedelmi díj"

echo "--- Előfoglalás"
keres 400 "mai napra" dolgozo POST /api/reservations "{\"deviceId\":$uj,\"kezdoDatum\":\"$(nap +0)\",\"napok\":2}"
keres 400 "túl messzire" dolgozo POST /api/reservations "{\"deviceId\":$uj,\"kezdoDatum\":\"$(nap +120)\",\"napok\":2}"
keres 400 "31 napra" dolgozo POST /api/reservations "{\"deviceId\":$uj,\"kezdoDatum\":\"$(nap +2)\",\"napok\":31}"
keres 404 "nem létező eszköz" dolgozo POST /api/reservations "{\"deviceId\":99999,\"kezdoDatum\":\"$(nap +2)\",\"napok\":2}"
keres 201 "előfoglalás 2 nap múlvára" dolgozo POST /api/reservations "{\"deviceId\":$uj,\"kezdoDatum\":\"$(nap +2)\",\"napok\":3}"
fid=$(mezo id)
keres 409 "átfedő előfoglalás" admin POST /api/reservations "{\"deviceId\":$uj,\"kezdoDatum\":\"$(nap +4)\",\"napok\":2}"
keres 201 "utána következő előfoglalás" admin POST /api/reservations "{\"deviceId\":$uj,\"kezdoDatum\":\"$(nap +5)\",\"napok\":2}"
fid2=$(mezo id)
keres 200 "foglaltság" - GET "/api/devices/$uj/foglaltsag"
[ "$(grep -o 'Előfoglalva' "$J/body" | wc -l)" = 2 ] || hiba "a foglaltság nem 2 előfoglalást mutat"
grep -q 'Teszt Elek\|Rendszergazda' "$J/body" && hiba "a foglaltság neveket is mutat"
keres 200 "saját előfoglalások" dolgozo GET /api/reservations
grep -q "\"id\":$fid2," "$J/body" && hiba "dolgozó más előfoglalását is látja"
keres 409 "kölcsönzés belelógna más előfoglalásába" admin POST /api/rentals "{\"deviceId\":$uj,\"napok\":5,\"fizetesiMod\":\"Készpénz\"}"
keres 200 "elutasítás után is Elérhető" - GET "/api/devices/$uj"
grep -q 'Elérhető' "$J/body" || hiba "elutasított kölcsönzés lefoglalta az eszközt"
keres 201 "a saját előfoglalását átveszi" dolgozo POST /api/rentals "{\"deviceId\":$uj,\"napok\":3,\"fizetesiMod\":\"Készpénz\"}"
kid5=$(mezo id)
keres 200 "előfoglalás átvéve" dolgozo GET /api/reservations
grep -q "\"id\":$fid," "$J/body" && hiba "átvétel után megmaradt az előfoglalás"
keres 409 "kikölcsönzött eszközre a határidőn belül" admin POST /api/reservations "{\"deviceId\":$uj,\"kezdoDatum\":\"$(nap +1)\",\"napok\":1}"
keres 200 "visszahozás" dolgozo PUT "/api/rentals/$kid5/visszahozas"
keres 403 "más előfoglalásának lemondása" dolgozo DELETE "/api/reservations/$fid2"
keres 204 "lemondás" admin DELETE "/api/reservations/$fid2"
keres 404 "lemondott újra" admin DELETE "/api/reservations/$fid2"
printf '%s' "{\"deviceId\":$uj,\"kezdoDatum\":\"$(nap +10)\",\"napok\":2}" > "$J/fverseny"
for i in $(seq 10); do
    curl -sk -o /dev/null -w '%{http_code}\n' -b "$J/dolgozo" -H 'Content-Type: application/json' --data-binary "@$J/fverseny" "$H/api/reservations" &
done > "$J/fkodok"
wait
nyert=$(grep -c '^201$' "$J/fkodok"); vesztett=$(grep -c '^409$' "$J/fkodok")
if [ "$nyert" = 1 ] && [ "$vesztett" = 9 ]; then echo "OK    1x201 9x409  párhuzamos előfoglalás"
else hiba "párhuzamos előfoglalás: $nyert db 201, $vesztett db 409"; fi

echo "--- Napló"
keres 200 "napló (admin)" admin GET /api/rendszer/naplo
for m in Belépés Kölcsönzés Visszahozás Befizetés Előfoglalás "Új eszköz" "Jelszó-visszaállítás"; do
    grep -q "\"muvelet\":\"$m" "$J/body" || hiba "nincs \"$m\" a naplóban"
done
grep -q 'jelszo\|titok123' "$J/body" && hiba "jelszó került a naplóba"
keres 200 "bejelentkezett adminok" admin GET /api/rendszer/bejelentkezve
grep -q '"email":"admin@techrent.hu"' "$J/body" || hiba "az admin nincs a bejelentkezettek között"
grep -q "\"email\":\"$email\"" "$J/body" && hiba "dolgozó is a bejelentkezett adminok között"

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
keres 200 "napló a kijelentkezés után" admin GET /api/rendszer/naplo
grep -q "\"muvelet\":\"Kijelentkezés" "$J/body" || hiba "nincs Kijelentkezés a naplóban"
keres 401 "me kijelentkezés után" dolgozo GET /api/auth/me

echo "--- Belépési korlát (IP-címenként 10 mp alatt 5 kísérlet)"
for i in 1 2 3 4 5; do curl -sk -o /dev/null -H 'Content-Type: application/json' --data-binary '{"email":"nincs@techrent.hu","jelszo":"rossz"}' "$H/api/auth/login"; done
keres 429 "6. belépési kísérlet" - POST /api/auth/login '{"email":"nincs@techrent.hu","jelszo":"rossz"}'

rm -rf "$J"
echo
[ $hibak -eq 0 ] && echo "Minden teszt sikeres." || echo "$hibak hiba."
exit $hibak
