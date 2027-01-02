#!/usr/bin/env bash
# Chạy bộ test theo yêu cầu đề bài (docs/REQUIREMENTS.md).
#   bash tools/test.sh                 chạy tất cả
#   bash tools/test.sh M06 M07         chỉ chạy các module này
# Mặc định dùng SQL Server LocalDB (Windows). Máy khác: đặt biến môi trường AIT_TEST_CONNECTION, ví dụ
#   Server=localhost,1433;User Id=sa;Password=<mật khẩu>;TrustServerCertificate=True
# Trả về 0 khi không có lỗi mới; test trong docs/known-failures.txt được in ra nhưng không tính là lỗi mới.
set -uo pipefail
cd "$(dirname "$0")/.."

filter=""
for m in "$@"; do filter="${filter:+$filter|}Module=$m"; done
out="AppliedInformaticsTraining.Tests/TestResults"
trx="$out/requirements.trx"
rm -f "$trx"

dotnet test AppliedInformaticsTraining.Tests --nologo --verbosity quiet ${filter:+--filter "$filter"} \
    --logger "trx;LogFileName=requirements.trx" --results-directory "$out" > "$out.log" 2>&1
if [ ! -f "$trx" ]; then
    tail -n 40 "$out.log"
    echo "KHÔNG CHẠY ĐƯỢC TEST (lỗi build hoặc không nối được SQL Server)."
    exit 2
fi

results=$(grep -o '<UnitTestResult [^>]*>' "$trx")
count() { printf '%s\n' "$results" | grep -c "outcome=\"$1\""; }
total=$(printf '%s\n' "$results" | grep -c 'UnitTestResult')
failed=$(printf '%s\n' "$results" | grep 'outcome="Failed"' | sed -E 's/.*testName="([^"]*)".*/\1/' | sort -u)
known=$(sed -E 's/#.*//; s/[[:space:]]//g' docs/known-failures.txt | grep .)

# In lý do lỗi (tối đa 6 dòng) để đọc được ngay trong log của GitHub Actions.
reason() {
    awk -v t="testName=\"$1\"" '
        index($0, "<UnitTestResult ") { on = index($0, t) > 0 }
        on && /<Message>/ { show = 1 }
        show && n < 6 { line = $0; gsub(/<\/?Message>/, "", line); sub(/^ */, "", line); print "      " substr(line, 1, 300); n++ }
        /<\/Message>/ { show = 0 }' "$trx"
}

echo "Tổng $total | Pass $(count Passed) | Fail $(count Failed) | Bỏ qua $(count NotExecuted)"
new=0
while IFS= read -r t; do
    [ -z "$t" ] && continue
    name=${t%%(*}; name=${name##*.}
    if printf '%s\n' "$known" | grep -qx "$name"; then echo "  đã biết: $name"; else echo "  LỖI MỚI: $t"; reason "$t"; new=$((new + 1)); fi
done <<< "$failed"

if [ "$total" -eq 0 ]; then echo "Không có test nào khớp bộ lọc."; exit 2; fi
if [ "$new" -gt 0 ]; then echo "Có $new test lỗi mới. Chi tiết: $trx"; exit 1; fi
echo "Không có lỗi mới."
