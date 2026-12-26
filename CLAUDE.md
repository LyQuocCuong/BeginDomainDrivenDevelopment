# CLAUDE.md — DDD Labs (BeginDDD)

Bộ labs học **Domain-Driven Design (DDD)** kết hợp **Clean Architecture** trên **.NET 10 (C#)**, từ cơ bản đến nâng cao,
xoay quanh một case thực tế xuyên suốt: công ty thương mại điện tử **ShopFlow**.
Mục tiêu của người học: người mới → hiểu sâu để **làm thực tế và đi phỏng vấn**.

## Đọc gì khi bắt đầu session mới (theo thứ tự, KHÔNG quét toàn bộ code)

1. `docs/PROGRESS.md` — đang ở lab nào, quyết định đã chốt, việc còn mở. **Luôn đọc trước.**
2. `docs/SPEC.md` — thiết kế toàn bộ 38 labs (ticket, kỹ thuật, break & fix, link). Chỉ đọc phần của lab đang làm +
   "Quy ước chung" (§1–§7).
3. `docs/resources.md` — link đã kiểm tra, dùng cho mục "📚 Đọc thêm" của từng lab.
4. Chỉ mở code trong `labs/<lab-đang-làm>/` (và `solution/` của lab ngay trước) khi thật sự cần.

## Quy ước bắt buộc

- **Ngôn ngữ:** tài liệu (README, docs) viết **tiếng Việt**; **QUIZ.md viết toàn bộ bằng tiếng Anh** (câu hỏi, đáp án,
  giải thích — người học yêu cầu 2026-12-13); code, tên biến, comment trong code viết **tiếng Anh**.
  Thuật ngữ DDD giữ nguyên tiếng Anh (Aggregate, Value Object, Bounded Context…), giải thích bằng tiếng Việt.
- **Mỗi lab là một ticket thực tế** của ShopFlow. README theo template `docs/SPEC.md` §6:
  🎫 Ticket → 🔍 Vì sao → 🛠️ Giải quyết → (⚖️ So sánh phương án — bắt buộc ở Module 3) → 💥 Break & Fix → 🔭 Quan sát →
  ✅ Kiểm chứng → 🎤 Góc phỏng vấn → 📚 Đọc thêm → 🧯 Lỗi thường gặp → 🧠 Quiz.
- **Mỗi lab có `start/` và `solution/`**. `solution/` phải `dotnet build` + `dotnet test` xanh.
  `start/` build được, có `// TODO Lab NN:` và test đang đỏ (hoặc `Skip`) để người học làm cho xanh.
  Code tiến hoá: `start/` của lab N ≈ `solution/` của lab N-1 + TODO.
- **📚 Đọc thêm là bắt buộc**: lấy từ `docs/resources.md`. Link mới phải kiểm tra còn sống trước khi thêm (curl/web), rồi
  bổ sung vào `docs/resources.md` (ghi ngày kiểm tra).
- **QUIZ.md 30 câu / lab, bằng tiếng Anh** (Part A 18 câu kiến thức lab, Part B 12 câu từ link 📚 **đã đọc thật**) — quy ước ở SPEC §6a.
- **Không dùng thư viện bắt buộc license key** trong code lab: không MediatR ≥ 13, không MassTransit v9.
  Tự viết mediator/dispatcher nhỏ (Lab 14); messaging/saga dùng **Wolverine** (MIT), event store **Marten** (MIT).
- **Kiểm chứng thông tin dễ thay đổi** (version package, license, API mới) bằng web search trước khi viết; ghi nguồn.
- Không hard-code secret; connection string local (Postgres trong Docker) dùng user/password demo trong
  `docker-compose.yml` là chấp nhận được (chỉ chạy local).

## Sau khi làm xong / thay đổi một lab — PHẢI cập nhật

- `docs/PROGRESS.md`: trạng thái lab, phiên bản package thực tế, quyết định mới, việc còn mở.
- `docs/SPEC.md`: nếu thiết kế lab thay đổi so với spec.
- `docs/resources.md`: nếu thêm link mới.

## Git

- Remote `origin` = github.com/LyQuocCuong/BeginDomainDrivenDevelopment, nhánh làm việc **`develop`**.
- Người học yêu cầu: **làm xong từng phần (mỗi module / phần docs) thì commit + push `develop`** luôn.
- Commit message tiếng Anh, kết thúc bằng dòng Co-Authored-By theo hướng dẫn hệ thống.

## Jira & Confluence (Atlassian MCP)

Site `henryit.atlassian.net`, cloudId `92c1001b-bcfa-49c1-ba09-80f0d1ce60ac`. **ID chi tiết ở `docs/PROGRESS.md` § Atlassian.**

- **Nội dung Jira & Confluence viết bằng TIẾNG ANH** (khác README/docs trong repo là tiếng Việt; QUIZ.md cũng tiếng Anh).
- **Jira:** project `TECH`, 1 Epic **"DDD"** cover toàn bộ; mỗi lab = 1 Story con, labels **chỉ** `DDD`, `Labs`,
  `DotNet`, `Clean-Architecture`. Story cô đọng (≈ 10–15 dòng): Ticket · Learn · Break & Fix · **Acceptance Criteria** · Code.
  **Claude KHÔNG chuyển trạng thái** story (người học tự cập nhật).
- **Confluence:** space `TECH` (id `6750210`), trang cha **"DDD"**. **Mỗi module = 1 trang con** (`DDD Module N – <Name>`),
  mỗi lab là 1 heading H2, có TOC, theo template SPEC §6b (What → How → Why → Can it be better). Tạo sau khi implement xong
  module. Người học tự thêm ghi chú → khi sửa trang phải đọc bản hiện tại và giữ phần người học viết.
- Không render nội dung Jira/Confluence trong chat; chỉ báo key/link đã tạo/sửa. Không tạo trùng (kiểm PROGRESS trước).

## Môi trường máy người học (kiểm tra 2026-12-09)

- Windows 11, PowerShell. .NET SDK 10.0.400 và 11.0.100 → repo pin **.NET 10 LTS** bằng `global.json`. Node 24.19.
- Docker: **Rancher Desktop** đã cài (docker CLI 29.9) nhưng daemon chưa chạy → hướng dẫn bật ở Lab 00 (cần từ Lab 16).
- Chưa có `gh` CLI.
