#!/usr/bin/env bash
# OWASP ZAP taraması (Docker), sadece yereldeki uygulamaya karşı:
#   web   → pasif tarama (vite preview, 4174)
#   api   → OpenAPI'den aktif tarama; önce şirket kullanıcısı, sonra SystemAdmin token'ı ile
# Murekkep_Load veritabanını sıfırlar ve tarama verisiyle doldurur. Raporlar: artifacts/zap/ (git'e girmez).
source "$(dirname "$0")/../load/lib.sh"
# Tarama aynı uçlara çok sayıda istek atar; hız sınırı sonuçları gizlemesin.
export RateLimiting__Auth__PerIpPermitLimit=100000 RateLimiting__Auth__PerEmailPermitLimit=100000
# İstek günlüğü kapsam raporu için gerekli.
export Serilog__MinimumLevel__Default=Information Serilog__MinimumLevel__Override__Microsoft=Warning
start_api Development yeni # OpenAPI belgesi sadece Development'ta açık
USER_TOKEN=$(node tests/load/prepare.mjs)
ADMIN_TOKEN=$(access_token "$SystemAdmin__Email" "$SystemAdmin__Password")
reports=artifacts/zap; rm -f $reports/*.json $reports/*.html $reports/*.log; mkdir -p $reports; chmod 777 $reports
# ZAP yol parametrelerine geçersiz değer yazar; belgeye gerçek kayıt kimlikleri konur ki detay uçları da taransın.
USER_TOKEN="$USER_TOKEN" ADMIN_TOKEN="$ADMIN_TOKEN" node tests/security/openapi.mjs $reports
mount=$(pwd -W 2>/dev/null || pwd)/$reports
host=$(docker run --rm --add-host host.docker.internal:host-gateway --entrypoint sh ghcr.io/zaproxy/zaproxy:stable \
  -c "getent ahostsv4 host.docker.internal | head -1 | cut -d' ' -f1")

(cd web && npm run build >/dev/null && exec node node_modules/vite/bin/vite.js preview --host 0.0.0.0 --port 4174 --strictPort) >"$out/web.log" 2>&1 &
pids+=($!)
for _ in $(seq 120); do curl -sf http://localhost:4174/ >/dev/null && break; sleep 0.5; done

zap() { # zap <ad> <token> <betik> <argümanlar...>
  local name=$1 token=$2; shift 2
  MSYS_NO_PATHCONV=1 docker run --rm -v "$mount:/zap/wrk:rw" -e ZAP_AUTH_HEADER_VALUE="${token:+Bearer $token}" \
    ghcr.io/zaproxy/zaproxy:stable "$@" -I -J "$name.json" -r "$name.html" >"$reports/$name.log" 2>&1 || true
  grep -E "^(FAIL|WARN)" "$reports/$name.log" | sed "s/^/[$name] /" || echo "[$name] tarama çalışmadı, bkz. $reports/$name.log"
}
zap web "" zap-baseline.py -t "http://$host:4174/" -m 1 -j &
web_scan=$!
zap api-kullanici "$USER_TOKEN" zap-api-scan.py -t kullanici.openapi.json -f openapi -O "http://$host:5082" -T 10
wait $web_scan
curl -sf $BASE_URL/health >/dev/null || { echo "API taramadan sonra yanıt vermiyor!"; tail -20 "$out/api.log"; exit 1; }
sleep 30 # Tarama binlerce kısa bağlantı açar; Windows'ta geçici port tükenmesin (Tcpip 4227).
zap api-admin "$ADMIN_TOKEN" zap-api-scan.py -t admin.openapi.json -f openapi -O "http://$host:5082" -T 10
# Kapsam ve sağlık: uçların kaçı en az bir kez 2xx döndü, 5xx var mı?
node tests/security/coverage.mjs "$out/api.log" $reports
