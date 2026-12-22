# Yük testi (tests/load/run.sh) ve güvenlik taraması (tests/security/zap.sh) için ortak hazırlık.
# Ayrı Murekkep_Load veritabanı + 5082'de Release API. Geliştirme verisine dokunmaz.
# Önkoşul: docker compose up -d mssql ; kök dizinde .env.
set -euo pipefail
cd "$(dirname "${BASH_SOURCE[0]}")/../.."
# Değerlerde boşluk olabilir (bağlantı cümlesi); kabukta çalıştırılmadan okunur.
while IFS= read -r l; do [[ $l =~ ^[A-Za-z_]+= ]] && export "$l"; done < <(tr -d '\r' < .env)
export ConnectionStrings__Default="${ConnectionStrings__Default/Database=Murekkep;/Database=Murekkep_Load;}"
[[ $ConnectionStrings__Default == *Database=Murekkep_Load\;* ]] || { echo "Veritabanı adı değiştirilemedi" >&2; exit 1; }
export BASE_URL=http://localhost:5082 ASPNETCORE_URLS=http://0.0.0.0:5082
export SystemAdmin__Email=admin@yuk.test SystemAdmin__Password=YukAdmin123 Serilog__MinimumLevel__Default=Warning
export FileStorage__RootPath="${TMPDIR:-/tmp}/murekkep-load-storage"
if command -v cygpath >/dev/null; then FileStorage__RootPath=$(cygpath -m "$FileStorage__RootPath"); fi
api=src/Murekkep/Murekkep.WebAPI
out=$(mktemp -d)
pids=()
trap 'for p in "${pids[@]}"; do kill "$p" 2>/dev/null || true; done' EXIT

sql() { MSYS_NO_PATHCONV=1 docker exec -i murekkep-mssql sh -c "/opt/mssql-tools18/bin/sqlcmd -C -b -S localhost -U sa -P \"\$MSSQL_SA_PASSWORD\" $1"; }

# start_api <ortam> [yeni]: "yeni" verilirse Murekkep_Load silinip boş kurulur.
start_api() {
  [[ ${2:-} != yeni ]] || echo "IF DB_ID('Murekkep_Load') IS NOT NULL BEGIN ALTER DATABASE Murekkep_Load SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE Murekkep_Load; END" | sql ""
  dotnet build $api -c Release -v q --nologo
  dotnet ef database update -p src/Murekkep/Murekkep.Persistence -s $api --configuration Release --no-build >/dev/null
  (cd $api && ASPNETCORE_ENVIRONMENT=$1 exec dotnet bin/Release/net10.0/Murekkep.WebAPI.dll) >"$out/api.log" 2>&1 &
  pids+=($!)
  for _ in $(seq 60); do curl -sf $BASE_URL/health >/dev/null && return; sleep 0.5; done
  tail -20 "$out/api.log"
  exit 1
}

# access_token <e-posta> <şifre>
access_token() {
  curl -sf $BASE_URL/api/v1/auth/login -H 'Content-Type: application/json' -H 'X-Client-Type: mobile' \
    -d "{\"email\":\"$1\",\"password\":\"$2\"}" | sed 's/.*"accessToken":"\([^"]*\)".*/\1/'
}
