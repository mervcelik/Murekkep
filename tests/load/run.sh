#!/usr/bin/env bash
# Yük testi: 20 eşzamanlı kullanıcı (k6, Docker). Kullanım: tests/load/run.sh [süre, varsayılan 40s]
# SKIP_SEED=1: var olan Murekkep_Load verisiyle yeniden ölçer (sadece migration uygular).
source "$(dirname "$0")/lib.sh"
if [[ ${SKIP_SEED:-} ]]; then
  start_api Production
  TOKEN=$(access_token olcum@yuk.test YeniSifre456)
else
  start_api Production yeni
  TOKEN=$(node tests/load/prepare.mjs)
  sql "-d Murekkep_Load" < tests/load/seed.sql
fi
echo "ALTER DATABASE CURRENT SET QUERY_STORE CLEAR;" | sql "-d Murekkep_Load"
status=0
docker run --rm -i --add-host host.docker.internal:host-gateway -e BASE_URL=http://host.docker.internal:5082 \
  -e TOKEN="$TOKEN" -e DURATION="${1:-40s}" grafana/k6:latest run --quiet - < tests/load/load.js || status=$?
sql "-d Murekkep_Load -y 260" < tests/load/top-queries.sql
exit $status
